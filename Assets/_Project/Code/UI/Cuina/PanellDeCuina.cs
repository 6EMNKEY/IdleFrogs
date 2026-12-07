using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La cuina (s'obre tocant el restaurant): el catàleg de plats (amb
    // scroll), la cua (fins a 100; cada plat tarda el seu temps) i el que hi
    // ha a l'inventari. Tocar un plat del catàleg o arrossegar-lo a la cua
    // l'hi posa (i se'n treuen ja els ingredients); tocar-lo a la cua el treu.
    // "Cuinar per a les comandes" posa a la cua el que demanen les comandes i
    // falta, mentre hi hagi ingredients.
    public class PanellDeCuina : MonoBehaviour
    {
        public static PanellDeCuina Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoTancar;

        [Header("Catàleg")]
        [SerializeField] private RectTransform contingutDelCataleg;
        [SerializeField] private TargetaDeRecepta plantillaDeRecepta;

        [Header("Cua")]
        [Tooltip("On es deixen anar els plats arrossegats")]
        [SerializeField] private RectTransform zonaDeLaCua;
        [SerializeField] private RectTransform contingutDeLaCua;
        [SerializeField] private CasellaDeCuina plantillaDeLaCua;
        [Tooltip("Opcional: el plat que es cuina ara, en gran (la icona, la barra i el temps que falta). " +
                 "Amb això, la llista de la cua comença pel segon")]
        [SerializeField] private GameObject cuinantAra;
        [SerializeField] private Image iconaCuinantAra;
        [Tooltip("L'emplenat de la barra: se li canvia l'àncora dreta (de 0 a 1)")]
        [SerializeField] private RectTransform barraCuinantAra;
        [SerializeField] private TMP_Text tempsCuinantAra;
        [Tooltip("\"Cua 12/100\"")]
        [SerializeField] private TMP_Text textCua;
        [SerializeField] private Button botoPerALesComandes;

        [Header("Inventari")]
        [SerializeField] private RectTransform contingutDInventari;
        [SerializeField] private CasellaDeCuina plantillaDInventari;
        [Tooltip("\"123/300\"")]
        [SerializeField] private TMP_Text textInventari;

        [Header("Missatges i arrossegar")]
        [SerializeField] private TMP_Text textMissatge;
        [Tooltip("La icona que segueix el dit mentre arrossegues (s'amaga sola)")]
        [SerializeField] private Image fantasma;

        private readonly List<TargetaDeRecepta> _receptes = new List<TargetaDeRecepta>();
        private readonly List<CasellaDeCuina> _cua = new List<CasellaDeCuina>();
        private readonly List<CasellaDeCuina> _inventari = new List<CasellaDeCuina>();
        private float _amagarMissatge;

        public bool EstaObert => arrel != null && arrel.activeSelf;

        // Per a la guia: la targeta d'un plat i on es deixa anar per cuinar-lo.
        public RectTransform ZonaDeLaCua => zonaDeLaCua;
        public RectTransform TargetaDe(string id)
        {
            foreach (TargetaDeRecepta t in _receptes)
                if (t != null && t.gameObject.activeInHierarchy && t.Plat != null && t.Plat.id == id) return (RectTransform)t.transform;
            return null;
        }

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            foreach (Component c in new Component[] { plantillaDeRecepta, plantillaDeLaCua, plantillaDInventari })
                if (c != null) c.gameObject.SetActive(false);
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            if (botoPerALesComandes != null) botoPerALesComandes.onClick.AddListener(PerALesComandes);
            if (fantasma != null) { fantasma.raycastTarget = false; fantasma.gameObject.SetActive(false); }
            if (textMissatge != null) textMissatge.text = string.Empty;
            Tenda.EnObrirLaCuina += Obrir;
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            Tenda.EnObrirLaCuina -= Obrir;
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            if (Instancia == this) Instancia = null;
        }

        private void Update()
        {
            PintarElQueEsCuina();
            if (_amagarMissatge > 0 && (_amagarMissatge -= Time.unscaledDeltaTime) <= 0 && textMissatge != null)
                textMissatge.text = string.Empty;
        }

        public void Obrir()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || !g.Activa) return;
            // Espatllat: tocar-lo ofereix reparar-lo (amb diners, o la resta amb gemes).
            if (!g.RestaurantReparat)
            {
                if (!g.ComandesObertes) return;
                double preu = g.PreuDelRestaurant;
                System.Action reparar = () => { if (g.RepararElRestaurant()) GestorDAudio.Sonar(So.Desbloquejar); };
                string enDiners = FormatadorDeNombres.Doblers(preu) + Icones.Moneda;
                if (CurrencyManager.Instancia != null && CurrencyManager.Instancia.doblersActuals >= preu)
                    FinestraDeConfirmacio.Preguntar(Textos.T("restaurant.titol"), Textos.F("restaurant.text", enDiners), reparar,
                                                    textAcceptar: enDiners);
                else
                    CompraAmbGemes.Intentar(preu, Textos.T("restaurant.titol"), enGemes => Textos.F("restaurant.text", enGemes), reparar);
                return;
            }
            GestorDAudio.Sonar(So.Obrir);
            if (arrel != null) { arrel.SetActive(true); arrel.transform.SetAsLastSibling(); }
            GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            GestorDeLaCuina.Instancia.EnCanvi += Refrescar;
            Refrescar();
            Analitica.Panell("Cuina", true);
        }

        // El plat d'ara: la icona, la barra i el temps que li falta (cada frame).
        private string _idCuinantAra;
        private void PintarElQueEsCuina()
        {
            if (cuinantAra == null || !EstaObert) return;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool hi = g != null && g.Cua.Count > 0;
            if (cuinantAra.activeSelf != hi) cuinantAra.SetActive(hi);
            if (!hi) { _idCuinantAra = null; return; }
            string id = g.Cua[0];
            if (id != _idCuinantAra)
            {
                _idCuinantAra = id;
                if (iconaCuinantAra != null) IconesDeCuina.Posar(iconaCuinantAra, id);
                InfoDObjecte.Posar(cuinantAra, id);
            }
            if (barraCuinantAra != null)
                barraCuinantAra.anchorMax = new Vector2(Mathf.Clamp01((float)g.ProgresDelPrimer), barraCuinantAra.anchorMax.y);
            if (tempsCuinantAra != null)
                tempsCuinantAra.text = FormatadorDeNombres.Temps(System.Math.Ceiling(g.SegonsQueFaltenDelPrimer));
        }

        public void Tancar()
        {
            Analitica.Panell("Cuina", false);
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
        }

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            CuinaConfigSO config = CuinaConfigSO.Actual;
            if (!EstaObert || g == null || config == null) return;

            // Catàleg: primer els que pots fer, després els que no, i els bloquejats al final.
            var plats = new List<PlatSO>();
            foreach (PlatSO p in config.plats) if (p != null) plats.Add(p);
            plats.Sort((a, b) => Ordre(a).CompareTo(Ordre(b)));
            Omplir(_receptes, plats.Count, plantillaDeRecepta, contingutDelCataleg);
            for (int i = 0; i < plats.Count; i++) _receptes[i].Omplir(plats[i], this);

            // Cua. Amb el plat d'ara en gran, la llista comença pel segon.
            IReadOnlyList<string> cua = g.Cua;
            int primer = cuinantAra != null ? 1 : 0;
            int n = Mathf.Max(0, cua.Count - primer);
            Omplir(_cua, n, plantillaDeLaCua, contingutDeLaCua, c =>
            {
                CasellaDeCuina casella = c;
                if (casella.Boto != null) casella.Boto.onClick.AddListener(() => Desencuar(casella.Index));
            });
            for (int i = 0; i < n; i++)
            {
                int k = i + primer;
                _cua[i].Index = k;
                _cua[i].Omplir(cua[k], string.Empty, k == 0 ? g.ProgresDelPrimer : -1);
            }
            PintarElQueEsCuina();
            if (textCua != null) textCua.text = Textos.F("cuina.cua", cua.Count, g.CuaMaxima);

            // Inventari: el que en tens (ingredients i plats).
            var tinc = new List<QuantitatGuardada>();
            foreach (QuantitatGuardada q in g.Dades.inventari) if (q != null && q.quantitat > 0) tinc.Add(q);
            Omplir(_inventari, tinc.Count, plantillaDInventari, contingutDInventari);
            for (int i = 0; i < tinc.Count; i++) _inventari[i].Omplir(tinc[i].id, tinc[i].quantitat.ToString());
            if (textInventari != null) textInventari.text = Textos.F("cuina.inventari", g.Total, g.Capacitat);
        }

        private static int Ordre(PlatSO p)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || !g.PlatDesbloquejat(p)) return 2;
            return g.TeElsIngredients(p) ? 0 : 1;
        }

        private static void Omplir<T>(List<T> llista, int quants, T plantilla, RectTransform pare, System.Action<T> enCrear = null) where T : Component
        {
            if (plantilla == null || pare == null) return;
            while (llista.Count < quants)
            {
                T nou = Instantiate(plantilla, pare);
                enCrear?.Invoke(nou);
                llista.Add(nou);
            }
            for (int i = 0; i < llista.Count; i++)
                if (llista[i].gameObject.activeSelf != (i < quants)) llista[i].gameObject.SetActive(i < quants);
        }

        // ---------------------------------------------------------------

        public void Encuar(PlatSO plat)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || plat == null) return;
            if (!g.PlatDesbloquejat(plat)) { Error("cuina.bloquejat"); return; }
            if (g.Cua.Count >= g.CuaMaxima) { Error("cuina.cua_plena"); return; }
            if (!g.TeElsIngredients(plat)) { Error("cuina.falten"); return; }
            if (g.Encuar(plat.id)) GestorDAudio.Sonar(So.Comprar);
        }

        private void Desencuar(int index)
        {
            // El que ja es cuina no es pot treure.
            if (index == 0) { GestorDAudio.Sonar(So.Error); Missatge(Textos.T("cuina.ja_es_cuina")); return; }
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null) return;
            // Amb el rebost ple, els ingredients que no hi caben es perden: es pregunta.
            var perduts = g.PerdutsEnDesencuar(index);
            if (perduts.Count == 0) { if (g.Desencuar(index)) GestorDAudio.Sonar(So.Cancellar); return; }
            string plat = index < g.Cua.Count ? g.Cua[index] : null;
            var icones = new List<IconaDeConfirmacio>();
            foreach ((string id, int n) in perduts)
                icones.Add(new IconaDeConfirmacio(IconesDeCuina.Sprite(id), IconesDeCuina.Color(id), $"x{n}", id));
            GestorDAudio.Sonar(So.Error);
            FinestraDeConfirmacio.Preguntar(
                Textos.T("cuina.rebost_ple_titol"),
                Textos.T("cuina.es_perdran"),
                () =>
                {
                    // Mentre es pensava, la cua pot haver avançat: el mateix plat, on sigui ara.
                    int ara = -1;
                    for (int i = 1; i < g.Cua.Count; i++) if (g.Cua[i] == plat) { ara = i; break; }
                    if (ara > 0 && g.Desencuar(ara)) GestorDAudio.Sonar(So.Cancellar);
                },
                perillosa: true,
                icones: icones);
        }

        private void PerALesComandes()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null) return;
            int n = g.CuinarPerALesComandes();
            if (n > 0)
            {
                GestorDAudio.Sonar(So.Comprar);
                Missatge(Textos.F("cuina.posats", n));
            }
            else Error("cuina.res_per_cuinar");
        }

        private void Error(string clau)
        {
            GestorDAudio.Sonar(So.Error);
            Missatge(Textos.T(clau));
        }

        private void Missatge(string text)
        {
            if (textMissatge == null) return;
            textMissatge.text = text;
            _amagarMissatge = 2.5f;
        }

        // ---------------------------------------------------------------
        // Arrossegar del catàleg a la cua
        // ---------------------------------------------------------------

        public void ComencarArrossegament(PlatSO plat, Vector2 pos)
        {
            if (fantasma == null || plat == null) return;
            IconesDeCuina.Posar(fantasma, plat.id);
            fantasma.gameObject.SetActive(true);
            fantasma.transform.SetAsLastSibling();
            MoureArrossegament(pos);
        }

        public void MoureArrossegament(Vector2 pos)
        {
            if (fantasma == null || !fantasma.gameObject.activeSelf) return;
            var pare = (RectTransform)fantasma.transform.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(pare, pos, null, out Vector2 local))
                ((RectTransform)fantasma.transform).anchoredPosition = local;
        }

        public void AcabarArrossegament(PlatSO plat, Vector2 pos)
        {
            if (fantasma != null) fantasma.gameObject.SetActive(false);
            if (zonaDeLaCua != null && RectTransformUtility.RectangleContainsScreenPoint(zonaDeLaCua, pos, null))
                Encuar(plat);
        }
    }
}
