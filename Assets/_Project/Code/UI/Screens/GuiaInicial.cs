using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La guia dels primers minuts: compra el pantà, toca una granota, toca el
    // tren, ven, estalvia i millora, desbloqueja i contracta el primer
    // encarregat. Acaba just quan el joc passa a anar sol, que és el moment
    // que la gent nova no trobaria per si mateixa.
    //
    // Cada pas té tres preguntes que es fan cada frame mirant l'estat del joc
    // (no es compta "has tocat el que et deia"):
    //   · fet      → el resultat ja s'ha aconseguit: següent pas
    //   · enCurs   → l'acció ja s'ha fet i s'espera el resultat: la fletxa
    //                desapareix i el text explica què està passant
    //   · objectiu → què assenyala la fletxa
    // Si el jugador s'avança i fa coses en un altre ordre, la guia salta sola
    // fins on és.
    //
    // Abans de poder millorar o contractar cal estalviar 100 doblers, i això
    // vol dir fer el cicle granota → tren → tenda unes quantes vegades. En
    // aquests passos la fletxa va assenyalant el següent que es pot tocar
    // del cicle, i el text diu quant falta.
    public class GuiaInicial : MonoBehaviour
    {
        // Les altres guies (la de la cuina, la del pa) fan servir aquesta
        // mateixa bombolla de dalt, amb el seu botó de saltar el pas.
        public static GuiaInicial Instancia { get; private set; }

        [Header("Bombolla de text (al Canvas)")]
        [SerializeField] private GameObject arrel;
        [SerializeField] private TMP_Text text;
        [Tooltip("Amaga la bombolla i la fletxa fins al pas següent")]
        [SerializeField] private Button botoSaltar;

        [Header("Fletxa al món (opcional)")]
        [Tooltip("Un sprite qualsevol. Es col·loca damunt del que s'ha de tocar.")]
        [SerializeField] private Transform fletxa;
        [SerializeField] private Vector3 desplacamentDeLaFletxa = new Vector3(0f, 1.1f, 0f);
        [SerializeField] private float balanceig = 0.15f;

        [Header("Referències")]
        [SerializeField] private LlistaDePantans llistaDePantans;
        [SerializeField] private ControladorTren tren;
        [SerializeField] private Estacio estacio;
        [SerializeField] private Tenda tenda;

        [Header("Final")]
        [SerializeField] private float segonsDelMissatgeFinal = 4f;

        [Header("Bombolla apartada")]
        [Tooltip("Als passos que ensenyen un pantà (comprar el segon), la bombolla s'aparta això perquè es vegi")]
        [SerializeField] private Vector2 desplacamentAlPanta = new Vector2(-320f, 0f);

        private struct Pas
        {
            public Func<string> text;
            public Func<bool> fet;
            public Func<bool> enCurs;        // null = el pas no té espera
            public Func<string> textEnCurs;  // null = mentre espera, la bombolla s'amaga
            public Func<Transform> objectiu;
            public bool apartada;            // la bombolla s'aparta (desplacamentAlPanta)
        }

        private Pas[] _passos;
        private Vector3 _escalaDeLaFletxa = Vector3.one;
        private float _finalFins = -1f;
        private int _pasSaltat = -1;    // el pas que el jugador ha amagat amb "Saltar"
        private readonly List<ControladorGranota> _granotes = new List<ControladorGranota>();

        // ---------------------------------------------------------------
        // Dreceres a l'estat del joc
        // ---------------------------------------------------------------

        private Panta PrimerPanta =>
            llistaDePantans != null && llistaDePantans.Quantitat > 0 ? llistaDePantans.Obtenir(0) : null;

        private GestorDEncarregats Gestor => GestorDEncarregats.Instancia;

        // El botó de la botiga del HUD (la fletxa hi va, des de sota).
        private Transform _botoDeLaBotiga;
        private Transform BotoDeLaBotiga
        {
            get
            {
                if (_botoDeLaBotiga != null) return _botoDeLaBotiga;
                foreach (BotoDePanellGlobal b in FindObjectsByType<BotoDePanellGlobal>(FindObjectsSortMode.None))
                    if (b.Accio == AccioDeBoto.Botiga) return _botoDeLaBotiga = b.transform;
                return null;
            }
        }

        private static bool BotigaOberta => PanellDeBotiga.Instancia != null && PanellDeBotiga.Instancia.EstaOberta;
        private static bool CalendariObert => PanellDelCalendari.Instancia != null && PanellDelCalendari.Instancia.EstaObert;

        private Panta SegonPanta =>
            llistaDePantans != null && llistaDePantans.Quantitat > 1 ? llistaDePantans.Obtenir(1) : null;

        // Algun encarregat ja ha fet servir l'habilitat.
        private bool HabilitatFeta
        {
            get
            {
                if (Gestor == null) return false;
                foreach (EncarregatPosseit e in Gestor.Posseits)
                    if (e != null && e.fiDeLHabilitat != System.DateTime.MinValue) return true;
                return false;
            }
        }

        // El tren ja ha portat mosques a l'estació (o, sense la cuina, s'ha venut al restaurant).
        private bool TrenFet =>
            (estacio != null && (estacio.DoblersEmmagatzemats > 0 || estacio.TotalVenut > 0)) ||
            (tenda != null && tenda.TotalVenut > 0);

        private static double Doblers =>
            CurrencyManager.Instancia != null ? CurrencyManager.Instancia.doblersActuals : 0;

        private double CostDeMillorarElPanta =>
            PrimerPanta != null ? PrimerPanta.CostDeMillora(1) : 0;

        private double PreuDelPrimerEncarregat =>
            Gestor != null ? Gestor.PreuDeLaSeguentCompra(TipusDeLloc.Panta) : 0;

        private bool PanellDeMilloraObert =>
            PanellDeMillora.Instancia != null && PanellDeMillora.Instancia.EstaObert;

        private bool PanellDEncarregatsObert =>
            PanellDEncarregats.Instancia != null && PanellDEncarregats.Instancia.EstaObert;

        private ClientDelRestaurant ClientQueEspera =>
            tenda != null ? tenda.ClientQueEspera : null;

        private bool AlgunaGranotaTreballa
        {
            get
            {
                if (PrimerPanta == null) return false;
                PrimerPanta.GetComponentsInChildren(_granotes);   // només les actives
                foreach (ControladorGranota g in _granotes)
                    if (g.estatActual != EstatGranota.Idle) return true;
                return false;
            }
        }

        private Transform GranotaQuieta
        {
            get
            {
                if (PrimerPanta == null) return null;
                PrimerPanta.GetComponentsInChildren(_granotes);
                foreach (ControladorGranota g in _granotes)
                    if (g.estatActual == EstatGranota.Idle) return g.transform;
                return null;
            }
        }

        // El següent que es pot tocar del cicle, mirant des del final: el que
        // ja està a punt de convertir-se en doblers va primer. Si tot treballa,
        // no hi ha res a tocar i la fletxa s'amaga.
        private Transform SeguentDelCicle()
        {
            ClientDelRestaurant c = ClientQueEspera;
            if (c != null && estacio != null && estacio.DoblersEmmagatzemats > 0)
                return c.transform;

            if (tren != null && tren.estatActual == EstatTren.Esperant &&
                llistaDePantans != null && llistaDePantans.IndexMesLlunyaAmbCarrega() >= 0)
                return tren.transform;

            return GranotaQuieta;
        }

        // La missió i, a sota, com va: "Millora el pantà 1\n250/400".
        private string Falten(double preu, string missio) =>
            Textos.F("guia.estalvia",
                FormatadorDeNombres.Doblers(System.Math.Min(Doblers, preu)) + "/" + FormatadorDeNombres.Doblers(preu) + Icones.Moneda,
                missio);

        // ---------------------------------------------------------------
        // Els passos
        // ---------------------------------------------------------------

        private string NivellDelsEncarregats => Textos.F("guia.nivell", Gestor != null ? Gestor.NivellDeDesbloqueig : 5);

        private void Awake()
        {
            Instancia = this;
            if (arrel != null)
            {
                arrel.SetActive(false);
                // La bombolla és només informativa: no ha de tapar mai els tocs
                // al món, que és el que impedia comprar el pantà. Menys el botó
                // de saltar, que sí que s'ha de poder tocar.
                foreach (Graphic g in arrel.GetComponentsInChildren<Graphic>(true))
                    if (botoSaltar == null || !g.transform.IsChildOf(botoSaltar.transform)) g.raycastTarget = false;
            }
            if (fletxa != null) { _escalaDeLaFletxa = fletxa.localScale; fletxa.gameObject.SetActive(false); }
            if (botoSaltar != null) botoSaltar.onClick.AddListener(Saltar);

            _passos = new[]
            {
                new Pas {
                    text = () => Textos.T("guia.comprar"),
                    fet = () => PrimerPanta != null && PrimerPanta.EstaComprat,
                    objectiu = () => Fill<BotoDeCompra>(PrimerPanta)
                },
                new Pas {
                    text = () => Textos.T("guia.granota"),
                    fet = () => PrimerPanta != null && PrimerPanta.DoblersALaCapsa > 0,
                    enCurs = () => AlgunaGranotaTreballa,
                    objectiu = () => GranotaQuieta
                },
                new Pas {
                    text = () => Textos.T("guia.tren"),
                    fet = () => TrenFet,
                    enCurs = () => tren != null && (tren.estatActual != EstatTren.Esperant || tren.CarregaActual > 0),
                    objectiu = () => tren != null ? tren.transform : null
                },
                new Pas {
                    text = () => Textos.T("guia.client"),
                    // Amb la cuina no hi ha clients que menjar: el pas es dona per fet
                    // quan ho és el del tren. (Fet sempre, la guia saltava fins aquí
                    // des del principi i es menjava comprar, granota i tren.)
                    fet = () => Funcionalitats.Comandes ? TrenFet : tenda != null && tenda.TotalVenut > 0,
                    enCurs = () => tenda != null && tenda.AlgunClientMenja,
                    objectiu = () => ClientQueEspera != null ? ClientQueEspera.transform : null
                },
                new Pas {
                    text = () => Doblers < CostDeMillorarElPanta
                        ? Falten(CostDeMillorarElPanta, Textos.T("guia.millora"))
                        : Textos.T("guia.millora"),
                    fet = () => PrimerPanta != null && PrimerPanta.Nivell >= 2,
                    enCurs = () => PanellDeMilloraObert && Doblers >= CostDeMillorarElPanta,
                    textEnCurs = () => Textos.T("guia.millora.espera"),
                    objectiu = () => Doblers < CostDeMillorarElPanta
                        ? SeguentDelCicle()
                        : Fill<BotoDeMillora>(PrimerPanta)
                },
                new Pas {
                    text = () => Doblers < CostDeMillorarElPanta
                        ? Falten(CostDeMillorarElPanta, NivellDelsEncarregats)
                        : NivellDelsEncarregats,
                    fet = () => Gestor != null && Gestor.EstanDesbloquejats,
                    enCurs = () => PanellDeMilloraObert && Doblers >= CostDeMillorarElPanta,
                    textEnCurs = () => Textos.T("guia.nivell.espera"),
                    objectiu = () => Doblers < CostDeMillorarElPanta
                        ? SeguentDelCicle()
                        : Fill<BotoDeMillora>(PrimerPanta)
                },
                new Pas {
                    text = () => Doblers < PreuDelPrimerEncarregat
                        ? Falten(PreuDelPrimerEncarregat, Textos.T("guia.contractar"))
                        : Textos.T("guia.contractar"),
                    fet = () => Gestor != null && Gestor.Posseits.Count > 0,
                    enCurs = () => PanellDEncarregatsObert && Doblers >= PreuDelPrimerEncarregat,
                    textEnCurs = () => Textos.T("guia.contractar.espera"),
                    objectiu = () => Doblers < PreuDelPrimerEncarregat
                        ? SeguentDelCicle()
                        : Fill<SiluetaDEncarregat>(PrimerPanta)
                },
                new Pas {
                    text = () => Textos.T("guia.assignar"),
                    fet = () => Gestor != null && Gestor.HiHaAlgunAssignat,
                    enCurs = () => PanellDEncarregatsObert,
                    textEnCurs = () => Textos.T("guia.assignar.espera"),
                    objectiu = () => Fill<SiluetaDEncarregat>(PrimerPanta)
                },
                // El primer encarregat és sempre el de velocitat de recol·lecció:
                // se n'explica l'habilitat i s'activa.
                new Pas {
                    text = () => Textos.T("guia.habilitat"),
                    fet = () => HabilitatFeta,
                    enCurs = () => PanellDEncarregatsObert,
                    textEnCurs = () => Textos.T("guia.habilitat.espera"),
                    objectiu = () => BotoDeLHabilitat
                },
                // La botiga surt ara (AparicioAlHUD): una visita a recollir la recompensa diària.
                // La fletxa va al botó de la botiga, després al regal gratis i, amb el
                // calendari obert, a la casella d'avui.
                new Pas {
                    text = () => CalendariObert || BotigaOberta ? Textos.T("guia.botiga.espera") : Textos.T("guia.botiga"),
                    fet = () => GestorDeBotiga.Instancia == null || !GestorDeBotiga.Instancia.PotRecollirElCalendari,
                    objectiu = () => CalendariObert ? PanellDelCalendari.Instancia.CasellaPerRecollir
                                   : BotigaOberta ? PanellDeBotiga.Instancia.TargetaDelRegal
                                   : BotoDeLaBotiga
                },
                new Pas {
                    text = () => Doblers < CostDeMillorarElPanta
                        ? Falten(CostDeMillorarElPanta, Textos.T("guia.nivell10"))
                        : Textos.T("guia.nivell10"),
                    fet = () => PrimerPanta != null && PrimerPanta.Nivell >= 10,
                    enCurs = () => PanellDeMilloraObert && Doblers >= CostDeMillorarElPanta,
                    textEnCurs = () => Textos.T("guia.nivell.espera"),
                    objectiu = () => Doblers < CostDeMillorarElPanta ? null : Fill<BotoDeMillora>(PrimerPanta)
                },
                new Pas {
                    text = () => SegonPanta != null && Doblers < SegonPanta.PreuDeCompra
                        ? Falten(SegonPanta.PreuDeCompra, Textos.T("guia.segon"))
                        : Textos.T("guia.segon"),
                    fet = () => SegonPanta != null && SegonPanta.EstaComprat,
                    objectiu = () => Fill<BotoDeCompra>(SegonPanta),
                    apartada = true
                },
            };

            // El GameManager ho ha de saber per dir quan s'ha acabat la guia.
            if (GameManager.Instancia != null) GameManager.Instancia.PassosDeLaGuia = _passos.Length;
        }

        // ---------------------------------------------------------------
        // La bombolla per a les altres guies
        // ---------------------------------------------------------------

        private bool _deFora;
        private Action _saltarDeFora;

        // Una altra guia ensenya un pas a la bombolla: el botó de saltar crida 'saltar'.
        // desplacament: per apartar-la del que s'ensenya (en píxels del canvas).
        public void EnsenyarDeFora(string missatge, Action saltar, Vector2 desplacament = default)
        {
            _deFora = true;
            _saltarDeFora = saltar;
            _finalFins = -1f;
            AmagarFletxa();
            if (arrel != null && !arrel.activeSelf) arrel.SetActive(true);
            if (text != null) text.text = missatge;
            Desplacar(desplacament);
        }

        public bool EnsenyaDeFora => _deFora && arrel != null && arrel.activeSelf;

        public void AmagarDeFora()
        {
            if (!_deFora) return;
            _deFora = false;
            _saltarDeFora = null;
            Desplacar(Vector2.zero);
            if (arrel != null && arrel.activeSelf) arrel.SetActive(false);
        }

        // La bombolla, al seu lloc (el de l'escena) més el desplaçament.
        private Vector2? _llocDeLaBombolla;
        private void Desplacar(Vector2 d)
        {
            if (!(arrel != null && arrel.transform is RectTransform rt)) return;
            if (_llocDeLaBombolla == null) _llocDeLaBombolla = rt.anchoredPosition;
            rt.anchoredPosition = _llocDeLaBombolla.Value + d;
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
            if (_canvasDeLaFletxa != null) Destroy(_canvasDeLaFletxa.gameObject);
        }

        // ---------------------------------------------------------------
        // El primer client: quan arriba, la càmera hi va i la guia diu que
        // el toquis a veure què vol. Mirar-lo (obrir el ventall) acaba el pas
        // i la guia continua on era (comprar el segon pantà).
        // ---------------------------------------------------------------

        private ClientDeComanda _clientEnsenyat;
        private bool _ensenyantElClient;
        private bool _clientArribat;

        private bool PrimerClient(GameManager gm)
        {
            _ensenyantElClient = false;
            if (gm.PrimerClientVist) return false;
            if (VentallDeComanda.Instancia != null && VentallDeComanda.Instancia.EstaObert)
            {
                ClientVist(gm);
                return false;
            }
            ClientDeComanda c = TaulellDeComandes.Instancia != null ? TaulellDeComandes.Instancia.PrimerDeLaFila : null;
            if (c == null) { _clientEnsenyat = null; return false; }

            // En sortir, fora els panells que tapen el món; i la càmera el segueix
            // mentre camina fins al seu lloc (i el centra quan hi arriba).
            if (c != _clientEnsenyat)
            {
                _clientEnsenyat = c;
                if (PanellDEncarregats.Instancia != null && PanellDEncarregats.Instancia.EstaObert) PanellDEncarregats.Instancia.Tancar();
                if (PanellDeMillora.Instancia != null && PanellDeMillora.Instancia.EstaObert) PanellDeMillora.Instancia.Tancar();
                _clientArribat = false;
            }
            if (!_clientArribat)
            {
                ControladorDeCamera cam = Camera.main != null ? Camera.main.GetComponent<ControladorDeCamera>() : null;
                if (cam != null) cam.CentrarEn(c.transform.position);
                _clientArribat = c.EsperaAlSeuLloc;
            }

            _ensenyantElClient = true;
            Analitica.Guia("client", 0);
            if (arrel != null && !arrel.activeSelf) arrel.SetActive(true);
            if (text != null) text.text = Textos.T("guia.client_nou");
            Desplacar(Vector2.zero);
            AmagarFletxaDeUI();
            if (fletxa == null) return true;
            if (!fletxa.gameObject.activeSelf) fletxa.gameObject.SetActive(true);
            _fletxaMeva = true;
            float bot = Mathf.Sin(Time.unscaledTime * 4f) * balanceig;
            fletxa.localScale = _escalaDeLaFletxa;
            fletxa.position = c.Cap + desplacamentDeLaFletxa * 0.6f + new Vector3(0f, bot, 0f);
            return true;
        }

        // ---------------------------------------------------------------
        // "Recollir sol": quan surt, la guia l'assenyala fins que s'encén.
        // ---------------------------------------------------------------

        private bool _ensenyantAutoRecollir;

        private bool AutoRecollir(GameManager gm)
        {
            _ensenyantAutoRecollir = false;
            if (gm.GuiaDelAutoRecollirFeta || !gm.EsVeu(GameManager.BotoDelHUD.AutoRecollir)) return false;
            if (GestorDeLaCuina.Instancia != null && GestorDeLaCuina.Instancia.AutoRecollir) { AutoRecollirFet(gm); return false; }
            CommutadorDAutoRecollir casella = FindFirstObjectByType<CommutadorDAutoRecollir>();
            if (casella == null) return false;

            _ensenyantAutoRecollir = true;
            Analitica.Guia("auto", 0);
            if (arrel != null && !arrel.activeSelf) arrel.SetActive(true);
            if (text != null) text.text = Textos.T("guia.auto");
            Desplacar(Vector2.zero);
            AmagarFletxaDelMon();
            FletxaAlPanell((RectTransform)casella.transform);
            return true;
        }

        private void AutoRecollirFet(GameManager gm)
        {
            Analitica.Guia("auto", -1);
            gm.GuiaDelAutoRecollirFeta = true;
            gm.SaveGameData();
            AmagarFletxa();
        }

        private void ClientVist(GameManager gm)
        {
            Analitica.Guia("client", -1);
            gm.PrimerClientVist = true;
            gm.SaveGameData();
            _clientEnsenyat = null;
            AmagarFletxa();
        }

        // Amaga el pas d'ara. Quan el joc passi al següent, la guia torna.
        private void Saltar()
        {
            if (_deFora) { _saltarDeFora?.Invoke(); return; }
            if (_ensenyantAutoRecollir && GameManager.Instancia != null) { Analitica.GuiaSaltada("auto", 0); AutoRecollirFet(GameManager.Instancia); Amagar(); return; }
            // Saltar el del client el dona per vist.
            if (_ensenyantElClient && GameManager.Instancia != null) { Analitica.GuiaSaltada("client", 0); ClientVist(GameManager.Instancia); Amagar(); return; }
            if (_finalFins > 0f) { _finalFins = -1f; Amagar(); return; }
            if (GameManager.Instancia != null)
            {
                _pasSaltat = GameManager.Instancia.PasDeLaGuia;
                Analitica.GuiaSaltada("inicial", _pasSaltat);
            }
            Amagar();
        }

        // El botonet de l'habilitat de l'encarregat del primer pantà; mentre no
        // es veu (s'està recarregant), l'encarregat.
        private Transform BotoDeLHabilitat
        {
            get
            {
                SiluetaDEncarregat sil = PrimerPanta != null ? PrimerPanta.GetComponentInChildren<SiluetaDEncarregat>() : null;
                if (sil == null) return null;
                Transform boto = sil.BotoDHabilitatVisible;
                return boto != null ? boto : sil.transform;
            }
        }

        private static Transform Fill<T>(Component pare) where T : Component
        {
            if (pare == null) return null;
            T c = pare.GetComponentInChildren<T>();   // només els actius
            return c != null ? c.transform : null;
        }

        // ---------------------------------------------------------------
        // Bucle
        // ---------------------------------------------------------------

        private void Update()
        {
            // La bombolla la fa servir una altra guia: aquesta ja ha acabat.
            if (_deFora) return;
            GameManager gm = GameManager.Instancia;
            if (gm == null || !gm.PartidaCarregada) { Amagar(); return; }

            if (_finalFins > 0f)
            {
                if (Time.unscaledTime >= _finalFins) { _finalFins = -1f; Amagar(); }
                return;
            }

            // El primer client passa davant del pas que toqui.
            if (!gm.GuiaAcabada && PrimerClient(gm)) return;
            // I la casella "Recollir sol", quan surt (amb el sisè pantà).
            if (AutoRecollir(gm)) return;

            int pas = gm.PasDeLaGuia;
            if (pas >= _passos.Length) { Analitica.Guia("inicial", -1); Amagar(); return; }

            // Si el jugador s'ha avançat, saltem fins al darrer pas ja fet.
            int nou = pas;
            for (int i = _passos.Length - 1; i >= pas; i--)
            {
                if (_passos[i].fet()) { nou = i + 1; break; }
            }

            if (nou != pas)
            {
                gm.PasDeLaGuia = nou;
                if (nou >= _passos.Length)
                {
                    EnsenyarFinal();
                    gm.AvisarQueLaGuiaSHaAcabat();
                    gm.SaveGameData();
                    return;
                }
            }

            // Amagat amb "Saltar": fins que no s'arribi al pas següent, res.
            if (nou == _pasSaltat) { Amagar(); return; }

            Analitica.Guia("inicial", nou);
            Ensenyar(_passos[nou]);
        }

        private void Ensenyar(Pas pas)
        {
            // Acció feta, esperant el resultat: la fletxa fora, perquè ja no
            // hi ha res a tocar. Si es veu què passa (la granota caçant, el
            // tren anant, el client menjant) no cal dir-ho: la bombolla
            // s'amaga fins que torni a tocar fer alguna cosa.
            bool esperant = pas.enCurs != null && pas.enCurs();
            if (esperant && pas.textEnCurs == null) { Amagar(); return; }

            if (arrel != null && !arrel.activeSelf) arrel.SetActive(true);
            Desplacar(pas.apartada ? desplacamentAlPanta : Vector2.zero);
            if (text != null)
                text.text = esperant && pas.textEnCurs != null ? pas.textEnCurs() : pas.text();

            if (fletxa == null) return;

            Transform objectiu = esperant ? null : pas.objectiu();
            if (objectiu == null)
            {
                AmagarFletxa();
                return;
            }

            // Una peça de la UI (un botó del HUD, una targeta de la botiga): la
            // fletxa de UI, que es dibuixa per sobre dels panells.
            if (objectiu is RectTransform rt)
            {
                AmagarFletxaDelMon();
                FletxaAlPanell(rt);
                return;
            }
            AmagarFletxaDeUI();
            if (!fletxa.gameObject.activeSelf) fletxa.gameObject.SetActive(true);
            _fletxaMeva = true;
            float bot = Mathf.Sin(Time.unscaledTime * 4f) * balanceig;
            fletxa.localScale = _escalaDeLaFletxa;
            fletxa.position = objectiu.position + desplacamentDeLaFletxa + new Vector3(0f, bot, 0f);
        }

        private void EnsenyarFinal()
        {
            if (arrel != null) arrel.SetActive(true);
            if (text != null) text.text = Textos.T("guia.final");
            Desplacar(Vector2.zero);
            AmagarFletxa();
            _finalFins = Time.unscaledTime + segonsDelMissatgeFinal;
        }

        private void Amagar()
        {
            if (arrel != null && arrel.activeSelf) arrel.SetActive(false);
            AmagarFletxa();
        }

        // Només si l'havia posat ella: acabada aquesta guia, la fa servir la de la cuina.
        private bool _fletxaMeva;
        private void AmagarFletxa()
        {
            AmagarFletxaDelMon();
            AmagarFletxaDeUI();
        }

        private void AmagarFletxaDelMon()
        {
            if (!_fletxaMeva) return;
            _fletxaMeva = false;
            if (fletxa != null && fletxa.gameObject.activeSelf) fletxa.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------
        // La fletxa de UI: en un canvas propi per sobre de tot (la botiga, el
        // calendari), amb el dibuix de la del món. Apunta a la peça des de
        // dalt; si la peça és a dalt de tot (el HUD), des de sota.
        // ---------------------------------------------------------------

        private RectTransform _canvasDeLaFletxa, _fletxaDeUI;
        private float _angleAvall;   // el gir de la fletxa del món, que apunta avall

        private void FletxaAlPanell(RectTransform objectiu)
        {
            if (_fletxaDeUI == null) FerLaFletxaDeUI();
            var cantonades = new Vector3[4];
            objectiu.GetWorldCorners(cantonades);
            Canvas c = objectiu.GetComponentInParent<Canvas>();
            Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
            Vector2 dalt = RectTransformUtility.WorldToScreenPoint(cam, (cantonades[1] + cantonades[2]) / 2f);
            Vector2 baix = RectTransformUtility.WorldToScreenPoint(cam, (cantonades[0] + cantonades[3]) / 2f);
            bool desDeSota = dalt.y > Screen.height * 0.8f;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasDeLaFletxa, desDeSota ? baix : dalt, null, out Vector2 p);
            float mida = _fletxaDeUI.sizeDelta.y;
            float bot = Mathf.Sin(Time.unscaledTime * 4f) * 14f;
            p += desDeSota ? Vector2.down * (mida * 0.6f + bot) : Vector2.up * (mida * 0.6f + bot);
            _fletxaDeUI.anchoredPosition = p;
            // Apunta avall (girada com la del món); des de sota, mitja volta: amunt.
            _fletxaDeUI.localEulerAngles = new Vector3(0f, 0f, _angleAvall + (desDeSota ? 180f : 0f));
            if (!_fletxaDeUI.gameObject.activeSelf) _fletxaDeUI.gameObject.SetActive(true);
        }

        private void AmagarFletxaDeUI()
        {
            if (_fletxaDeUI != null && _fletxaDeUI.gameObject.activeSelf) _fletxaDeUI.gameObject.SetActive(false);
        }

        private void FerLaFletxaDeUI()
        {
            // Un canvas arrel (no penja de res): sempre a pantalla i per sobre.
            var go = new GameObject("CanvasFletxaDeLaGuia", typeof(RectTransform));
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 300;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            _canvasDeLaFletxa = (RectTransform)go.transform;

            var f = new GameObject("Fletxa", typeof(RectTransform));
            _fletxaDeUI = (RectTransform)f.transform;
            _fletxaDeUI.SetParent(go.transform, false);
            _fletxaDeUI.anchorMin = _fletxaDeUI.anchorMax = new Vector2(0.5f, 0.5f);
            _fletxaDeUI.sizeDelta = new Vector2(120f, 120f);
            Image img = f.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            SpriteRenderer delMon = fletxa != null ? fletxa.GetComponentInChildren<SpriteRenderer>(true) : null;
            if (delMon != null && delMon.sprite != null)
            {
                img.sprite = delMon.sprite;
                img.color = delMon.color;
                // Com la del món: el seu gir i els seus miralls.
                _angleAvall = delMon.transform.eulerAngles.z;
                Vector3 e = delMon.transform.lossyScale;
                _fletxaDeUI.localScale = new Vector3(
                    (delMon.flipX ? -1f : 1f) * Mathf.Sign(e.x == 0 ? 1 : e.x),
                    (delMon.flipY ? -1f : 1f) * Mathf.Sign(e.y == 0 ? 1 : e.y), 1f);
            }
            f.SetActive(false);
        }
    }
}
