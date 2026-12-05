using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFrogs.Game
{
    // La cuina del territori on ets: inventari (amb tope), comandes, la cua
    // de plats i el control diners ↔ ingredients de cada pantà. Global
    // (Resources/Sistemes); el GameManager li passa les dades del territori
    // en entrar-hi i les recull en desar.
    [DefaultExecutionOrder(-180)]
    public class GestorDeLaCuina : MonoBehaviour
    {
        public static GestorDeLaCuina Instancia { get; private set; }

        private DadesDeCuina _dades = new DadesDeCuina();
        private int _territori;
        private bool _carregada;
        private float _rellotge;
        private ReceptariDeCuina _receptari;
        private CuinaConfigSO _deLaConfig;
        private readonly System.Random _atzar = new System.Random();

        // Qualsevol canvi que la UI hagi de repintar.
        public event Action EnCanvi;
        // (ingredient, on, si ha cabut a l'inventari): una granota n'ha caçat un.
        public event Action<string, Vector3, bool> EnIngredientCacat;
        // El rebost s'acaba d'omplir (o una granota té una mosca i no hi cap).
        public event Action EnRebostPle;
        // (diners, comanda): s'ha servit una comanda.
        public event Action<double, ComandaGuardada> EnComandaServida;

        public CuinaConfigSO Config => CuinaConfigSO.Actual;

        public ReceptariDeCuina Receptari
        {
            get
            {
                if (Config == null) return null;
                if (_receptari == null || _deLaConfig != Config) { _receptari = Config.Receptari; _deLaConfig = Config; }
                return _receptari;
            }
        }

        public DadesDeCuina Dades => _dades;
        public int Territori => _territori;
        public bool Activa => Funcionalitats.Comandes && _carregada;

        // Ja es pot caçar algun ingredient al territori (al primer, des del
        // segon pantà): fins llavors no hi ha clients, ni cuina, ni comandes.
        public bool Desbloquejada
        {
            get
            {
                if (!Activa || Config == null) return false;
                foreach (IngredientSO i in Config.ingredients)
                    if (i != null && ModelDeCuina.Desbloquejat(i.Def, _territori, Comprats)) return true;
                return false;
            }
        }
        public int Capacitat => Receptari != null ? ModelDeCuina.Capacitat(Receptari.p, _dades.nivellDelRebost) : 0;
        public int Total => _dades.Total;
        public bool Ple => Total >= Capacitat;
        public int Quantitat(string id) => _dades.Quantitat(id);

        private static int Comprats => GameManager.Instancia != null ? GameManager.Instancia.PantansComprats : 0;

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            Instancia = this;
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        private void Update()
        {
            if (!Activa || GameManager.Instancia == null || !GameManager.Instancia.HiHaPais) return;
            _rellotge += Time.unscaledDeltaTime;
            if (_rellotge < 0.25f) return;
            _rellotge = 0f;
            Tick();
            // La UI compta enrere (cua, comandes noves): es repinta sempre.
            EnCanvi?.Invoke();
        }

        private bool Tick()
        {
            if (Receptari == null) return false;
            DateTime ara = DateTime.UtcNow;
            bool canvi = ModelDeCuina.AvancarLaCua(_dades, Receptari, ara) > 0;
            canvi |= ModelDeCuina.OmplirComandes(_dades, Receptari, _territori, Comprats, ara, Config.segonsPerNovaComanda, _atzar);
            return canvi;
        }

        // ---------------------------------------------------------------
        // Carregar i desar (el GameManager, en entrar al territori i en desar)
        // ---------------------------------------------------------------

        // segonsFora: el temps des que es va desar el territori. Els pantans
        // amb encarregat hi han caçat ingredients (una fracció del ritme).
        public void Carregar(DadesDeCuina dades, int territori, double segonsFora)
        {
            _dades = dades ?? new DadesDeCuina();
            _dades.Reparar();
            _territori = territori;
            _carregada = true;

            // Cada granota amb encarregat ha continuat caçant la seva mosca.
            if (Config != null && Config.ingredientsFora && segonsFora > 0)
                foreach (ControlDePanta c in _dades.pantans)
                {
                    if (c == null) continue;
                    for (int k = 0; k < c.ritmesFora.Count && k < c.progresDe.Count; k++)
                    {
                        string id = c.progresDe[k];
                        double ritme = c.ritmesFora[k];
                        if (ritme <= 0 || string.IsNullOrEmpty(id)) continue;
                        int n = ModelDeCuina.AvancarFora(c, k, id, ritme * segonsFora * Config.fraccioOffline);
                        if (n <= 0) continue;
                        // Si no hi caben totes, la següent queda a punt esperant lloc.
                        if (ModelDeCuina.Afegir(_dades, id, n, Capacitat) < n) c.progres[k] = 1f;
                    }
                }
            Tick();
            EnCanvi?.Invoke();
        }

        // Abans, cada pantà hi ha deixat el ritme de fora (Panta.PrepararPerFora).
        public DadesDeCuina Guardar() => _dades;

        // ---------------------------------------------------------------
        // Pantans: el control i què caça cadascun
        // ---------------------------------------------------------------

        // Els ingredients que pot caçar un pantà (0 = el primer) del territori.
        public List<IngredientSO> Permesos(int panta)
        {
            var l = new List<IngredientSO>();
            if (Config == null) return l;
            foreach (IngredientSO i in Config.ingredients)
                if (i != null && ModelDeCuina.Permes(i.Def, _territori, panta)) l.Add(i);
            return l;
        }

        // El que hi ha al territori, permès o no encara a aquest pantà (per ensenyar-ho bloquejat).
        public List<IngredientSO> DelTerritori()
        {
            var l = new List<IngredientSO>();
            if (Config == null) return l;
            foreach (IngredientSO i in Config.ingredients)
                if (i != null && i.territori <= _territori) l.Add(i);
            return l;
        }

        public ControlDePanta Control(int panta)
        {
            ControlDePanta c = _dades.Control(panta);
            if (c != null) return c;
            c = new ControlDePanta { panta = panta, ingredients = Config != null ? Config.controlInicial : 0.5f };
            List<IngredientSO> permesos = Permesos(panta);
            if (permesos.Count > 0) c.seleccionats.Add(permesos[0].id);
            _dades.pantans.Add(c);
            return c;
        }

        public void CanviarControl(int panta, float ingredients)
        {
            Control(panta).ingredients = ModelDeCuina.ArrodonirControl(ingredients);
            EnCanvi?.Invoke();
        }

        // Les triades d'un pantà que encara pot caçar, per ordre i com a
        // màxim 'maxim' (una per granota). Si no en queda cap, la primera permesa.
        public List<string> Triades(int panta, int maxim)
        {
            ControlDePanta c = Control(panta);
            var l = new List<string>();
            foreach (string id in c.seleccionats)
            {
                if (l.Count >= maxim) break;
                IngredientSO i = Config != null ? Config.Ingredient(id) : null;
                if (i != null && !l.Contains(id) && ModelDeCuina.Permes(i.Def, _territori, panta)) l.Add(id);
            }
            if (l.Count == 0 && maxim > 0)
            {
                List<IngredientSO> permesos = Permesos(panta);
                if (permesos.Count > 0) l.Add(permesos[0].id);
            }
            return l;
        }

        // Quantes en pot triar un pantà amb aquestes granotes.
        public int MaximDeMosques(int panta, int granotes) => ModelDeCuina.MaximDeMosques(granotes, Permesos(panta).Count);

        // Deixa només les que es poden caçar (si n'hi havia de més, les últimes fora).
        public void Retallar(int panta, int maxim)
        {
            ControlDePanta c = Control(panta);
            List<string> bones = Triades(panta, maxim);
            if (bones.Count == c.seleccionats.Count && bones.TrueForAll(c.seleccionats.Contains)) return;
            c.seleccionats.Clear();
            c.seleccionats.AddRange(bones);
        }

        // Activa o treu una mosca d'un pantà: n'ha de quedar com a mínim una i
        // no n'hi pot haver més que granotes ('maxim'); si ja n'hi ha tantes,
        // la nova ocupa el lloc de la més antiga.
        public bool AlternarIngredient(int panta, string id, int maxim)
        {
            ControlDePanta c = Control(panta);
            Retallar(panta, maxim);
            if (c.seleccionats.Contains(id))
            {
                if (c.seleccionats.Count <= 1) return false;
                c.seleccionats.Remove(id);
            }
            else
            {
                IngredientSO i = Config != null ? Config.Ingredient(id) : null;
                if (i == null || !ModelDeCuina.Permes(i.Def, _territori, panta)) return false;
                ModelDeCuina.Triar(c.seleccionats, id, maxim);
            }
            EnCanvi?.Invoke();
            return true;
        }

        // Una granota té la mosca a punt i no la pot guardar.
        public void AvisarQueEsPle() => EnRebostPle?.Invoke();

        // Una granota l'ha caçat. Si l'inventari és ple, es perd.
        public bool AfegirIngredient(string id, Vector3 on)
        {
            if (!Activa || string.IsNullOrEmpty(id)) return false;
            bool hiCap = ModelDeCuina.Afegir(_dades, id, 1, Capacitat) > 0;
            EnIngredientCacat?.Invoke(id, on, hiCap);
            if (!hiCap || Ple) EnRebostPle?.Invoke();
            EnCanvi?.Invoke();
            return hiCap;
        }

        // ---------------------------------------------------------------
        // Comandes
        // ---------------------------------------------------------------

        public IReadOnlyList<ComandaGuardada> Comandes => _dades.comandes;

        public bool PotServir(int i) => i >= 0 && i < _dades.comandes.Count && ModelDeCuina.PotServir(_dades, _dades.comandes[i]);

        public bool HiHaComandesPerServir
        {
            get
            {
                for (int i = 0; i < _dades.comandes.Count; i++) if (PotServir(i)) return true;
                return false;
            }
        }

        public int ComandesActives
        {
            get
            {
                int n = 0;
                foreach (ComandaGuardada c in _dades.comandes) if (c != null && c.activa) n++;
                return n;
            }
        }

        // El que paga una comanda ara: els seus segons × el que fa una granota.
        public double Recompensa(ComandaGuardada c) =>
            c != null && GameManager.Instancia != null ? c.segonsDeRecompensa * GameManager.Instancia.IngresDUnaGranota() : 0;

        // ---------------------------------------------------------------
        // El rebost: s'amplia amb diners
        // ---------------------------------------------------------------

        public int NivellDelRebost => _dades.nivellDelRebost;
        public int PlacesPerAmpliacio => Receptari != null ? Receptari.p.rebostPerNivell : 0;
        public bool RebostAlMaxim => Receptari == null || _dades.nivellDelRebost >= Receptari.p.nivellsDelRebost;

        // -1 si ja és al màxim.
        public double PreuDAmpliarElRebost =>
            Receptari == null || GameManager.Instancia == null ? -1
                : ModelDeCuina.PreuDAmpliar(Receptari.p, _dades.nivellDelRebost, GameManager.Instancia.IngresDeReferencia());

        // Paga i amplia (qui crida ja ha comprovat que n'hi ha prou: CompraAmbGemes).
        public bool AmpliarElRebost()
        {
            double preu = PreuDAmpliarElRebost;
            if (preu < 0 || CurrencyManager.Instancia == null || !CurrencyManager.Instancia.GastarDoblers(preu)) return false;
            _dades.nivellDelRebost++;
            Desar();
            EnCanvi?.Invoke();
            return true;
        }

        // El que li falta a la comanda i, i què val en diners (els segons de
        // feina al ritme de referència): per pagar-ho amb gemes o un anunci.
        public List<(string id, int falta)> QueFalta(int i) =>
            i >= 0 && i < _dades.comandes.Count ? ModelDeCuina.QueFalta(_dades, _dades.comandes[i]) : new List<(string, int)>();

        public double ValorDelQueFalta(int i)
        {
            if (i < 0 || i >= _dades.comandes.Count || Receptari == null || GameManager.Instancia == null) return 0;
            return ModelDeCuina.FeinaQueFalta(Receptari, _dades, _dades.comandes[i]) * GameManager.Instancia.IngresDUnaGranota();
        }

        // Hi posa el que falta (pagat amb gemes o un anunci) i la serveix. Va
        // directe a la comanda: no compta per a la capacitat del rebost.
        public double ServirCompletant(int i)
        {
            if (i < 0 || i >= _dades.comandes.Count || !_dades.comandes[i].activa) return 0;
            foreach ((string id, int falta) in QueFalta(i)) _dades.Sumar(id, falta);
            return Servir(i);
        }

        // Torna els diners que ha pagat (0 si no s'ha pogut).
        public double Servir(int i)
        {
            if (!PotServir(i) || CurrencyManager.Instancia == null) return 0;
            ComandaGuardada c = _dades.comandes[i];
            double diners = Recompensa(c);
            ModelDeCuina.Servir(_dades, c);
            CurrencyManager.Instancia.AfegirDoblers(diners);
            EnComandaServida?.Invoke(diners, c);
            // Servida, el client següent arriba de seguida (rebutjar-la sí que fa esperar).
            c.activa = false;
            c.linies.Clear();
            c.properaUtc = 0;
            Tick();
            Desar();
            EnCanvi?.Invoke();
            return diners;
        }

        public bool Rebutjar(int i)
        {
            if (i < 0 || i >= _dades.comandes.Count || !_dades.comandes[i].activa) return false;
            Buidar(_dades.comandes[i], Config.segonsDespresDeRebutjar);
            return true;
        }

        private void Buidar(ComandaGuardada c, float segons)
        {
            c.activa = false;
            c.linies.Clear();
            c.properaUtc = DateTime.UtcNow.AddSeconds(segons).ToBinary();
            Desar();
            EnCanvi?.Invoke();
        }

        public double SegonsPerALaSeguent(ComandaGuardada c) =>
            c == null || c.activa ? 0 : Math.Max(0, (DateTime.FromBinary(c.properaUtc) - DateTime.UtcNow).TotalSeconds);

        // ---------------------------------------------------------------
        // La cua de la cuina
        // ---------------------------------------------------------------

        public int CuaMaxima => Config != null ? Config.cuaMaxima : 0;
        public IReadOnlyList<string> Cua => _dades.cua;
        public double ProgresDelPrimer => Receptari != null ? ModelDeCuina.ProgresDelPrimer(_dades, Receptari, DateTime.UtcNow) : 0;

        public bool PlatDesbloquejat(PlatSO p) => p != null && Receptari != null && ModelDeCuina.Desbloquejat(p.Def, Receptari, _territori, Comprats);
        public bool IngredientDesbloquejat(IngredientSO i) => i != null && ModelDeCuina.Desbloquejat(i.Def, _territori, Comprats);
        public bool TeElsIngredients(PlatSO p) => p != null && ModelDeCuina.TeElsIngredients(_dades, p.Def);

        public bool Encuar(string platId)
        {
            if (Receptari == null) return false;
            DefPlat plat = Receptari.Plat(platId);
            PlatSO so = Config.Plat(platId);
            if (plat == null || !PlatDesbloquejat(so)) return false;
            bool fet = ModelDeCuina.Encuar(_dades, plat, CuaMaxima, DateTime.UtcNow);
            if (fet) EnCanvi?.Invoke();
            return fet;
        }

        public bool Desencuar(int index)
        {
            if (Receptari == null) return false;
            bool fet = ModelDeCuina.Desencuar(_dades, Receptari, index, DateTime.UtcNow);
            if (fet) EnCanvi?.Invoke();
            return fet;
        }

        // Posa a la cua els plats que demanen les comandes i falten, mentre
        // hi hagi ingredients i lloc. Torna quants n'ha posat.
        public int CuinarPerALesComandes()
        {
            if (Receptari == null) return 0;
            int n = 0;
            foreach (string id in ModelDeCuina.PlatsQueFalten(_dades, Receptari))
                if (ModelDeCuina.Encuar(_dades, Receptari.Plat(id), CuaMaxima, DateTime.UtcNow)) n++;
            if (n > 0) EnCanvi?.Invoke();
            return n;
        }

        private static void Desar()
        {
            if (GameManager.Instancia != null) GameManager.Instancia.SaveGameData();
        }
    }
}
