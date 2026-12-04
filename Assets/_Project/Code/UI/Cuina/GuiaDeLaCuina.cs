using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La guia de la cuina: surt quan es desbloqueja (al primer territori, en
    // comprar el segon pantà) i un cop acabada la guia inicial. Ensenya el
    // panell del pantà (tocar l'aigua, el control, les mosques, tancar) i el
    // primer client (tocar-lo i arrossegar-li el que demana). Es fa una sola
    // vegada (GameManager.GuiaDeLaCuinaFeta).
    //
    // Com la guia inicial, cada pas mira l'estat del joc: si tanques el panell
    // a mitges, torna a assenyalar el pantà. Va en un canvas per sobre dels
    // panells de la cuina.
    public class GuiaDeLaCuina : MonoBehaviour
    {
        [Header("Bombolla")]
        [SerializeField] private GameObject arrel;
        [SerializeField] private TMP_Text text;
        [Tooltip("Per als passos que només expliquen: continuar")]
        [SerializeField] private Button botoSeguent;

        [Header("Fletxa")]
        [Tooltip("Una fletxa que apunta avall; es posa damunt del que s'ha de tocar")]
        [SerializeField] private RectTransform fletxa;
        [SerializeField] private float separacio = 40f;
        [SerializeField] private float balanceig = 14f;

        [Header("Final")]
        [SerializeField] private float segonsDelMissatgeFinal = 4f;

        private enum Pas { Panta, Control, Mosques, Tancar, Client, Final }

        private Pas _pas = Pas.Panta;
        private bool _mogut, _servida;
        private float _finalFins = -1f;
        private LlistaDePantans _llista;
        private Canvas _canvas;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            if (arrel != null)
            {
                // Només informa: que no tapi tocs, menys el botó.
                foreach (Graphic g in arrel.GetComponentsInChildren<Graphic>(true))
                    if (botoSeguent == null || !g.transform.IsChildOf(botoSeguent.transform)) g.raycastTarget = false;
                arrel.SetActive(false);
            }
            if (fletxa != null)
            {
                foreach (Graphic g in fletxa.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
                fletxa.gameObject.SetActive(false);
            }
            if (botoSeguent != null) botoSeguent.onClick.AddListener(() =>
            {
                GestorDAudio.Sonar(So.Toc);
                if (_pas == Pas.Mosques) _pas = Pas.Tancar;
            });
            PanellDelPanta.EnMoureElControl += Mogut;
        }

        private void Start()
        {
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnComandaServida += Servida;
        }

        private void OnDestroy()
        {
            PanellDelPanta.EnMoureElControl -= Mogut;
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnComandaServida -= Servida;
        }

        private void Mogut() => _mogut = true;
        private void Servida(double diners, ComandaGuardada c) => _servida = true;

        private PanellDelPanta Panell => PanellDelPanta.Instancia;
        private bool PanellObert => Panell != null && Panell.EstaObert;
        private bool VentallObert => VentallDeComanda.Instancia != null && VentallDeComanda.Instancia.EstaObert;

        // El pantà que s'ensenya: el primer que pot caçar ingredients.
        private Transform AiguaDelPanta()
        {
            if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
            if (_llista == null) return null;
            for (int i = 0; i < _llista.Quantitat; i++)
            {
                Panta p = _llista.Obtenir(i);
                if (p == null || !p.EstaComprat || !p.PotCacarIngredients) continue;
                TocDelPanta t = p.GetComponentInChildren<TocDelPanta>(true);
                return t != null ? t.transform : p.transform;
            }
            return null;
        }

        private void Update()
        {
            GameManager gm = GameManager.Instancia;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;

            if (_finalFins > 0f)
            {
                if (Time.unscaledTime >= _finalFins) { _finalFins = -1f; Amagar(); }
                return;
            }
            // Primer la guia inicial; i només una vegada.
            if (gm == null || g == null || !gm.PartidaCarregada || gm.GuiaDeLaCuinaFeta || !gm.GuiaAcabada || !g.Desbloquejada)
            {
                Amagar();
                return;
            }

            Avancar();
            if (_pas == Pas.Final)
            {
                gm.GuiaDeLaCuinaFeta = true;
                gm.SaveGameData();
                Ensenyar(Textos.T("guia.cuina.final"), false);
                SenseFletxa();
                _finalFins = Time.unscaledTime + segonsDelMissatgeFinal;
                return;
            }

            switch (_pas)
            {
                case Pas.Panta:
                    Ensenyar(Textos.T("guia.cuina.panta"), false);
                    AlMon(AiguaDelPanta());
                    break;
                case Pas.Control:
                    Ensenyar(Textos.T("guia.cuina.control"), false);
                    AlPanell(Panell.Control);
                    break;
                case Pas.Mosques:
                    Ensenyar(Textos.T("guia.cuina.mosques"), true);
                    AlPanell(Panell.Mosques);
                    break;
                case Pas.Tancar:
                    Ensenyar(Textos.T("guia.cuina.tancar"), false);
                    AlPanell(Panell.Tancament);
                    break;
                case Pas.Client:
                    ClientDeComanda client = TaulellDeComandes.Instancia != null ? TaulellDeComandes.Instancia.PrimerQueEspera : null;
                    if (VentallObert)
                    {
                        Ensenyar(Textos.T("guia.cuina.ventall"), false);
                        SenseFletxa();
                    }
                    else if (client != null)
                    {
                        Ensenyar(Textos.T("guia.cuina.client"), false);
                        AlMon(client.transform, client.Cap - client.transform.position);
                    }
                    else
                    {
                        Ensenyar(Textos.T("guia.cuina.espera"), false);
                        SenseFletxa();
                    }
                    break;
            }
        }

        // Els passos del panell només valen amb el panell obert: tancat a
        // mitges, torna a "toca l'aigua" (o, si ja l'has fet servir, al client).
        private void Avancar()
        {
            if (_servida) { _pas = Pas.Final; return; }
            switch (_pas)
            {
                case Pas.Panta:
                    if (PanellObert) _pas = Pas.Control;
                    break;
                case Pas.Control:
                    if (!PanellObert) _pas = Pas.Panta;
                    else if (_mogut) _pas = Pas.Mosques;
                    break;
                case Pas.Mosques:
                    if (!PanellObert) _pas = Pas.Client;
                    break;
                case Pas.Tancar:
                    if (!PanellObert) _pas = Pas.Client;
                    break;
            }
        }

        // ---------------------------------------------------------------
        // Bombolla i fletxa
        // ---------------------------------------------------------------

        private void Ensenyar(string missatge, bool ambBoto)
        {
            if (arrel != null && !arrel.activeSelf) arrel.SetActive(true);
            if (text != null) text.text = missatge;
            if (botoSeguent != null && botoSeguent.gameObject.activeSelf != ambBoto) botoSeguent.gameObject.SetActive(ambBoto);
        }

        private void Amagar()
        {
            if (arrel != null && arrel.activeSelf) arrel.SetActive(false);
            SenseFletxa();
        }

        private void SenseFletxa()
        {
            if (fletxa != null && fletxa.gameObject.activeSelf) fletxa.gameObject.SetActive(false);
        }

        // Damunt d'una peça d'un panell (el mig de la vora de dalt).
        private void AlPanell(RectTransform objectiu)
        {
            if (objectiu == null || fletxa == null) { SenseFletxa(); return; }
            var cantonades = new Vector3[4];
            objectiu.GetWorldCorners(cantonades);
            Canvas c = objectiu.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
            Vector2 dalt = RectTransformUtility.WorldToScreenPoint(cam, (cantonades[1] + cantonades[2]) / 2f);
            Posar(dalt);
        }

        // Damunt d'una cosa del món ('amunt': on és la part de dalt respecte al pivot).
        private void AlMon(Transform objectiu, Vector3 amunt = default)
        {
            Camera cam = Camera.main;
            if (objectiu == null || fletxa == null || cam == null) { SenseFletxa(); return; }
            Posar(cam.WorldToScreenPoint(objectiu.position + amunt));
        }

        private void Posar(Vector2 pantalla)
        {
            if (!fletxa.gameObject.activeSelf) fletxa.gameObject.SetActive(true);
            var pare = (RectTransform)fletxa.parent;
            Camera ui = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pare, pantalla, ui, out Vector2 local)) return;
            float bot = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * balanceig;
            fletxa.anchoredPosition = local + Vector2.up * (separacio + fletxa.rect.height / 2f + bot);
        }
    }
}
