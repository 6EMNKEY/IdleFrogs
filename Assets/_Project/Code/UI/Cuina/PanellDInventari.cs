using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // L'inventari, amb pestanyes: mosques i menjar (el rebost del territori on
    // ets, amb el tope i el botó d'ampliar-lo), materials (encara cap) i
    // objectes (les pocions i els sacs d'or, que es fan servir tocant-los, i el
    // que tens de la botiga: el multiplicador que corre, els permanents, el passi). Global (Resources/UIGlobal): l'obren el botó del
    // mapa i el del HUD del país.
    public class PanellDInventari : MonoBehaviour
    {
        public static PanellDInventari Instancia { get; private set; }

        public enum Pestanya { Mosques, Menjar, Materials, Objectes }

        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoTancar;
        [SerializeField] private TMP_Text textTitol;

        [Header("Pestanyes (en l'ordre de Pestanya)")]
        [SerializeField] private Button[] pestanyes = new Button[4];
        [SerializeField] private Color colorDePestanya = new Color(0.78f, 0.68f, 0.55f);
        [SerializeField] private Color colorDePestanyaTriada = new Color(0.98f, 0.92f, 0.78f);

        [Header("Llista")]
        [SerializeField] private RectTransform contingut;
        [SerializeField] private CasellaDeCuina plantilla;
        [Tooltip("\"Encara no tens res\"")]
        [SerializeField] private TMP_Text textBuit;

        [Header("Peu del rebost (mosques i menjar)")]
        [Tooltip("El total i el botó d'ampliar: només a les pestanyes del rebost")]
        [SerializeField] private GameObject peuDelRebost;
        [Tooltip("\"23/25\"")]
        [SerializeField] private TMP_Text textTotal;

        private readonly List<CasellaDeCuina> _caselles = new List<CasellaDeCuina>();
        private Pestanya _pestanya = Pestanya.Mosques;
        private float _rellotge;

        public bool EstaObert => arrel != null && arrel.activeSelf;

        private struct Element
        {
            public string id;        // de la cuina (icona i nom d'allà) o null
            public Sprite dibuix;
            public Color color;
            public string text;      // a la cantonada: quantes (o "x2")
            public string titol;     // mantenir premut, si no és de la cuina
            public string descripcio;
            public ObjecteDInventariSO objecte; // tocar-lo el fa servir
        }

        // L'objecte de cada casella (per saber què fer en tocar-la).
        private readonly List<ObjecteDInventariSO> _objecteDeLaCasella = new List<ObjecteDInventariSO>();

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (plantilla != null) plantilla.gameObject.SetActive(false);
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            for (int i = 0; i < pestanyes.Length; i++)
            {
                if (pestanyes[i] == null) continue;
                var p = (Pestanya)i;
                pestanyes[i].onClick.AddListener(() => Triar(p));
            }
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        public void Obrir() => Obrir(_pestanya);

        public void Obrir(Pestanya pestanya)
        {
            _pestanya = pestanya;
            GestorDAudio.Sonar(So.Obrir);
            if (arrel != null) { arrel.SetActive(true); arrel.transform.SetAsLastSibling(); }
            Refrescar();
            Analitica.Panell("Inventari", true);
        }

        public void Tancar()
        {
            Analitica.Panell("Inventari", false);
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
        }

        private void Triar(Pestanya p)
        {
            if (p == _pestanya) return;
            GestorDAudio.Sonar(So.Toc);
            _pestanya = p;
            Refrescar();
        }

        // Obert, es repinta (el rebost s'omple, el multiplicador compta enrere).
        private void Update()
        {
            if (!EstaObert) return;
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            Refrescar();
        }

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            PaisSO pais = GestorDePaisos.Instancia != null ? GestorDePaisos.Instancia.PaisActual : null;
            if (textTitol != null)
                textTitol.text = g != null && pais != null ? Textos.F("inventari.titol", pais.NomDelTerritori(g.Territori))
                    : Textos.F("inventari.titol", string.Empty).TrimEnd(' ', '·');

            for (int i = 0; i < pestanyes.Length; i++)
                if (pestanyes[i] != null && pestanyes[i].image != null)
                    pestanyes[i].image.color = i == (int)_pestanya ? colorDePestanyaTriada : colorDePestanya;

            List<Element> elements = Elements(g);
            while (_caselles.Count < elements.Count)
            {
                CasellaDeCuina nova = Instantiate(plantilla, contingut);
                int index = _caselles.Count;
                _caselles.Add(nova);
                _objecteDeLaCasella.Add(null);
                if (nova.Boto != null) nova.Boto.onClick.AddListener(() => Tocar(index));
            }
            for (int i = 0; i < _caselles.Count; i++)
            {
                bool hi = i < elements.Count;
                _caselles[i].gameObject.SetActive(hi);
                if (!hi) continue;
                Element e = elements[i];
                _objecteDeLaCasella[i] = e.objecte;
                if (e.id != null) _caselles[i].Omplir(e.id, e.text);
                else
                {
                    _caselles[i].OmplirAmb(e.dibuix, e.color, e.text);
                    InfoDObjecte.Posar(_caselles[i].gameObject, e.titol, e.descripcio);
                }
            }

            bool rebost = _pestanya == Pestanya.Mosques || _pestanya == Pestanya.Menjar;
            if (peuDelRebost != null) peuDelRebost.SetActive(rebost && g != null && g.Activa);
            if (textTotal != null && g != null) textTotal.text = Textos.F("cuina.inventari", g.Total, g.Capacitat);
            if (textBuit != null)
            {
                textBuit.gameObject.SetActive(elements.Count == 0);
                textBuit.text = Textos.T(_pestanya switch
                {
                    Pestanya.Mosques => "inventari.buit",
                    Pestanya.Menjar => "inventari.buit_plats",
                    Pestanya.Materials => "inventari.buit_materials",
                    _ => "inventari.buit_objectes",
                });
            }
        }

        private List<Element> Elements(GestorDeLaCuina g)
        {
            var l = new List<Element>();
            switch (_pestanya)
            {
                case Pestanya.Mosques:
                case Pestanya.Menjar:
                    if (g == null || g.Receptari == null) break;
                    bool mosques = _pestanya == Pestanya.Mosques;
                    foreach (QuantitatGuardada q in g.Dades.inventari)
                    {
                        if (q == null || q.quantitat <= 0 || g.Receptari.EsIngredient(q.id) != mosques) continue;
                        l.Add(new Element { id = q.id, text = q.quantitat.ToString() });
                    }
                    break;
                case Pestanya.Materials:
                    // Encara no n'hi ha cap al joc.
                    break;
                case Pestanya.Objectes:
                    GestorDeBotiga b = GestorDeBotiga.Instancia;
                    if (b == null) break;
                    foreach ((ObjecteDInventariSO o, int n) in b.Objectes())
                        l.Add(new Element
                        {
                            dibuix = o.icona, color = Color.white, text = n.ToString(), objecte = o,
                            titol = TextosDeBotiga.Nom(o), descripcio = TextosDeBotiga.Explicacio(o),
                        });
                    MultiplicadorActiu m = b.MultiplicadorActiu;
                    if (m != null && m.segonsRestants > 0)
                        l.Add(Objecte(new Color(0.95f, 0.75f, 0.2f), $"x{FormatadorDeNombres.Factor(m.factor)}",
                            Textos.F("inventari.multiplicador", FormatadorDeNombres.Factor(m.factor), FormatadorDeNombres.Temps(m.segonsRestants))));
                    if (b.FactorPermanent > 1) l.Add(Objecte(new Color(0.95f, 0.55f, 0.15f), "x2", Textos.T("inventari.x2")));
                    if (b.SenseAnuncis) l.Add(Objecte(new Color(0.5f, 0.6f, 0.9f), string.Empty, Textos.T("inventari.sense_anuncis")));
                    if (b.OfflineX2) l.Add(Objecte(new Color(0.55f, 0.8f, 0.6f), "x2", Textos.T("inventari.offline_x2")));
                    if (b.PaseActiu) l.Add(Objecte(new Color(0.8f, 0.5f, 0.85f), $"{b.DiesDelPase}d", Textos.F("inventari.pase", b.DiesDelPase)));
                    break;
            }
            return l;
        }

        // Tocar una poció o un sac: es pregunta i es fa servir.
        private void Tocar(int index)
        {
            if (index < 0 || index >= _objecteDeLaCasella.Count) return;
            ObjecteDInventariSO o = _objecteDeLaCasella[index];
            GestorDeBotiga b = GestorDeBotiga.Instancia;
            if (o == null || b == null || b.Quants(o) <= 0) return;
            GestorDAudio.Sonar(So.Toc);
            var origen = (RectTransform)_caselles[index].transform;
            FinestraDeConfirmacio.Preguntar(
                Textos.F("objecte.usar_titol", TextosDeBotiga.Nom(o)),
                TextosDeBotiga.Explicacio(o) + "\n" + Textos.F("objecte.tens", b.Quants(o)),
                () => FerServir(o, origen),
                textAcceptar: Textos.T("objecte.usar"));
        }

        private void FerServir(ObjecteDInventariSO o, RectTransform origen)
        {
            GestorDeBotiga b = GestorDeBotiga.Instancia;
            Recompensa efecte = b != null ? b.FerServir(o) : null;
            if (efecte == null) return;
            GestorDAudio.Sonar(o.tipus == TipusDObjecte.Pocio ? So.Potenciador : So.Recompensa);
            if (efecte.tipus == TipusDeRecompensa.TempsDIngressos && EfecteDeRecompensa.Instancia != null && origen != null)
                EfecteDeRecompensa.Instancia.LlancarDesDe(TipusDeMoneda.Doblers, origen, b.DoblersDeTemps(efecte.quantitat * 60));
            AvisBreu.Mostrar(TextosDeBotiga.Descripcio(efecte));
            Refrescar();
        }

        private static Element Objecte(Color color, string cantonada, string titol) =>
            new Element { color = color, text = cantonada, titol = titol };
    }
}
