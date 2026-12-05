using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La guia de la cuina: surt un cop acabada la guia inicial. Primer, compra
    // un pantà nou (al primer territori la cuina s'obre amb el segon); després
    // ensenya el panell del pantà (tocar l'aigua, el control, les mosques,
    // tancar) i el primer client (tocar-lo i arrossegar-li el que demana). Es
    // fa una sola vegada (GameManager.GuiaDeLaCuinaFeta).
    //
    // Com la guia inicial, cada pas mira l'estat del joc: si tanques el panell
    // a mitges, torna a assenyalar el pantà. Al món fa servir la fletxa de la
    // guia inicial i hi porta la càmera; dins dels panells, una fletxa de UI
    // amb el mateix dibuix. Va en un canvas per sobre dels panells de la cuina.
    public class GuiaDeLaCuina : MonoBehaviour
    {
        [Header("Bombolla")]
        [SerializeField] private GameObject arrel;
        [SerializeField] private TMP_Text text;
        [Tooltip("Per als passos que només expliquen: continuar")]
        [SerializeField] private Button botoSeguent;

        [Header("Fletxa al món (la de la guia inicial)")]
        [SerializeField] private Transform fletxaDelMon;
        [SerializeField] private Vector3 desplacamentAlMon = new Vector3(0f, 1.1f, 0f);
        [SerializeField] private float balanceigAlMon = 0.15f;

        [Header("Fletxa als panells")]
        [Tooltip("Apunta avall; es posa damunt de la peça del panell. Agafa el dibuix de la del món")]
        [SerializeField] private RectTransform fletxa;
        [SerializeField] private float separacio = 40f;
        [SerializeField] private float balanceig = 14f;

        [Header("Final")]
        [SerializeField] private float segonsDelMissatgeFinal = 4f;

        private enum Pas { Comprar, Panta, Control, Mosques, Tancar, Client, Final }

        private Pas _pas = Pas.Comprar;
        private Transform _onHaAnatLaCamera;
        private bool _fletxaDelMonMeva;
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
                // El mateix dibuix que la del món.
                SpriteRenderer delMon = fletxaDelMon != null ? fletxaDelMon.GetComponentInChildren<SpriteRenderer>(true) : null;
                Image img = fletxa.GetComponent<Image>();
                if (delMon != null && delMon.sprite != null && img != null)
                {
                    img.sprite = delMon.sprite;
                    img.color = delMon.color;
                    img.preserveAspect = true;
                    if (delMon.flipY) fletxa.localScale = new Vector3(1f, -1f, 1f);
                }
                fletxa.gameObject.SetActive(false);
            }
            if (botoSeguent != null) botoSeguent.onClick.AddListener(() =>
            {
                GestorDAudio.Sonar(So.Toc);
                if (_pas == Pas.Mosques) _pas = Pas.Tancar;
            });

        }

        private void Start()
        {
            if (GestorDeLaCuina.Instancia != null)
            {
                GestorDeLaCuina.Instancia.EnComandaServida += Servida;
                GestorDeLaCuina.Instancia.EnAssignar += Assignada;
            }
        }

        private void OnDestroy()
        {

            if (GestorDeLaCuina.Instancia != null)
            {
                GestorDeLaCuina.Instancia.EnComandaServida -= Servida;
                GestorDeLaCuina.Instancia.EnAssignar -= Assignada;
            }
        }

        // Una granota posada a caçar una mosca (no a diners).
        private void Assignada(int panta, int k)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g != null && !string.IsNullOrEmpty(ModelDeCuina.Assignacio(g.Control(panta), k))) _mogut = true;
        }
        private void Servida(double diners, ComandaGuardada c) => _servida = true;

        private PanellDelPanta Panell => PanellDelPanta.Instancia;
        private bool PanellObert => Panell != null && Panell.EstaObert;
        private bool VentallObert => VentallDeComanda.Instancia != null && VentallDeComanda.Instancia.EstaObert;

        // El primer pantà a la venda (el següent que es pot comprar).
        private Panta PantaEnVenda()
        {
            if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
            if (_llista == null) return null;
            for (int i = 0; i < _llista.Quantitat; i++)
            {
                Panta p = _llista.Obtenir(i);
                if (p != null && p.Estat == EstatDePanta.EnVenda) return p;
            }
            return null;
        }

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

        private void LateUpdate()
        {
            GameManager gm = GameManager.Instancia;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;

            if (_finalFins > 0f)
            {
                if (Time.unscaledTime >= _finalFins) { _finalFins = -1f; Amagar(); }
                return;
            }
            // Primer la guia inicial; i només una vegada.
            if (gm == null || g == null || !gm.PartidaCarregada || gm.GuiaDeLaCuinaFeta || !gm.GuiaAcabada || !g.Activa)
            {
                Amagar();
                return;
            }

            Avancar();
            if (_pas != Pas.Comprar && !g.Desbloquejada) _pas = Pas.Comprar;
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
                case Pas.Comprar:
                    Panta nou = PantaEnVenda();
                    double preu = nou != null ? nou.PreuDeCompra : 0;
                    double tinc = CurrencyManager.Instancia != null ? CurrencyManager.Instancia.doblersActuals : 0;
                    Ensenyar(nou != null && tinc < preu
                        ? Textos.F("guia.estalvia", FormatadorDeNombres.Doblers(preu) + Icones.Moneda, Textos.T("guia.cuina.per_comprar"))
                        : Textos.T("guia.cuina.comprar"), false);
                    BotoDeCompra cartell = nou != null ? nou.GetComponentInChildren<BotoDeCompra>() : null;
                    AlMon(cartell != null ? cartell.transform : null);
                    break;
                case Pas.Panta:
                    Ensenyar(Textos.T("guia.cuina.panta"), false);
                    AlMon(AiguaDelPanta());
                    break;
                case Pas.Control:
                    Ensenyar(Textos.T("guia.cuina.control"), false);
                    AlPanell(Panell.PrimeraGranota);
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
                case Pas.Comprar:
                    if (GestorDeLaCuina.Instancia != null && GestorDeLaCuina.Instancia.Desbloquejada) _pas = Pas.Panta;
                    break;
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
            SenseFletxaAlMon();
        }

        // La del món és de la guia inicial: només s'amaga si la teníem nosaltres.
        private void SenseFletxaAlMon()
        {
            if (!_fletxaDelMonMeva) return;
            _fletxaDelMonMeva = false;
            if (fletxaDelMon != null && fletxaDelMon.gameObject.activeSelf) fletxaDelMon.gameObject.SetActive(false);
        }

        // Damunt d'una peça d'un panell (el mig de la vora de dalt).
        private void AlPanell(RectTransform objectiu)
        {
            SenseFletxaAlMon();
            _onHaAnatLaCamera = null;
            if (objectiu == null || fletxa == null) { SenseFletxa(); return; }
            var cantonades = new Vector3[4];
            objectiu.GetWorldCorners(cantonades);
            Canvas c = objectiu.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
            Vector2 dalt = RectTransformUtility.WorldToScreenPoint(cam, (cantonades[1] + cantonades[2]) / 2f);
            Posar(dalt);
        }

        // Damunt d'una cosa del món, amb la fletxa de la guia inicial ('amunt':
        // on és la part de dalt respecte al pivot). La primera vegada que
        // s'assenyala una cosa, la càmera hi va.
        private void AlMon(Transform objectiu, Vector3 amunt = default)
        {
            if (fletxa != null && fletxa.gameObject.activeSelf) fletxa.gameObject.SetActive(false);
            if (objectiu == null) { SenseFletxaAlMon(); return; }

            if (objectiu != _onHaAnatLaCamera)
            {
                _onHaAnatLaCamera = objectiu;
                // Primer, fora els panells que tapen el món (en acabar la guia
                // inicial, el dels encarregats encara és obert).
                TancarElsPanells();
                ControladorDeCamera cam = Camera.main != null ? Camera.main.GetComponent<ControladorDeCamera>() : null;
                if (cam != null) cam.CentrarEn(objectiu.position);
            }

            if (fletxaDelMon == null) { PosarFletxaDeUI(objectiu.position + amunt); return; }
            if (!fletxaDelMon.gameObject.activeSelf) fletxaDelMon.gameObject.SetActive(true);
            _fletxaDelMonMeva = true;
            float bot = Mathf.Sin(Time.unscaledTime * 4f) * balanceigAlMon;
            fletxaDelMon.position = objectiu.position + amunt + desplacamentAlMon + new Vector3(0f, bot, 0f);
        }

        private static void TancarElsPanells()
        {
            if (PanellDEncarregats.Instancia != null && PanellDEncarregats.Instancia.EstaObert) PanellDEncarregats.Instancia.Tancar();
            if (PanellDeMillora.Instancia != null && PanellDeMillora.Instancia.EstaObert) PanellDeMillora.Instancia.Tancar();
            if (PanellDeComandes.Instancia != null && PanellDeComandes.Instancia.EstaObert) PanellDeComandes.Instancia.Tancar();
            if (PanellDeCuina.Instancia != null && PanellDeCuina.Instancia.EstaObert) PanellDeCuina.Instancia.Tancar();
            if (PanellDInventari.Instancia != null && PanellDInventari.Instancia.EstaObert) PanellDInventari.Instancia.Tancar();
        }

        // Sense la fletxa del món (no n'hi ha a l'escena): la de UI, damunt del punt.
        private void PosarFletxaDeUI(Vector3 mon)
        {
            Camera cam = Camera.main;
            if (cam == null || fletxa == null) return;
            Posar(cam.WorldToScreenPoint(mon));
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
