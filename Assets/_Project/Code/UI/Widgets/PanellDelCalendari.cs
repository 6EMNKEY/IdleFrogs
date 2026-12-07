using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El calendari del regal gratis: 31 caselles, una per dia. Es recull la
    // d'avui (tocant-la o amb el botó, o x2 amb un anunci) i l'endemà toca
    // la següent. Passats els 31 dies, una pàgina nova amb els del cicle.
    public class PanellDelCalendari : MonoBehaviour
    {
        public static PanellDelCalendari Instancia { get; private set; }

        public const int Caselles = 31;
        private const int Columnes = 7;

        [Tooltip("El que s'encén i s'apaga")]
        [SerializeField] private GameObject arrel;
        [SerializeField] private TMP_Text titol;
        [Tooltip("\"Dia 3/31\"")]
        [SerializeField] private TMP_Text textDia;
        [Tooltip("On van les caselles (amb un GridLayoutGroup): la mida es calcula per fer-ne 7 per fila")]
        [SerializeField] private RectTransform graella;
        [SerializeField] private CasellaDelCalendari plantilla;
        [SerializeField] private Button botoRecollir;
        [Tooltip("\"Recollir\" o \"Torna en 5h\"")]
        [SerializeField] private TMP_Text textRecollir;
        [Tooltip("Opcional: recollir-ho x2 amb un anunci")]
        [SerializeField] private Button botoX2Anunci;
        [SerializeField] private TMP_Text textX2Anunci;
        [SerializeField] private Button botoTancar;

        private readonly List<CasellaDelCalendari> _caselles = new List<CasellaDelCalendari>();
        private RectTransform _origen;
        private float _properRefresc;

        public bool EstaObert => arrel != null && arrel.activeSelf;

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            Instancia = this;
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            if (botoRecollir != null) botoRecollir.onClick.AddListener(() => Recollir(_origen));
            if (botoX2Anunci != null) botoX2Anunci.onClick.AddListener(RecollirDoble);
            if (plantilla != null) plantilla.gameObject.SetActive(false);
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        // origen: d'on surten les monedes si es recull amb el botó (la targeta del regal).
        public void Obrir(RectTransform origen = null)
        {
            _origen = origen;
            if (arrel == null) return;
            if (!arrel.activeSelf) GestorDAudio.Sonar(So.Obrir);
            arrel.SetActive(true);
            arrel.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            AjustarLaGraella();
            Pintar();
            Analitica.Panell("Calendari", true);
        }

        public void Tancar()
        {
            Analitica.Panell("Calendari", false);
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
            if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.Refrescar();
        }

        private void Update()
        {
            if (!EstaObert || Time.unscaledTime < _properRefresc) return;
            _properRefresc = Time.unscaledTime + 1f;
            Botons();
        }

        // 7 per fila i les files que calguin, que omplin la graella.
        private void AjustarLaGraella()
        {
            if (graella == null) return;
            var g = graella.GetComponent<GridLayoutGroup>();
            if (g == null) return;
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = Columnes;
            int files = (Caselles + Columnes - 1) / Columnes;
            Rect r = graella.rect;
            float amplada = (r.width - g.padding.horizontal - g.spacing.x * (Columnes - 1)) / Columnes;
            float alcada = (r.height - g.padding.vertical - g.spacing.y * (files - 1)) / files;
            if (amplada > 0 && alcada > 0) g.cellSize = new Vector2(amplada, alcada);
        }

        private void Pintar()
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null || plantilla == null || graella == null) return;

            int recollits = g.DiesDelCalendariRecollits;
            bool pot = g.PotRecollirElCalendari;
            // La pàgina del dia d'avui (si ja s'ha recollit, la del que s'ha recollit).
            int avui = pot ? recollits : Mathf.Max(0, recollits - 1);
            int inici = avui - avui % Caselles;

            while (_caselles.Count < Caselles)
            {
                CasellaDelCalendari c = Instantiate(plantilla, graella);
                c.gameObject.SetActive(true);
                _caselles.Add(c);
            }
            for (int i = 0; i < Caselles; i++)
            {
                int k = inici + i;
                var estat = k < recollits ? CasellaDelCalendari.Estat.Recollida
                          : k == recollits && pot ? CasellaDelCalendari.Estat.Avui
                          : CasellaDelCalendari.Estat.Futura;
                _caselles[i].Pintar(this, i + 1, g.DiaNDelCalendari(k), estat);
            }

            if (titol != null) titol.text = Textos.T(g.EsElMesInicial ? "botiga.benvinguda" : "botiga.calendari");
            if (textDia != null) textDia.text = Textos.F("botiga.dia", avui - inici + 1, Caselles);
            Botons();
        }

        private void Botons()
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null) return;
            bool pot = g.PotRecollirElCalendari;
            if (botoRecollir != null) botoRecollir.interactable = pot;
            if (textRecollir != null) textRecollir.text = pot ? Textos.T("botiga.recollir")
                : Textos.F("botiga.torna", FormatadorDeNombres.TempsCurt(SegonsFinsDema()));
            if (botoX2Anunci != null && botoX2Anunci.gameObject.activeSelf != pot) botoX2Anunci.gameObject.SetActive(pot);
            if (textX2Anunci != null) textX2Anunci.text = Textos.F("anunci.xn", FormatadorDeNombres.Factor(g.FactorDelVideoDeRegal));
        }

        private static double SegonsFinsDema() =>
            System.Math.Max(0, (System.DateTime.Today.AddDays(1) - System.DateTime.Now).TotalSeconds);

        // origen: la casella tocada (o la targeta); d'allà volen les monedes.
        public void Recollir(RectTransform origen)
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null || !g.PotRecollirElCalendari) return;
            RectTransform des = origen != null ? origen : CasellaDAvui();
            List<Recompensa> donades = g.RecollirElCalendari();
            Rebut(donades, des, false);
        }

        private void RecollirDoble()
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null) return;
            RectTransform des = CasellaDAvui();
            g.RecollirElCalendariAmbAnunci(donades => Rebut(donades, des, true));
        }

        private void Rebut(List<Recompensa> donades, RectTransform des, bool doble)
        {
            if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.Rebut(donades, des, doble);
            Pintar();
        }

        // La casella que es pot recollir ara (la guia hi apunta); null si no n'hi ha.
        public RectTransform CasellaPerRecollir =>
            EstaObert && GestorDeBotiga.Instancia != null && GestorDeBotiga.Instancia.PotRecollirElCalendari ? CasellaDAvui() : null;

        private RectTransform CasellaDAvui()
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null || _caselles.Count == 0) return _origen;
            int i = g.DiesDelCalendariRecollits % Caselles;
            return i < _caselles.Count ? (RectTransform)_caselles[i].transform : _origen;
        }
    }
}
