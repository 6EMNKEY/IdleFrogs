using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La guia de la cuina: surt quan la cuina s'obre (un pantà amb una granota
    // lliure per caçar; al primer territori, la segona granota del segon pantà)
    // i un cop acabada la guia inicial. Ensenya el panell del pantà (tocar l'aigua, el control, les mosques,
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

        [Header("Bombolla als passos del pantà")]
        [Tooltip("Quant s'aparta la bombolla de dalt quan s'ensenya el pantà (obrir-lo, la granota), " +
                 "perquè es vegi bé. En píxels del canvas")]
        [SerializeField] private Vector2 desplacamentAlPanta = new Vector2(-320f, 0f);

        [Header("Final")]
        [SerializeField] private float segonsDelMissatgeFinal = 4f;

        // Després de mirar el primer client: caçar-ne una de blat (obrir el pantà,
        // arrossegar-hi una granota, tancar, tocar la granota i acabar-la, gratis),
        // recollir-la i servir-la.
        // Servit el client, la granota torna a l'or (sense granotes, el pantà no en fa).
        private enum Pas { PrimerClient, Ocupades, Panta, Control, Tancar, Granota, Acabar, Portant, Bombolla, Client, Or, OrControl, Final }

        // La caça que la guia fa acabar: aquesta no costa gemes (OfertaDeCaca).
        public static bool PrimeraCacaGratis { get; private set; }
        // La del pa: el client que en demana, reparar el restaurant i cuinar-lo.
        private enum PasDelPa { Client, Restaurant, Cuinar, Final }

        private Pas _pas = Pas.PrimerClient;
        private PasDelPa _pasDelPa = PasDelPa.Client;
        private bool _paServit;
        private Transform _onHaAnatLaCamera;
        private bool _fletxaDelMonMeva;
        private bool _mogut, _servida, _alOr;
        private float _finalFins = -1f;
        private LlistaDePantans _llista;
        private Canvas _canvas;
        private float _angleAvall;
        private Vector3 _escalaDeLaFletxa = Vector3.one;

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
                    // Girada com la del món (que apunta avall); els miralls, igual.
                    _angleAvall = delMon.transform.eulerAngles.z;
                    _escalaDeLaFletxa = new Vector3(delMon.flipX ? -1f : 1f, delMon.flipY ? -1f : 1f, 1f);
                }
                fletxa.gameObject.SetActive(false);
            }
            if (botoSeguent != null) botoSeguent.onClick.AddListener(Saltar);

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

        // El botó de millora del segon pantà (per arribar al nivell 10).
        private Panta SegonPanta
        {
            get
            {
                if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
                return _llista != null && _llista.Quantitat > 1 ? _llista.Obtenir(1) : null;
            }
        }

        // Sense comprar, el botó de comprar-lo; comprat, el de millorar-lo.
        private Transform MilloraDelSegon()
        {
            Panta p = SegonPanta;
            if (p == null) return null;
            Component b = p.EstaComprat ? p.GetComponentInChildren<BotoDeMillora>() : (Component)p.GetComponentInChildren<BotoDeCompra>(true);
            return b != null ? b.transform : p.transform;
        }

        // ---------------------------------------------------------------
        // La guia del pa: a prop dels 80M un client demana pa; el restaurant
        // és espatllat i s'ha de reparar per cuinar-lo.
        // ---------------------------------------------------------------

        private const string PaDeLaGuia = "plat_pa";

        private void GuiaDelPa(GameManager gm, GestorDeLaCuina g)
        {
            ClientDeComanda client = ClientDelPa(g);
            if (_paServit) _pasDelPa = PasDelPa.Final;
            else if (_pasDelPa == PasDelPa.Client && client == null) { Amagar(); return; }   // encara no ha arribat
            else if (_pasDelPa == PasDelPa.Restaurant && g.RestaurantReparat) _pasDelPa = PasDelPa.Cuinar;

            Tenda tenda = FindFirstObjectByType<Tenda>();
            switch (_pasDelPa)
            {
                case PasDelPa.Client:
                    Ensenyar(Textos.T("guia.pa.client"), true);
                    AlMon(client.transform, client.Cap - client.transform.position);
                    break;
                case PasDelPa.Restaurant:
                    Ensenyar(Textos.F("guia.pa.reparar", FormatadorDeNombres.Doblers(g.PreuDelRestaurant) + Icones.Moneda), false);
                    AlMon(tenda != null ? tenda.transform : null, Vector3.up * 2.5f);
                    break;
                case PasDelPa.Cuinar:
                {
                    PanellDeCuina cuina = PanellDeCuina.Instancia;
                    bool cuinaOberta = cuina != null && cuina.EstaObert;
                    bool alForn = false;
                    foreach (string id in g.Cua) if (id == PaDeLaGuia) alForn = true;
                    bool fet = g.Quantitat(PaDeLaGuia) > 0;
                    if (fet && client != null && !cuinaOberta)
                    {
                        // Ja és fet: al client.
                        Ensenyar(Textos.T("guia.pa.servir"), false);
                        AlMon(client.transform, client.Cap - client.transform.position);
                    }
                    else if (cuinaOberta)
                    {
                        Ensenyar(Textos.T(alForn || fet ? "guia.pa.cuinant" : "guia.pa.receptes"), false);
                        // El gest: de la recepta del pa a la cua.
                        if (alForn || fet) SenseFletxa();
                        else Arrossegant(cuina.TargetaDe(PaDeLaGuia), cuina.ZonaDeLaCua);
                    }
                    else
                    {
                        Ensenyar(Textos.T("guia.pa.cuinar"), false);
                        AlMon(tenda != null ? tenda.transform : null, Vector3.up * 2.5f);
                    }
                    break;
                }
                case PasDelPa.Final:
                    gm.GuiaDelPaFeta = true;
                    gm.SaveGameData();
                    Ensenyar(Textos.T("guia.pa.final"), false);
                    SenseFletxa();
                    _finalFins = Time.unscaledTime + segonsDelMissatgeFinal;
                    break;
            }
        }

        // El client que porta la comanda fixa del pa (o null si encara no hi és).
        private static ClientDeComanda ClientDelPa(GestorDeLaCuina g)
        {
            if (TaulellDeComandes.Instancia == null) return null;
            foreach (ComandaGuardada c in g.Comandes)
            {
                if (c == null || !c.activa || c.guiada == 0) continue;
                foreach (LiniaDeComanda l in c.linies)
                    if (l != null && g.Receptari != null && g.Receptari.Plat(l.id) != null)
                        return TaulellDeComandes.Instancia.ClientDe(c.numero);
            }
            return null;
        }

        // Una granota posada a caçar una mosca (no a diners).
        private void Assignada(int panta, int k)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null) return;
            if (!string.IsNullOrEmpty(ModelDeCuina.Assignacio(g.Control(panta), k))) _mogut = true;
            else _alOr = true;
        }
        private void Servida(double diners, ComandaGuardada c)
        {
            _servida = true;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (c != null && c.guiada > 0 && g?.Receptari != null)
                foreach (LiniaDeComanda l in c.linies)
                    if (l != null && g.Receptari.Plat(l.id) != null) _paServit = true;
        }

        private PanellDelPanta Panell => PanellDelPanta.Instancia;
        // Alguna granota d'un pantà comprat està posada a caçar (no fa or).
        private bool GranotaQueNoFaOr()
        {
            if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
            if (_llista == null) return false;
            for (int i = 0; i < _llista.Quantitat; i++)
            {
                Panta p = _llista.Obtenir(i);
                if (p == null || !p.EstaComprat) continue;
                for (int k = 0; k < p.GranotesActives; k++)
                    if (!string.IsNullOrEmpty(p.Assignacio(k))) return true;
            }
            return false;
        }

        private static bool ConfirmacioOberta => FinestraDeConfirmacio.Instancia != null && FinestraDeConfirmacio.Instancia.EstaOberta;

        // Una granota que caça una mosca i encara li falta: la que s'ha de tocar.
        private Transform GranotaQueCaca()
        {
            if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
            if (_llista == null) return null;
            for (int i = 0; i < _llista.Quantitat; i++)
            {
                Panta p = _llista.Obtenir(i);
                if (p == null || !p.EstaComprat) continue;
                for (int k = 0; k < p.GranotesActives; k++)
                    if (p.MoscaDeLaGranota(k) != null && !p.TeBombolla(k) && p.SegonsQueFalten(k) > 0)
                    {
                        ControladorGranota gr = p.Granota(k);
                        if (gr != null) return gr.transform;
                    }
            }
            return null;
        }

        // Una granota que ja l'ha caçada i la porta a la cistella (encara sense bombolla).
        private Transform GranotaQuePorta()
        {
            if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
            if (_llista == null) return null;
            for (int i = 0; i < _llista.Quantitat; i++)
            {
                Panta p = _llista.Obtenir(i);
                if (p == null || !p.EstaComprat) continue;
                for (int k = 0; k < p.GranotesActives; k++)
                    if (p.MoscaDeLaGranota(k) != null && !p.TeBombolla(k) && p.SegonsQueFalten(k) <= 0)
                    {
                        ControladorGranota gr = p.Granota(k);
                        if (gr != null) return gr.transform;
                    }
            }
            return null;
        }

        // Alguna mosca caçada espera a la cistella (en una bombolla).
        private bool HiHaBombolla()
        {
            if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
            if (_llista == null) return false;
            for (int i = 0; i < _llista.Quantitat; i++)
            {
                Panta p = _llista.Obtenir(i);
                if (p == null || !p.EstaComprat) continue;
                for (int k = 0; k < p.GranotesActives; k++) if (p.TeBombolla(k)) return true;
            }
            return false;
        }

        // La bombolla d'una mosca caçada que espera a la cistella (la del prefab), si se'n veu una.
        private Transform BombollaQueEspera()
        {
            if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
            if (_llista == null) return null;
            for (int i = 0; i < _llista.Quantitat; i++)
            {
                Panta p = _llista.Obtenir(i);
                if (p == null || !p.EstaComprat || p.BombollaDeCaca == null || !p.BombollaDeCaca.activeInHierarchy) continue;
                return p.BombollaDeCaca.transform;
            }
            return null;
        }
        private bool PanellObert => Panell != null && Panell.EstaObert;
        private bool VentallObert => VentallDeComanda.Instancia != null && VentallDeComanda.Instancia.EstaObert;

        // El pantà que s'ensenya: el primer que té una granota lliure per caçar.
        private Transform AiguaDelPanta()
        {
            if (_llista == null) _llista = FindFirstObjectByType<LlistaDePantans>();
            if (_llista == null) return null;
            for (int i = 0; i < _llista.Quantitat; i++)
            {
                Panta p = _llista.Obtenir(i);
                if (p == null || !p.TeGranotaPerCacar) continue;
                TocDelPanta t = p.GetComponentInChildren<TocDelPanta>(true);
                return t != null ? t.transform : p.transform;
            }
            return null;
        }

        private void LateUpdate()
        {
            GameManager gm = GameManager.Instancia;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            PrimeraCacaGratis = false;
            bool aturar = false;
            try { aturar = LateUpdateDeLaGuia(); }
            finally { if (g != null) g.CacesAturades = aturar; }
            // A l'analítica, el pas que ensenya (o cap, si està amagada).
            bool visible = GuiaInicial.Instancia != null ? GuiaInicial.Instancia.EnsenyaDeFora : arrel != null && arrel.activeSelf;
            bool delPa = gm != null && gm.GuiaDeLaCuinaFeta;
            Analitica.Guia("cuina", visible && !delPa ? (int)_pas : -1);
            Analitica.Guia("pa", visible && delPa ? (int)_pasDelPa : -1);
        }

        // Torna si les caces han d'estar aturades (mentre s'ensenya a caçar-ne una).
        private bool LateUpdateDeLaGuia()
        {
            GameManager gm = GameManager.Instancia;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;

            if (_finalFins > 0f)
            {
                if (Time.unscaledTime >= _finalFins) { _finalFins = -1f; Amagar(); }
                return false;
            }
            // Primer la guia inicial; i només una vegada. Surt quan arriben els
            // clients (a les 900 monedes); després, la del pa.
            if (gm == null || g == null || !gm.PartidaCarregada || !gm.GuiaAcabada || !g.ComandesObertes)
            {
                Amagar();
                return false;
            }
            if (gm.GuiaDeLaCuinaFeta)
            {
                if (gm.GuiaDelPaFeta) { Amagar(); return false; }
                GuiaDelPa(gm, g);
                return false;
            }

            Avancar();
            if (_pas == Pas.Final)
            {
                gm.GuiaDeLaCuinaFeta = true;
                gm.SaveGameData();
                Ensenyar(Textos.T("guia.cuina.final"), false);
                SenseFletxa();
                _finalFins = Time.unscaledTime + segonsDelMissatgeFinal;
                return false;
            }

            switch (_pas)
            {
                case Pas.PrimerClient:
                {
                    ClientDeComanda c = TaulellDeComandes.Instancia != null ? TaulellDeComandes.Instancia.PrimerQueEspera : null;
                    if (c == null) { Ensenyar(Textos.T("guia.cuina.espera"), false); SenseFletxa(); break; }
                    Ensenyar(Textos.T("guia.cuina.primer_client"), false);
                    AlMon(c.transform, c.Cap - c.transform.position);
                    break;
                }
                case Pas.Ocupades:
                    Ensenyar(Textos.T(SegonPanta != null && !SegonPanta.EstaComprat ? "guia.segon" : "guia.cuina.ocupades"), false);
                    AlMon(MilloraDelSegon());
                    break;
                case Pas.Panta:
                    Ensenyar(Textos.T("guia.cuina.panta"), false, desplacamentAlPanta);
                    AlMon(AiguaDelPanta());
                    break;
                case Pas.Control:
                    Ensenyar(Textos.T("guia.cuina.control"), false);
                    Arrossegant(Panell.PrimeraGranota, Panell.FilaDeLaPrimeraMosca);
                    break;
                case Pas.Tancar:
                    Ensenyar(Textos.T("guia.cuina.tancar"), false);
                    AlCostat(Panell.Tancament);
                    break;
                case Pas.Granota:
                    PrimeraCacaGratis = true;
                    Ensenyar(Textos.T("guia.cuina.granota"), false, desplacamentAlPanta);
                    AlMon(GranotaQueCaca());
                    break;
                case Pas.Portant:
                    // Acabada: la granota la porta a la cistella; s'espera aquí, no al client.
                    Ensenyar(Textos.T("guia.cuina.portant"), false, desplacamentAlPanta);
                    AlMon(GranotaQuePorta());
                    break;
                case Pas.Bombolla:
                    Ensenyar(Textos.T("guia.cuina.bombolla"), false, desplacamentAlPanta);
                    AlMon(BombollaQueEspera());
                    break;
                case Pas.Acabar:
                    PrimeraCacaGratis = true;
                    Ensenyar(Textos.T("guia.cuina.acabar"), false);
                    SenseFletxa();
                    break;
                case Pas.Or:
                    Ensenyar(Textos.T("guia.cuina.or"), false, desplacamentAlPanta);
                    AlMon(AiguaDelPanta());
                    break;
                case Pas.OrControl:
                    Ensenyar(Textos.T("guia.cuina.or_control"), false);
                    Arrossegant(Panell.PrimeraGranota, Panell.FilaDeDiners);
                    break;
                case Pas.Client:
                    ClientDeComanda client = TaulellDeComandes.Instancia != null ? TaulellDeComandes.Instancia.PrimerQueEspera : null;
                    Transform bombolla = BombollaQueEspera();
                    if (!VentallObert && bombolla != null)
                    {
                        // La mosca caçada espera a la bombolla: primer, al rebost.
                        Ensenyar(Textos.T("guia.cuina.bombolla"), false);
                        AlMon(bombolla);
                    }
                    else if (VentallObert)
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

            // Mentre s'ensenya a caçar-ne una, la caça no s'acaba sola: s'acaba des de la granota.
            // (Si el jugador salta el pas, no: que no quedi aturada per sempre.)
            return !Saltat && (_pas == Pas.Panta || _pas == Pas.Control || _pas == Pas.Tancar || _pas == Pas.Granota || _pas == Pas.Acabar);
        }

        // Els passos del panell només valen amb el panell obert: tancat a
        // mitges, torna a "toca l'aigua" (o, si ja l'has fet servir, al client).
        private void Avancar()
        {
            // Servit el client: si alguna granota encara caça, que torni a l'or.
            if (_servida && _pas >= Pas.Panta && _pas < Pas.Or)
            {
                _alOr = false;
                _pas = GranotaQueNoFaOr() ? Pas.Or : Pas.Final;
                return;
            }
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool lliure = g != null && g.Desbloquejada;
            switch (_pas)
            {
                case Pas.PrimerClient:
                    // Ha vist què vol (ara, o ja amb la guia inicial): si no té cap
                    // granota lliure, ho ha de saber.
                    if (VentallObert || (GameManager.Instancia != null && GameManager.Instancia.PrimerClientVist))
                        _pas = lliure ? Pas.Panta : Pas.Ocupades;
                    else if (lliure && _servida) _pas = Pas.Panta;
                    break;
                case Pas.Ocupades:
                    if (lliure) _pas = Pas.Panta;
                    break;
                case Pas.Panta:
                    if (PanellObert) _pas = Pas.Control;
                    break;
                case Pas.Control:
                    if (!PanellObert) _pas = Pas.Panta;
                    else if (_mogut) _pas = Pas.Tancar;
                    break;
                case Pas.Tancar:
                    if (!PanellObert) _pas = GranotaQueCaca() != null ? Pas.Granota : Pas.Portant;
                    break;
                case Pas.Portant:
                    if (HiHaBombolla()) _pas = Pas.Bombolla;
                    else if (GranotaQuePorta() == null) _pas = Pas.Client;   // recollida sola (al rebost)
                    break;
                case Pas.Bombolla:
                    if (!HiHaBombolla()) _pas = Pas.Client;
                    break;
                case Pas.Or:
                    if (_alOr || !GranotaQueNoFaOr()) _pas = Pas.Final;
                    else if (PanellObert) _pas = Pas.OrControl;
                    break;
                case Pas.OrControl:
                    if (_alOr || !GranotaQueNoFaOr()) _pas = Pas.Final;
                    else if (!PanellObert) _pas = Pas.Or;
                    break;
                case Pas.Granota:
                    if (ConfirmacioOberta) _pas = Pas.Acabar;
                    else if (GranotaQueCaca() == null) _pas = Pas.Portant;
                    break;
                case Pas.Acabar:
                    if (!ConfirmacioOberta) _pas = GranotaQueCaca() != null ? Pas.Granota : Pas.Portant;
                    break;
            }
        }

        // ---------------------------------------------------------------
        // Bombolla i fletxa
        // ---------------------------------------------------------------

        // El botó de saltar (el de la bombolla de dalt): els passos que només
        // expliquen passen al següent; els altres s'amaguen fins que el joc
        // arribi al pas següent. El missatge final, fora.
        private void Saltar()
        {
            GestorDAudio.Sonar(So.Toc);
            if (_finalFins > 0f) { _finalFins = -1f; Amagar(); return; }
            GameManager gm = GameManager.Instancia;
            bool delPa = gm != null && gm.GuiaDeLaCuinaFeta;
            Analitica.GuiaSaltada(delPa ? "pa" : "cuina", delPa ? (int)_pasDelPa : (int)_pas);
            if (delPa && _pasDelPa == PasDelPa.Client) { _pasDelPa = PasDelPa.Restaurant; return; }
            // El de tornar a l'or és un recordatori: saltar-lo acaba la guia (si no, s'hi quedaria).
            if (!delPa && (_pas == Pas.Or || _pas == Pas.OrControl)) { _pas = Pas.Final; return; }
            _saltat = Clau;
            Amagar();
        }

        private int _saltat = -1;
        private int Clau
        {
            get
            {
                GameManager gm = GameManager.Instancia;
                return gm != null && gm.GuiaDeLaCuinaFeta ? 100 + (int)_pasDelPa : (int)_pas;
            }
        }
        private bool Saltat => _saltat >= 0 && _saltat == Clau && _finalFins <= 0f;

        // A la bombolla de dalt (la de la guia inicial), si n'hi ha; si no, a la pròpia.
        private void Ensenyar(string missatge, bool ambBoto, Vector2 desplacament = default)
        {
            if (Saltat) { Amagar(); return; }
            GuiaInicial dalt = GuiaInicial.Instancia;
            if (dalt != null)
            {
                if (arrel != null && arrel.activeSelf) arrel.SetActive(false);
                dalt.EnsenyarDeFora(missatge, Saltar, desplacament);
                return;
            }
            if (arrel != null && !arrel.activeSelf) arrel.SetActive(true);
            if (text != null) text.text = missatge;
            if (botoSeguent != null && botoSeguent.gameObject.activeSelf != ambBoto) botoSeguent.gameObject.SetActive(ambBoto);
        }

        private void Amagar()
        {
            if (GuiaInicial.Instancia != null) GuiaInicial.Instancia.AmagarDeFora();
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
            if (Saltat) { SenseFletxa(); return; }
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
            if (Saltat) { SenseFletxa(); return; }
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

        // Damunt del punt, apuntant avall.
        private void Posar(Vector2 pantalla)
        {
            if (!ALaFletxa(pantalla, out Vector2 local)) return;
            fletxa.localEulerAngles = new Vector3(0f, 0f, _angleAvall);
            float bot = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * balanceig;
            fletxa.anchoredPosition = local + Vector2.up * (separacio + fletxa.rect.height / 2f + bot);
        }

        private bool ALaFletxa(Vector2 pantalla, out Vector2 local)
        {
            local = Vector2.zero;
            if (fletxa == null) return false;
            if (!fletxa.gameObject.activeSelf) fletxa.gameObject.SetActive(true);
            fletxa.localScale = _escalaDeLaFletxa;
            var pare = (RectTransform)fletxa.parent;
            Camera ui = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(pare, pantalla, ui, out local);
        }

        // El mig d'una peça d'un panell, en píxels de pantalla.
        private static Vector2 Mig(RectTransform r, int a, int b)
        {
            var cantonades = new Vector3[4];
            r.GetWorldCorners(cantonades);
            Canvas c = r.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(cam, (cantonades[a] + cantonades[b]) / 2f);
        }

        // Ensenya el gest d'arrossegar: la fletxa (apuntant avall) va de la
        // peça 'des' a la peça 'fins', s'hi espera i torna a començar.
        private void Arrossegant(RectTransform des, RectTransform fins)
        {
            SenseFletxaAlMon();
            _onHaAnatLaCamera = null;
            if (Saltat || des == null || fins == null) { if (fins == null) AlPanell(des); else SenseFletxa(); return; }
            Vector2 a = (Mig(des, 0, 2)), b = (Mig(fins, 0, 2));   // el centre de cada peça
            const float cicle = 2f;
            float t = Mathf.Repeat(Time.unscaledTime, cicle) / cicle;
            float u = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.75f, t));
            if (!ALaFletxa(Vector2.Lerp(a, b, u), out Vector2 local)) return;
            fletxa.localEulerAngles = new Vector3(0f, 0f, _angleAvall);
            fletxa.anchoredPosition = local + Vector2.up * (fletxa.rect.height / 2f);
        }

        // Al costat esquerre d'una peça, sense girar (el dibuix apunta a la dreta): la creu.
        private void AlCostat(RectTransform objectiu)
        {
            SenseFletxaAlMon();
            _onHaAnatLaCamera = null;
            if (Saltat || objectiu == null) { SenseFletxa(); return; }
            if (!ALaFletxa(Mig(objectiu, 0, 1), out Vector2 local)) return;
            fletxa.localEulerAngles = Vector3.zero;
            float bot = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * balanceig;
            fletxa.anchoredPosition = local + Vector2.left * (separacio * 0.5f + fletxa.rect.width / 2f + bot);
        }
    }
}
