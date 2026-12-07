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

        // Algun pantà té una granota lliure per caçar (al primer territori, quan
        // el segon pantà arriba a la segona granota): fins llavors no hi ha
        // clients, ni cuina, ni comandes. Es mira a cada Tick.
        public bool Desbloquejada => Activa && _desbloquejada;
        private bool _desbloquejada;

        // Ja hi ha clients (al primer territori, amb el tren i els diners de la guia).
        public bool ComandesObertes => Activa && _dades.comandesObertes;

        // ---------------------------------------------------------------
        // El restaurant: està espatllat fins que es repara (no es cuina ni es
        // demanen plats fins llavors)
        // ---------------------------------------------------------------

        public bool RestaurantReparat => Activa && _dades.restaurantReparat;
        public double PreuDelRestaurant => Config != null ? Config.preuDelRestaurant : 0;
        public event Action EnRestaurantReparat;

        // Paga i el repara (qui crida ja ha comprovat que n'hi ha prou: CompraAmbGemes).
        public bool RepararElRestaurant()
        {
            if (!Activa || _dades.restaurantReparat || CurrencyManager.Instancia == null) return false;
            if (!CurrencyManager.Instancia.GastarDoblers(PreuDelRestaurant)) return false;
            _dades.restaurantReparat = true;
            Analitica.Registrar("restaurant_reparat");
            Desar();
            EnRestaurantReparat?.Invoke();
            EnCanvi?.Invoke();
            return true;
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
            GameManager gm = GameManager.Instancia;
            bool abans = _desbloquejada;
            _desbloquejada = gm != null && gm.HiHaGranotaPerCacar;
            canvi |= abans != _desbloquejada;

            // Els clients arriben amb els diners de la guia (900; i el tren al nivell, si n'hi ha)
            // (o, als altres territoris, amb una granota lliure). Un cop, per sempre.
            if (!_dades.comandesObertes && gm != null && CurrencyManager.Instancia != null &&
                ((gm.NivellDelTren >= Config.nivellDelTrenPerLesComandes &&
                  CurrencyManager.Instancia.doblersActuals >= Config.doblersPerLesComandes) ||
                 (_territori > 0 && _desbloquejada)))
            {
                _dades.comandesObertes = true;
                canvi = true;
            }
            if (!_dades.comandesObertes) return canvi;

            int tram = gm != null ? gm.TramActual : 0;
            canvi |= ModelDeCuina.OmplirComandes(_dades, Receptari, _territori, Comprats, ara, Config.segonsPerNovaComanda, _atzar, tram,
                                                 Fixes(), FixesDisponibles(), _dades.restaurantReparat);
            return canvi;
        }

        // Les comandes fixes de la guia: només al primer territori.
        private List<ModelDeCuina.ComandaFixa> Fixes()
        {
            var l = new List<ModelDeCuina.ComandaFixa>();
            if (_territori != 0 || Config.comandesDeLaGuia == null) return l;
            foreach (ComandaDeLaGuia c in Config.comandesDeLaGuia)
                l.Add(new ModelDeCuina.ComandaFixa(c != null ? c.id : string.Empty, c != null ? c.quantitat : 1));
            return l;
        }

        private List<bool> FixesDisponibles()
        {
            var l = new List<bool>();
            if (_territori != 0 || Config.comandesDeLaGuia == null) return l;
            double tinc = CurrencyManager.Instancia != null ? CurrencyManager.Instancia.doblersActuals : 0;
            foreach (ComandaDeLaGuia c in Config.comandesDeLaGuia)
                l.Add(c != null && Receptari != null && (Receptari.EsIngredient(c.id) || Receptari.Plat(c.id) != null) && tinc >= c.doblers);
            return l;
        }

        // ---------------------------------------------------------------
        // Carregar i desar (el GameManager, en entrar al territori i en desar)
        // ---------------------------------------------------------------

        // Les caces van per rellotge (ModelDeCuina): el que ha passat amb el joc
        // tancat ja hi és; cada granota en porta com a molt una (Panta).
        public void Carregar(DadesDeCuina dades, int territori, double segonsFora)
        {
            _dades = dades ?? new DadesDeCuina();
            _dades.Reparar();
            ModelDeCuina.Reanomenar(_dades, ModelDeCuina.NomsNous);
            if (Receptari != null) ModelDeCuina.Netejar(_dades, Receptari);
            _territori = territori;
            _carregada = true;
            Tick();
            EnCanvi?.Invoke();
        }

        public DadesDeCuina Guardar() => _dades;

        // ---------------------------------------------------------------
        // Les mosques caçades: a la bombolla o, amb la recollida automàtica,
        // directes al rebost (si hi caben)
        // ---------------------------------------------------------------

        // (pantà, ingredients, on): s'han recollit (la UI els fa volar al rebost).
        public event Action<int, List<string>, Vector3> EnRecollir;

        public bool AutoRecollir
        {
            get => GameManager.Instancia != null && GameManager.Instancia.AutoRecollir;
            set
            {
                if (GameManager.Instancia == null) return;
                GameManager.Instancia.AutoRecollir = value;
                EnCanvi?.Invoke();
            }
        }

        // La granota k ha deixat la seva mosca a la cistella.
        public void Lliurar(int panta, int k, string id, Vector3 on)
        {
            ControlDePanta c = Control(panta);
            ModelDeCuina.Aturar(c, k);
            // Recollida automàtica: directe al rebost, sense bombolla ni animació.
            bool sola = AutoRecollir && ModelDeCuina.Afegir(_dades, id, 1, Capacitat) > 0;
            if (!sola) ModelDeCuina.PosarPendent(c, k, id);
            Analitica.Registrar("caca_acabada", ("id", id), ("panta", panta), ("granota", k), ("auto", sola));
            Desar();
            EnCanvi?.Invoke();
        }

        public bool TeBombolles(int panta)
        {
            ControlDePanta c = _dades.Control(panta);
            if (c?.pendents == null) return false;
            foreach (string p in c.pendents) if (!string.IsNullOrEmpty(p)) return true;
            return false;
        }

        // Recull les bombolles d'un pantà (les que hi caben). Torna si n'ha recollit cap.
        public bool Recollir(int panta, Vector3 on)
        {
            ControlDePanta c = _dades.Control(panta);
            if (c?.pendents == null) return false;
            var recollits = new List<string>();
            for (int k = 0; k < c.pendents.Count; k++)
            {
                string id = c.pendents[k];
                if (string.IsNullOrEmpty(id)) continue;
                if (ModelDeCuina.Afegir(_dades, id, 1, Capacitat) <= 0) break;
                c.pendents[k] = string.Empty;
                recollits.Add(id);
            }
            if (recollits.Count == 0) { EnRebostPle?.Invoke(); Analitica.Registrar("rebost_ple", ("panta", panta)); return false; }
            Analitica.Registrar("recollida", ("panta", panta), ("quantes", recollits.Count));
            EnRecollir?.Invoke(panta, recollits, on);
            Desar();
            EnCanvi?.Invoke();
            return true;
        }

        // Acabar ara la caça de la granota k (anunci o gemes).
        public void AcabarLaCaca(int panta, int k, string id)
        {
            if (Receptari == null) return;
            ModelDeCuina.Acabar(Control(panta), k, Receptari.SegonsDeCaca(id), DateTime.UtcNow);
            EnCanvi?.Invoke();
        }

        // El que val en diners el temps que li falta (per a les gemes i l'anunci).
        public double ValorDeLaCaca(int panta, int k, string id)
        {
            if (Receptari == null || GameManager.Instancia == null) return 0;
            double falten = ModelDeCuina.SegonsQueFalten(Control(panta), k, Receptari.SegonsDeCaca(id), DateTime.UtcNow);
            return falten * GameManager.Instancia.IngresDUnaGranota();
        }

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

        // Un pantà nou: totes les granotes fent diners.
        public ControlDePanta Control(int panta)
        {
            ControlDePanta c = _dades.Control(panta);
            if (c != null) return c;
            c = new ControlDePanta { panta = panta };
            _dades.pantans.Add(c);
            return c;
        }

        // (pantà, granota): una granota ha canviat de feina (per a la guia).
        public event Action<int, int> EnAssignar;

        // La guia la posa mentre ensenya a caçar: les caces no avancen soles
        // (s'acaben des de la granota). Les que ja s'han acabat sí que arriben.
        public bool CacesAturades { get; set; }

        // Posa la granota k d'un pantà a fer diners (id buit) o a caçar una mosca
        // que aquell pantà pugui caçar.
        public bool AssignarGranota(int panta, int k, string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                if (Config != null && k < Config.granotesSempreADiners) return false;
                IngredientSO i = Config != null ? Config.Ingredient(id) : null;
                if (i == null || !ModelDeCuina.Permes(i.Def, _territori, panta)) return false;
            }
            ControlDePanta c = Control(panta);
            if (ModelDeCuina.Assignacio(c, k) == (id ?? string.Empty)) return false;
            ModelDeCuina.Assignar(c, k, id);
            Analitica.Registrar("granota_assignada", ("panta", panta), ("granota", k), ("a", string.IsNullOrEmpty(id) ? "or" : id));
            EnAssignar?.Invoke(panta, k);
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

        // Gemes per acabar ara una feina que dura aquests segons.
        public int GemesDeTemps(double segons) =>
            Config != null ? ModelDeCuina.GemesDeTemps(segons, Config.gemesPerHoraDeFeina, Config.minimDeGemesDeFeina) : 0;

        // El temps de caçar (i cuinar) el que falta a una comanda.
        public double SegonsDelQueFalta(int i)
        {
            if (i < 0 || i >= _dades.comandes.Count || Receptari == null) return 0;
            return ModelDeCuina.FeinaQueFalta(Receptari, _dades, _dades.comandes[i]);
        }

        public double ValorDelQueFalta(int i)
        {
            if (i < 0 || i >= _dades.comandes.Count || Receptari == null || GameManager.Instancia == null) return 0;
            return ModelDeCuina.FeinaQueFalta(Receptari, _dades, _dades.comandes[i]) * GameManager.Instancia.IngresDUnaGranota();
        }

        // Hi posa el que falta (pagat amb gemes o un anunci) i la serveix. Va
        // directe a la comanda: no compta per a la capacitat del rebost.
        // Com s'ha completat la que se serveix ara ("gemes" o "video"), per a l'analítica.
        private string _completadaAmb;

        public double ServirCompletant(int i, string amb = null)
        {
            _completadaAmb = amb;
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
            Analitica.Registrar("comanda_servida", ("rang", c.rang), ("linies", c.linies.Count), ("diners", Analitica.Log10(diners)),
                                ("guiada", c.guiada > 0), ("completada_amb", _completadaAmb ?? "res"));
            _completadaAmb = null;
            EnComandaServida?.Invoke(diners, c);
            // Una de fixa de la guia, ja feta: no torna.
            if (c.guiada > 0 && !_dades.guiadesFetes.Contains(c.guiada)) _dades.guiadesFetes.Add(c.guiada);
            c.guiada = 0;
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
            Analitica.Registrar("comanda_rebutjada", ("rang", _dades.comandes[i].rang), ("guiada", _dades.comandes[i].guiada > 0));
            Buidar(_dades.comandes[i], Config.segonsDespresDeRebutjar);
            return true;
        }

        private void Buidar(ComandaGuardada c, float segons)
        {
            c.activa = false;
            c.guiada = 0;   // si era fixa, tornarà a sortir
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
        // El que li falta al plat que es cuina ara (0 si no se'n cuina cap).
        public double SegonsQueFaltenDelPrimer
        {
            get
            {
                if (Receptari == null || _dades.cua.Count == 0) return 0;
                DefPlat p = Receptari.Plat(_dades.cua[0]);
                return p == null ? 0 : Math.Max(0, p.segonsDeCuina * (1 - ProgresDelPrimer));
            }
        }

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
            if (fet) { Analitica.Registrar("plat_encuat", ("id", platId)); EnCanvi?.Invoke(); }
            return fet;
        }

        // El que es perdria en treure de la cua el plat index (el rebost és ple).
        public List<(string id, int quants)> PerdutsEnDesencuar(int index) =>
            Receptari != null ? ModelDeCuina.PerdutsEnDesencuar(_dades, Receptari, index, Capacitat) : new List<(string, int)>();

        public bool Desencuar(int index)
        {
            if (Receptari == null) return false;
            string plat = index >= 0 && index < _dades.cua.Count ? _dades.cua[index] : null;
            int perduts = 0;
            foreach ((string _, int n) in PerdutsEnDesencuar(index)) perduts += n;
            bool fet = ModelDeCuina.Desencuar(_dades, Receptari, index, DateTime.UtcNow, Capacitat);
            if (fet) Analitica.Registrar("plat_cancellat", ("id", plat), ("perduts", perduts));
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
