using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace IdleFrogs.Game
{
    // La partida sencera: llegeix i desa el fitxer, porta els globals (gemes,
    // guia, botiga, països oberts) i sap en quin país som. Viu fora de les
    // escenes (Resources/Sistemes, l'instancia Arrencada) i sobreviu als canvis
    // d'escena: país → mapa → país.
    //
    // El que és de cada país (pantans, tren, estació, restaurant) viu a la
    // seva escena i ens ho dona EscenaDelPais en arrencar. Sense país carregat
    // (al mapa) la partida continua: els països produeixen com a offline.
    [DefaultExecutionOrder(-200)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instancia { get; private set; }

        [Header("Interval de ticks")]
        [Tooltip("La frequencia de la logica del joc funciona amb segons (0.1 = 10 ticks / segon)")]
        [SerializeField] private float intervalDeTick = 0.1f;

        [Header("Escenes")]
        [Tooltip("La dels pantans: la mateixa per a tots els països")]
        [SerializeField] private string escenaDelPais = "MainScene";
        [SerializeField] private string escenaDelMapa = "Mapa";
        [SerializeField] private string escenaDelPrestigi = "Prestigi";
        [SerializeField] private string escenaDeLaRecerca = "Recerca";
        [SerializeField] private string escenaDeLArena = "Arena";

        [Header("Guardat")]
        [SerializeField] private float segonsEntreAutoGuardats = 30f;

        [Header("Zona")]
        [Tooltip("El territori en què comença una partida nova (país × 10 + territori). Després mana el guardat.")]
        [SerializeField] private int zona = 0;

        [Header("Partida nova")]
        [Tooltip("Just el que costa el primer pantà: l'únic que pots fer és comprar-lo.")]
        [SerializeField] private double doblersInicials = 10;

        // El tope: més enllà d'aquest temps fora no es compta res més.
        [Header("Progrés offline")]
        [Tooltip("672 h = 4 setmanes")]
        [SerializeField] private float horesMaximesOffline = 672f;
        [Tooltip("Per sota d'això no s'ensenya el panell: els doblers es donen directament")]
        [SerializeField] private float segonsMinimsPerAvisar = 60f;

        public event Action EnTickDeJoc;
        public event Action EnTickDeSegon;

        // La recompensa offline queda pendent fins que el jugador l'accepta al
        // panell, i es guarda amb la partida: si tanca l'app abans, no la perd.
        public event Action<RecompensaOffline> EnProgresOffline;
        private RecompensaOffline _offlinePendent;

        public bool HiHaRecompensaOffline => _offlinePendent.HiHaRecompensa;
        public RecompensaOffline RecompensaOfflinePendent => _offlinePendent;

        // El país de l'escena està carregat i en marxa (al mapa és false).
        public bool PartidaCarregada { get; private set; }
        public bool HiHaPais => _pais != null;

        // La guia inicial viu a la UI, que no podem referenciar; el seu
        // progrés sí que el guardem nosaltres.
        public int PasDeLaGuia { get; set; }
        // Quants passos té la guia (el posa GuiaInicial). Sense guia a
        // l'escena és 0, i llavors es dona per acabada.
        public int PassosDeLaGuia { get; set; }
        public bool GuiaAcabada => PasDeLaGuia >= PassosDeLaGuia;
        public bool GuiaDeLaCuinaFeta { get; set; }
        public bool AutoRecollir { get; set; }
        public bool GuiaDelPaFeta { get; set; }
        public bool PrimerClientVist { get; set; }
        public bool GuiaDelAutoRecollirFeta { get; set; }

        // Els botons del HUD surten quan són rellevants i ja no s'amaguen.
        public enum BotoDelHUD { Botiga = 1, Mapa = 2, Comandes = 4, AutoRecollir = 8 }
        public int BotonsDelHUD { get; set; }
        public bool EsVeu(BotoDelHUD b) => (BotonsDelHUD & (int)b) != 0;
        public void Ensenyar(BotoDelHUD b) => BotonsDelHUD |= (int)b;

        // El segon pantà no es ven fins que s'acaba la guia: ara ja es pot.
        public void AvisarQueLaGuiaSHaAcabat()
        {
            if (Llista != null) Llista.ActualitzarEstats();
        }

        private float _temporitzadorTick;
        private float _temporitzadorSegon;
        private float _comptadorDAutoGuardat;

        // Tot el que hi ha guardat, amb totes les zones. Es manté en memòria
        // perquè en guardar només se substitueixi la zona d'aquesta escena.
        private DadesDePartida _dades;
        private bool _globalsCarregats;
        // De quin país són els doblers que té ara el CurrencyManager (-1 = de cap).
        // Tots els territoris d'un país comparteixen la moneda.
        private int _paisDeLaMoneda = -1;

        // L'escena del país, quan n'hi ha.
        private EscenaDelPais _pais;
        private LlistaDePantans Llista => _pais != null ? _pais.Llista : null;
        private ControladorTren Tren => _pais != null ? _pais.Tren : null;
        public int NivellDelTren => Tren != null ? Tren.Nivell : 0;
        private Estacio Estacio => _pais != null ? _pais.Estacio : null;
        private Tenda Tenda => _pais != null ? _pais.Tenda : null;

        public int Zona => zona;
        // El país (índex, sense la ciutat comercial) i el territori d'on ets.
        public int Pais => Territoris.PaisDe(zona);
        public int Territori => Territoris.TerritoriDe(zona);
        private DateTime _marcaCarregada = DateTime.MinValue;
        private DateTime _momentDePausa;
        private bool _enPausa;

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            Instancia = this;
            // Si som l'arrel (Sistemes ho és), sobrevivim als canvis d'escena.
            if (transform.parent == null) DontDestroyOnLoad(gameObject);

            // El país on eres: tot el que en depèn (aspecte, moneda) el vol saber aviat.
            _dades = ServeiDeGuardat.Carregar();
            if (_dades != null)
                zona = EsObert(_dades.zonaActual) ? _dades.zonaActual : 0;
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        // Start i no Awake: aquí ja s'han executat tots els Awake (CurrencyManager,
        // GestorDeBotiga...). Si el país arrenca abans, ell mateix ho demana.
        // Si el joc arrenca a la pantalla de càrrega, els globals s'esperen que hi acabi
        // (l'hora del servidor, la partida del núvol): ho fa AcabarLaCarrega.
        public const string EscenaDeCarrega = "Carrega";
        public string NomDeLEscenaDelPais => escenaDelPais;

        private void Start()
        {
            if (SceneManager.GetActiveScene().name == EscenaDeCarrega) return;
            CarregarGlobals();
        }

        // Quan es va desar la partida d'aquest mòbil (MinValue si no n'hi ha). Fins que
        // no es carreguen els globals no es desa res, i és la de l'última vegada.
        public DateTime MomentDeLaPartidaLocal =>
            _dades != null && _dades.marcaDeTempsUtc != 0 ? DateTime.FromBinary(_dades.marcaDeTempsUtc) : DateTime.MinValue;

        // La pantalla de càrrega ha acabat: si cal, la partida del núvol substitueix la
        // d'aquí; després es carreguen els globals. L'escena del país la carrega ella.
        public void AcabarLaCarrega(string partidaDelNuvol)
        {
            if (!string.IsNullOrEmpty(partidaDelNuvol) && ServeiDeGuardat.GuardarText(partidaDelNuvol))
            {
                Analitica.Registrar("compte", ("accio", "sincronitzar_del_nuvol"));
                _dades = ServeiDeGuardat.Carregar();
                _globalsCarregats = false;
                _paisDeLaMoneda = -1;
                zona = _dades != null && EsObert(_dades.zonaActual) ? _dades.zonaActual : 0;
            }
            CarregarGlobals();
        }

        void Update()
        {
            _temporitzadorTick += Time.deltaTime;
            if (_temporitzadorTick >= intervalDeTick)
            {
                _temporitzadorTick -= intervalDeTick;
                EnTickDeJoc?.Invoke();
            }

            _temporitzadorSegon += Time.deltaTime;
            if (_temporitzadorSegon >= 1.0f)
            {
                _temporitzadorSegon -= 1.0f;
                EnTickDeSegon?.Invoke();
            }

            _comptadorDAutoGuardat += Time.deltaTime;
            if (_comptadorDAutoGuardat >= segonsEntreAutoGuardats)
            {
                _comptadorDAutoGuardat = 0f;
                SaveGameData();
            }
        }

        // ---------------------------------------------------------------
        // El país de l'escena
        // ---------------------------------------------------------------

        // La crida EscenaDelPais al seu Start. Com que som nosaltres els qui
        // cridem InicialitzarPantans(), les granotes es reparteixen sempre
        // DESPRÉS d'haver carregat els nivells guardats.
        public void EntrarAlPais(EscenaDelPais pais)
        {
            _pais = pais;
            CarregarGlobals();
            CarregarZona();

            if (Llista != null) Llista.InicialitzarPantans();
            else Debug.LogError("GameManager: EscenaDelPais no té LlistaDePantans");

            if (Tenda != null) Tenda.InicialitzarTenda();
            else Debug.LogError("GameManager: EscenaDelPais no té Tenda");

            // Les unitats ja existeixen i els nivells ja s'han carregat, així
            // que aquí és on els bonus i l'automatisme arriben als trams.
            if (GestorDEncarregats.Instancia != null)
                GestorDEncarregats.Instancia.RegistrarUnitats(Llista, Tren, Tenda);

            // L'últim: l'idle depèn dels nivells i dels bonus dels encarregats.
            if (_marcaCarregada != DateTime.MinValue)
                AplicarProgresOffline(_marcaCarregada);

            PartidaCarregada = true;

            // Guardem ja: si l'app es tanqués abans del primer autoguardat, la
            // partida guardada encara tindria la marca de temps vella, i el
            // proper cop es tornaria a comptar el mateix temps fora.
            SaveGameData();
            Debug.Log($"GameManager: país carregat (zona {zona})");
        }

        // L'escena del país es descarrega: ja no hi ha unitats a qui preguntar.
        public void SortirDelPais(EscenaDelPais pais)
        {
            if (_pais != pais) return;
            _pais = null;
            PartidaCarregada = false;
            _marcaCarregada = DateTime.MinValue;
        }

        // ---------------------------------------------------------------
        // Progrés offline
        // ---------------------------------------------------------------

        // Al mòbil el joc no sempre es tanca: sovint només passa a segon pla
        // i en tornar continua on era. Aquest temps també es dona com a
        // offline. Al mapa no cal: el temps es compta en tornar al país.
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveGameData();
                _momentDePausa = Rellotge.Ara;
                _enPausa = true;
            }
            else if (_enPausa)
            {
                _enPausa = false;
                if (!PartidaCarregada) return;
                AplicarProgresOffline(_momentDePausa);
                SaveGameData();
            }
        }

        // La crida el panell en acceptar (o tancar). Torna el que s'ha cobrat.
        // factor: 2 si ha vist l'anunci de doblar-ho.
        public double CobrarRecompensaOffline(double factor = 1)
        {
            double doblers = _offlinePendent.doblers * factor;
            Analitica.Registrar("offline_recollit", ("doblers", Analitica.Log10(doblers)), ("x2", factor > 1),
                                ("segons_fora", System.Math.Round(_offlinePendent.segonsFora)));
            _offlinePendent = default;
            if (doblers > 0 && CurrencyManager.Instancia != null)
                CurrencyManager.Instancia.AfegirDoblers(doblers);
            SaveGameData();
            return doblers;
        }

        // Les tres capacitats de la cadena: el que podrien fer treballant sense
        // parar. Els pantans només compten si són comprats i a l'abast del tren
        // (no darrere d'una barrera). Sense país carregat, tot és 0.
        //
        // Amb 'nomesAutomatitzat' compta només el que va sol: un pantà sense
        // encarregat no suma, i un tren o un restaurant sense encarregat valen 0.
        // Amb 'senseHabilitats' es mesura amb els bonus passius dels encarregats,
        // sense les habilitats que estiguin enceses: el ritme de sempre, que no
        // es pot inflar un moment per pagar menys gemes.
        public MesuresDeLaCadena Mesures(bool nomesAutomatitzat = false, bool senseHabilitats = false)
        {
            if (!senseHabilitats) return MesurarAra(nomesAutomatitzat);

            var unitats = new System.Collections.Generic.List<UnitatMillorable>();
            if (Llista != null)
                for (int i = 0; i < Llista.Quantitat; i++)
                    if (Llista.Obtenir(i) != null) unitats.Add(Llista.Obtenir(i));
            if (Tren != null) unitats.Add(Tren);
            if (Tenda != null) unitats.Add(Tenda);

            var abans = new Bonificacions[unitats.Count];
            for (int i = 0; i < unitats.Count; i++) abans[i] = unitats[i].CanviarBonusEnSilenci(unitats[i].BonusPassiu);
            try { return MesurarAra(nomesAutomatitzat); }
            finally
            {
                for (int i = 0; i < unitats.Count; i++) unitats[i].CanviarBonusEnSilenci(abans[i]);
            }
        }

        private MesuresDeLaCadena MesurarAra(bool nomesAutomatitzat)
        {
            double pantans = 0;
            if (Llista != null)
            {
                int maxim = Mathf.Min(Llista.IndexMaximAccessible(), Llista.Quantitat - 1);
                for (int i = 0; i <= maxim; i++)
                {
                    Panta p = Llista.Obtenir(i);
                    if (p == null || !p.EstaComprat) continue;
                    if (nomesAutomatitzat && !p.EstaAutomatitzada) continue;
                    pantans += p.ProduccioReal;
                }
            }

            double cabalTren = Tren != null && (!nomesAutomatitzat || Tren.EstaAutomatitzada) ? Tren.CabalReal : 0;
            // Amb la cuina, el restaurant no és un tram: els diners són pantans → tren.
            double cabalTenda = Funcionalitats.Comandes ? double.PositiveInfinity
                : Tenda != null && (!nomesAutomatitzat || Tenda.EstaAutomatitzada) ? Tenda.CabalReal : 0;
            return new MesuresDeLaCadena(pantans, cabalTren, cabalTenda);
        }

        // Només la producció automàtica: el coll d'ampolla del que va sol, entre deu.
        // Amb el x2 permanent de la botiga, si el tens.
        // L'idle depèn de les granotes que fan diners: les que cacen una mosca
        // no en fan (fora, cadascuna caça com a molt una mosca, GestorDeLaCuina).
        // La recompensa de les comandes no: va amb IngresDeReferencia.
        public double IngresIdlePerSegon() =>
            Mesures(nomesAutomatitzat: true).Idle * (GestorDeBotiga.Instancia != null ? GestorDeBotiga.Instancia.FactorPermanent : 1) *
            FactorDelPais;

        // El que guanya la cadena per segon com si tots els pantans fessin
        // diners: amb això es paguen les comandes (no baixa per caçar ingredients).
        public double IngresDeReferencia()
        {
            Panta.MesurantSenseControl = true;
            try
            {
                return Mesures(senseHabilitats: true).CollDAmpolla *
                       (GestorDeBotiga.Instancia != null ? GestorDeBotiga.Instancia.FactorPermanent : 1) * FactorDelPais;
            }
            finally { Panta.MesurantSenseControl = false; }
        }

        // Les granotes que treballen al territori on ets (les dels pantans comprats).
        public int GranotesDelTerritori
        {
            get
            {
                if (Llista == null) return 0;
                int n = 0;
                for (int i = 0; i < Llista.Quantitat; i++)
                {
                    Panta p = Llista.Obtenir(i);
                    if (p != null && p.EstaComprat) n += p.GranotesActives;
                }
                return n;
            }
        }

        // El que fa una granota per segon a tot diners: la unitat de les
        // recompenses de les comandes (una mosca costa la feina d'una granota).
        public double IngresDUnaGranota() => IngresDeReferencia() / System.Math.Max(1, GranotesDelTerritori);

        // Algun pantà comprat té una granota lliure per caçar (la cuina s'obre).
        public bool HiHaGranotaPerCacar
        {
            get
            {
                if (Llista == null) return false;
                for (int i = 0; i < Llista.Quantitat; i++)
                {
                    Panta p = Llista.Obtenir(i);
                    if (p != null && p.TeGranotaPerCacar) return true;
                }
                return false;
            }
        }

        // La segona barrera del territori ja és oberta (el mapa es fa rellevant).
        public bool SegonaBarreraOberta =>
            Llista != null && Llista.QuantitatDeBarreres > 1 && Llista.ObtenirBarrera(1) != null && Llista.ObtenirBarrera(1).EstaOberta;

        // El tram on és el jugador al territori: el del darrer pantà comprat.
        public int TramActual
        {
            get
            {
                if (Llista == null) return 0;
                int darrer = -1;
                for (int i = 0; i < Llista.Quantitat; i++) if (Llista.Obtenir(i) != null && Llista.Obtenir(i).EstaComprat) darrer = i;
                return darrer < 0 ? 0 : Llista.TramDelPanta(darrer);
            }
        }

        // Els pantans comprats del territori on ets.
        public int PantansComprats
        {
            get
            {
                if (Llista == null) return 0;
                int n = 0;
                for (int i = 0; i < Llista.Quantitat; i++) if (Llista.Obtenir(i) != null && Llista.Obtenir(i).EstaComprat) n++;
                return n;
            }
        }

        // Ingredients per segon dels pantans que van sols (per al temps fora).

        private double FactorOffline => (GestorDeBotiga.Instancia != null && GestorDeBotiga.Instancia.OfflineX2 ? 2 : 1) *
                                        Recerca.Factor(TipusDEfecteDeRecerca.IngressosOffline, Pais);

        // Per provar: com si haguessis tancat el joc fa 'segons' segons.
        public void SimularTempsFora(double segons)
        {
            if (segons <= 0 || !PartidaCarregada) return;
            AplicarProgresOffline(Rellotge.Ara.AddSeconds(-segons));
            SaveGameData();
        }

        // Idle × temps fora, amb el tope d'hores. No es dona: queda pendent
        // fins que el jugador l'accepta al panell. Una absència curta es dona
        // directament, sense panell.
        private void AplicarProgresOffline(DateTime desDe)
        {
            if (_pais == null) return;
            double segons = (Rellotge.Ara - desDe).TotalSeconds;
            if (segons <= 1) return;

            RecompensaOffline r = RecompensaOffline.Calcular(segons, horesMaximesOffline * 3600.0, IngresIdlePerSegon() * FactorOffline);
            if (!r.HiHaRecompensa) return;

            Debug.Log($"GameManager: offline {FormatadorDeNombres.Temps(r.segonsComptats)} × " +
                      $"{FormatadorDeNombres.Ritme(r.PerSegon)} = {FormatadorDeNombres.Doblers(r.doblers)}");

            if (segons < segonsMinimsPerAvisar && !_offlinePendent.HiHaRecompensa)
            {
                if (CurrencyManager.Instancia != null) CurrencyManager.Instancia.AfegirDoblers(r.doblers);
                return;
            }

            _offlinePendent = _offlinePendent.Sumar(r);
            EnProgresOffline?.Invoke(_offlinePendent);
        }

        // ---------------------------------------------------------------
        // Guanys dels països des del mapa
        // ---------------------------------------------------------------

        // El que un país ha guanyat des de l'últim cop que s'hi va guardar:
        // el pendent de l'offline més el seu idle (guardat en sortir-ne) pel
        // temps que fa, amb el mateix tope que l'offline. En la seva moneda.
        public double GuanysPendents(int z)
        {
            if (_dades == null || !_dades.TeZona(z)) return 0;
            // El país que està obert produeix de debò: no hi ha res pendent.
            if (z == zona && _pais != null) return 0;

            ZonaGuardada d = _dades.zones[z];
            double total = d.offlinePendent.doblers;
            if (d.marcaDeTempsUtc != 0 && d.idlePerSegon > 0)
            {
                double segons = (Rellotge.Ara - DateTime.FromBinary(d.marcaDeTempsUtc)).TotalSeconds;
                total += RecompensaOffline.Calcular(segons, horesMaximesOffline * 3600.0, d.idlePerSegon * FactorOffline).doblers;
            }
            return total;
        }

        // El que guanya per segon una zona mentre no hi ets (0 si no se sap).
        public double GuanysPerSegon(int z) =>
            _dades != null && _dades.TeZona(z) ? _dades.zones[z].idlePerSegon * FactorOffline : 0;

        // Si algun territori obert ha guanyat prou per valer la pena anar-ho a
        // recollir: almenys aquesta fracció del que té el seu país (el punt
        // vermell del botó del mapa).
        public bool HiHaGuanysPerRecollir(double fraccioDeLaCartera)
        {
            if (_dades?.zones == null) return false;
            for (int z = 0; z < _dades.zones.Length; z++)
            {
                if (!_dades.TeZona(z) || !EsObert(z)) continue;
                double guanys = GuanysPendents(z);
                if (guanys > 0 && guanys >= DoblersDelPais(Territoris.PaisDe(z)) * fraccioDeLaCartera) return true;
            }
            return false;
        }

        // Ho passa a la cartera d'aquell país i torna a comptar des d'ara.
        // Torna el que s'ha recollit.
        public double RecollirDeLaZona(int z)
        {
            double guanys = GuanysPendents(z);
            if (guanys <= 0) return 0;

            ZonaGuardada d = _dades.zones[z];
            AfegirDoblersAlPais(Territoris.PaisDe(z), guanys);
            d.offlinePendent = default;
            d.marcaDeTempsUtc = Rellotge.Ara.ToBinary();

            SaveGameData();
            return guanys;
        }

        // La moneda és del país: la d'una zona és la del seu país.
        public double DoblersDeLaZona(int z) => DoblersDelPais(Territoris.PaisDe(z));

        public double DoblersDelPais(int pais)
        {
            if (pais == _paisDeLaMoneda && CurrencyManager.Instancia != null) return CurrencyManager.Instancia.doblersActuals;
            return _dades != null ? _dades.Cartera(pais) : 0;
        }

        public void AfegirDoblersAlPais(int pais, double quantitat)
        {
            if (quantitat == 0 || pais < 0) return;
            if (pais == _paisDeLaMoneda && CurrencyManager.Instancia != null) CurrencyManager.Instancia.AfegirDoblers(quantitat);
            else if (_dades != null) _dades.PosarCartera(pais, _dades.Cartera(pais) + quantitat);
        }

        // Pagar amb la moneda d'un país, encara que no hi siguis (millorar lluitadors).
        public bool GastarDoblersDelPais(int pais, double quantitat)
        {
            if (quantitat <= 0) return true;
            if (pais == _paisDeLaMoneda && CurrencyManager.Instancia != null) return CurrencyManager.Instancia.GastarDoblers(quantitat);
            if (_dades == null || _dades.Cartera(pais) < quantitat) return false;
            _dades.PosarCartera(pais, _dades.Cartera(pais) - quantitat);
            return true;
        }

        private void PosarDoblersDelPais(int pais, double doblers)
        {
            if (pais == _paisDeLaMoneda && CurrencyManager.Instancia != null) CurrencyManager.Instancia.EstablirDoblers(doblers);
            else if (_dades != null) _dades.PosarCartera(pais, doblers);
        }

        // ---------------------------------------------------------------
        // Carregar i desar
        // ---------------------------------------------------------------

        private void OnApplicationQuit()
        {
            SaveGameData();
        }

        // Els globals, un sol cop per sessió (o després de reiniciar).
        private void CarregarGlobals()
        {
            if (_globalsCarregats) return;
            _globalsCarregats = true;

            if (_dades == null)
            {
                _dades = new DadesDePartida();
                IniciarPartidaNova();
                return;
            }

            MigrarAPaisos();
            MigracioDePartida.PassarDoblersAlsPaisos(_dades);
            if (!EsObert(zona)) zona = 0;

            if (CurrencyManager.Instancia != null)
                CurrencyManager.Instancia.EstablirGemes(_dades.gemes);
            PasDeLaGuia = _dades.pasDeLaGuia;
            GuiaDeLaCuinaFeta = _dades.guiaDeLaCuinaFeta;
            AutoRecollir = _dades.autoRecollir;
            GuiaDelPaFeta = _dades.guiaDelPaFeta;
            PrimerClientVist = _dades.primerClientVist;
            GuiaDelAutoRecollirFeta = _dades.guiaDelAutoRecollirFeta;
            BotonsDelHUD = _dades.botonsDelHUD;
            if (GestorDeBotiga.Instancia != null)
            {
                double fora = _dades.marcaDeTempsUtc != 0
                    ? (Rellotge.Ara - DateTime.FromBinary(_dades.marcaDeTempsUtc)).TotalSeconds : 0;
                GestorDeBotiga.Instancia.Carregar(_dades.botiga, fora);
            }
            // La recerca abans que l'arena: posar-la al dia pot donar punts.
            if (GestorDeRecerca.Instancia != null) GestorDeRecerca.Instancia.Carregar(_dades.recerca);
            if (GestorDeLArena.Instancia != null) GestorDeLArena.Instancia.Carregar(_dades.arena);

            // Els doblers del país on ets ja des del principi: el mapa (comprar
            // el país següent) els fa servir encara que no hi entris.
            CarregarLaMonedaDelPais();

            Debug.Log($"GameManager: partida carregada (zona {zona})");
        }

        // La zona d'aquesta escena. Si encara no s'hi ha jugat mai, comença
        // de zero encara que la partida en tingui d'altres.
        private void CarregarZona()
        {
            _marcaCarregada = DateTime.MinValue;
            _offlinePendent = default;

            if (!_dades.TeZona(zona))
            {
                IniciarZonaNova();
                return;
            }

            ZonaGuardada z = _dades.zones[zona];
            AplicarZona(z);

            // La cuina del territori, amb el que s'hi ha caçat mentre no hi eres.
            double fora = z.marcaDeTempsUtc != 0 ? (Rellotge.Ara - DateTime.FromBinary(z.marcaDeTempsUtc)).TotalSeconds : 0;
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.Carregar(z.cuina, Territori, fora);

            // Els doblers són del país; el que quedava per cobrar i el rellotge, del territori.
            CarregarLaMonedaDelPais();
            _offlinePendent = z.offlinePendent;

            // Només hi ha offline a donar si la zona ja existia: compta tant el
            // temps amb el joc tancat com el que has estat en un altre país o al mapa.
            if (z.marcaDeTempsUtc != 0)
                _marcaCarregada = DateTime.FromBinary(z.marcaDeTempsUtc);
        }

        private void AplicarZona(ZonaGuardada z)
        {
            if (Llista != null)
            {
                // Les barreres primer: decideixen quins pantans es poden
                // comprar, i ActualitzarEstats() ho llegeix després.
                Llista.AplicarBarreres(z.barreres);
                Llista.AplicarNivells(z.nivellsDePanta);
                Llista.AplicarCapses(z.capsesDePanta);
            }

            if (Tren != null)
            {
                Tren.AplicarNivell(z.nivellDeTren);
                Tren.AplicarCarrega(z.carregaDeTren);
            }

            if (Estacio != null) Estacio.AplicarDoblers(z.doblersALEstacio);

            // Abans que res que en depengui: les assignacions decideixen
            // quins trams van sols.
            if (GestorDEncarregats.Instancia != null)
                GestorDEncarregats.Instancia.Carregar(z.encarregats, z.encarregatsCompratsPerTipus);

            if (Tenda != null) Tenda.AplicarNivell(z.nivellDeTenda);

            // El que la granota duia a mitja entrega es cobra directament.
            if (z.carregaDelTransportista > 0 && CurrencyManager.Instancia != null)
                CurrencyManager.Instancia.AfegirDoblers(z.carregaDelTransportista);
        }

        // La cartera del país on ets passa al CurrencyManager (la del país
        // d'abans ja s'ha desat amb SaveGameData).
        private void CarregarLaMonedaDelPais()
        {
            if (_dades == null || CurrencyManager.Instancia == null) return;
            if (_paisDeLaMoneda >= 0 && _paisDeLaMoneda != Pais)
                _dades.PosarCartera(_paisDeLaMoneda, CurrencyManager.Instancia.doblersActuals);
            CurrencyManager.Instancia.EstablirDoblers(_dades.Cartera(Pais));
            _paisDeLaMoneda = Pais;
        }

        // Globals d'una partida que comença de zero.
        private void IniciarPartidaNova()
        {
            if (CurrencyManager.Instancia != null)
                CurrencyManager.Instancia.EstablirGemes(0);
            _dades.paisosDesbloquejats = 1;
            _dades.PosarTerritorisOberts(0, 1);
            _dades.PosarCartera(0, doblersInicials);
            zona = 0;
            CarregarLaMonedaDelPais();
            PasDeLaGuia = 0;
            GuiaDeLaCuinaFeta = false;
            AutoRecollir = false;
            GuiaDelPaFeta = false;
            PrimerClientVist = false;
            GuiaDelAutoRecollirFeta = false;
            BotonsDelHUD = 0;
            if (GestorDeBotiga.Instancia != null) GestorDeBotiga.Instancia.Carregar(null, 0);
            if (GestorDeRecerca.Instancia != null) GestorDeRecerca.Instancia.Carregar(null);
            if (GestorDeLArena.Instancia != null) GestorDeLArena.Instancia.Carregar(null);
            Debug.Log("GameManager: partida nova");
        }

        // Una zona nova no pot dependre de com estigui el prefab: si el pantà
        // té nivell 1 a l'inspector, naixerien tots comprats. Ho posem a zero
        // aquí i el prefab deixa d'importar.
        private void IniciarZonaNova()
        {
            // La moneda és la del país (un territori nou no la toca); com a
            // mínim, el que costa el primer pantà.
            CarregarLaMonedaDelPais();
            if (CurrencyManager.Instancia != null && CurrencyManager.Instancia.doblersActuals < doblersInicials)
                CurrencyManager.Instancia.EstablirDoblers(doblersInicials);
            _offlinePendent = default;

            if (Llista != null)
                Llista.AplicarNivells(new int[Llista.Quantitat]);
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.Carregar(null, Territori, 0);
        }

        public void SaveGameData()
        {
            if (_dades == null || !_globalsCarregats) return;

            DateTime ara = Rellotge.Ara;
            _dades.versio = DadesDePartida.VersioActual;
            _dades.marcaDeTempsUtc = ara.ToBinary();
            _dades.gemes = CurrencyManager.Instancia != null ? CurrencyManager.Instancia.gemesActuals : 0;
            _dades.pasDeLaGuia = PasDeLaGuia;
            _dades.guiaDeLaCuinaFeta = GuiaDeLaCuinaFeta;
            _dades.autoRecollir = AutoRecollir;
            _dades.guiaDelPaFeta = GuiaDelPaFeta;
            _dades.primerClientVist = PrimerClientVist;
            _dades.guiaDelAutoRecollirFeta = GuiaDelAutoRecollirFeta;
            _dades.botonsDelHUD = BotonsDelHUD;
            _dades.zonaActual = zona;
            if (GestorDeBotiga.Instancia != null) _dades.botiga = GestorDeBotiga.Instancia.Guardar();
            if (GestorDeRecerca.Instancia != null) _dades.recerca = GestorDeRecerca.Instancia.Guardar();
            if (GestorDeLArena.Instancia != null) _dades.arena = GestorDeLArena.Instancia.Guardar();

            // Els doblers del país on ets, també des del mapa (s'hi pot comprar
            // el país següent o recollir-hi guanys).
            if (_paisDeLaMoneda >= 0 && CurrencyManager.Instancia != null)
                _dades.PosarCartera(_paisDeLaMoneda, CurrencyManager.Instancia.doblersActuals);

            // La resta de la zona només amb el país carregat. Al mapa no es toca
            // la marca de temps: el temps al mapa es cobra com a offline.
            if (PartidaCarregada && _pais != null)
            {
                ZonaGuardada z = _dades.Zona(zona);
                z.doblers = 0;
                z.marcaDeTempsUtc = _dades.marcaDeTempsUtc;
                z.offlinePendent = _offlinePendent;
                z.idlePerSegon = IngresIdlePerSegon();
                z.nivellsDePanta = Llista.ObtenirNivells();
                z.preuDelDarrerPanta = Llista.PreuDelDarrerPanta;
                z.capsesDePanta = Llista.ObtenirCapses();
                z.barreres = Llista.ObtenirBarreres();
                z.nivellDeTren = Tren != null ? Tren.Nivell : 1;
                z.carregaDeTren = Tren != null ? Tren.CarregaActual : 0;
                z.doblersALEstacio = Estacio != null ? Estacio.DoblersEmmagatzemats : 0;
                z.nivellDeTenda = Tenda != null ? Tenda.Nivell : 1;
                z.carregaDelTransportista = 0;
                if (GestorDeLaCuina.Instancia != null)
                {
                    z.cuina = GestorDeLaCuina.Instancia.Guardar();
                }
                z.encarregats = GestorDEncarregats.Instancia != null ? GestorDEncarregats.Instancia.Guardar() : null;
                z.encarregatsCompratsPerTipus = GestorDEncarregats.Instancia != null
                    ? GestorDEncarregats.Instancia.GuardarComprats() : null;
            }

            ServeiDeGuardat.Guardar(_dades);
        }

        // ---------------------------------------------------------------
        // Països i escenes
        // ---------------------------------------------------------------

        public int PaisosDesbloquejats => _dades != null ? Mathf.Max(1, _dades.paisosDesbloquejats) : 1;

        public void DesbloquejarSeguentPais()
        {
            if (_dades == null) return;
            int nou = PaisosDesbloquejats;
            _dades.paisosDesbloquejats = nou + 1;
            // El país nou comença amb el primer territori i el que costa el primer pantà.
            _dades.PosarTerritorisOberts(nou, 1);
            if (_dades.Cartera(nou) < doblersInicials) _dades.PosarCartera(nou, doblersInicials);
            SaveGameData();
        }

        public int TerritorisOberts(int pais) => _dades != null && pais >= 0 && pais < PaisosDesbloquejats ? _dades.TerritorisOberts(pais) : 0;

        // Si es pot jugar una zona: el seu país i el seu territori són oberts.
        public bool EsObert(int z)
        {
            int pais = Territoris.PaisDe(z), t = Territoris.TerritoriDe(z);
            return pais >= 0 && pais < PaisosDesbloquejats && t >= 0 && t < TerritorisOberts(pais);
        }

        // S'ha comprat (al mapa) el territori següent d'un país.
        public event Action<int> EnTerritoriObert;

        // Obre el territori t del país p si és el següent (els territoris es compren en ordre).
        public bool ObrirTerritori(int p, int t)
        {
            if (_dades == null || p < 0 || p >= PaisosDesbloquejats) return false;
            PaisSO pais = GestorDePaisos.Instancia != null ? GestorDePaisos.Instancia.PaisDeIndex(p) : null;
            int maxim = pais != null ? pais.territoris : 1;
            if (t >= maxim || t != _dades.TerritorisOberts(p)) return false;
            _dades.PosarTerritorisOberts(p, t + 1);
            SaveGameData();
            EnTerritoriObert?.Invoke(Territoris.Zona(p, t));
            if (GestorDePaisos.Instancia != null) GestorDePaisos.Instancia.AvisarCanvi();
            return true;
        }

        // Desa el país i obre l'escena del mapa.
        public void AnarAlMapa()
        {
            SaveGameData();
            DeixarElPais();
            CarregarEscena(escenaDelMapa);
        }

        // Del mapa al país on eres.
        public void TornarAlPais() => CarregarEscena(escenaDelPais);

        // Desa aquest país i obre l'escena del país amb l'altre. En tornar-hi
        // més tard, el temps que hi has faltat es cobra com a offline.
        public void CanviarDeZona(int n)
        {
            if (!EsObert(n)) return;
            if (n == zona && _pais != null) return;
            SaveGameData();
            DeixarElPais();
            zona = n;
            _dades.zonaActual = n;
            ServeiDeGuardat.Guardar(_dades);
            CarregarEscena(escenaDelPais);
        }

        // ---------------------------------------------------------------
        // Prestigi
        // ---------------------------------------------------------------

        private static PrestigiConfigSO Prestigi => PrestigiConfigSO.Actual;

        public int MaximDEstrelles => Prestigi != null ? Prestigi.Maxim : 0;

        public int Estrelles(int z) => _dades != null && _dades.TeZona(z) ? _dades.zones[z].estrelles : 0;

        // Del país on ets: el que multiplica el que guanya i el que multiplica els preus.
        public double FactorDePrestigi => Prestigi != null ? Prestigi.FactorDIngressos(Estrelles(zona)) : 1;
        // El prestigi i la recerca d'ingressos: el que multiplica tot el que guanya el país.
        // I el del territori: cada un produeix més que l'anterior del mateix país.
        public double FactorDelPais => FactorDePrestigi * Recerca.Factor(TipusDEfecteDeRecerca.Ingressos, Pais) * FactorDelTerritori;

        public double FactorDelTerritori
        {
            get
            {
                PaisSO pais = GestorDePaisos.Instancia != null ? GestorDePaisos.Instancia.PaisActual : null;
                return pais != null ? pais.FactorDelTerritori(Territori) : 1;
            }
        }
        public double FactorDeDificultat => Prestigi != null ? Prestigi.FactorDeCost(Estrelles(zona)) : 1;

        // 0 = no se'n pot fer (al màxim, sense configurar o sense haver-hi
        // jugat prou per saber el preu de l'últim pantà).
        public double PreuDelPrestigi(int z)
        {
            if (Prestigi == null || !_dades.TeZona(z)) return 0;
            EstrellaDePrestigi e = Prestigi.Estrella(Estrelles(z) + 1);
            if (e == null) return 0;
            return _dades.zones[z].preuDelDarrerPanta * e.preuEnDarrersPantans;
        }

        // El que té per pagar-lo: la seva cartera i el que ha guanyat i no ha recollit.
        public double DoblersPerAlPrestigi(int z) => DoblersDeLaZona(z) + GuanysPendents(z);

        public bool PucFerPrestigi(int z)
        {
            double preu = PreuDelPrestigi(z);
            return preu > 0 && DoblersPerAlPrestigi(z) >= preu;
        }

        // Reinicia el país z com Idle Miner: pantans, tren, restaurant,
        // barreres i encarregats tornen a l'inici; els doblers que sobren es
        // queden. Es fa des de l'escena del prestigi, amb cap país carregat.
        public bool FerPrestigi(int z)
        {
            if (_pais != null || !PucFerPrestigi(z)) return false;
            double preu = PreuDelPrestigi(z);
            RecollirDeLaZona(z);

            ZonaGuardada vella = _dades.zones[z];
            int estrelles = vella.estrelles + 1;
            double costAbans = Prestigi.FactorDeCost(vella.estrelles);
            double costAra = Prestigi.FactorDeCost(estrelles);
            int pantans = vella.nivellsDePanta.Length;

            int pais = Territoris.PaisDe(z);
            double queden = DoblersDelPais(pais) - preu;
            // Que sempre es pugui tornar a comprar el primer pantà.
            queden = Math.Max(queden, doblersInicials * costAra);

            _dades.zones[z] = new ZonaGuardada
            {
                nivellsDePanta = new int[pantans],
                capsesDePanta = new double[pantans],
                marcaDeTempsUtc = Rellotge.Ara.ToBinary(),
                estrelles = estrelles,
                // Fins que s'hi torni a entrar: el mateix pantà amb la dificultat nova.
                preuDelDarrerPanta = vella.preuDelDarrerPanta / costAbans * costAra,
            };
            PosarDoblersDelPais(pais, queden);

            int gemes = Prestigi.Estrella(estrelles).gemes;
            if (gemes > 0 && CurrencyManager.Instancia != null) CurrencyManager.Instancia.AfegirGemes(gemes);

            SaveGameData();
            Debug.Log($"GameManager: prestigi de la zona {z} → {estrelles} estrelles");
            return true;
        }

        private string _escenaDAbans;

        // Des del mapa o del país: les escenes que s'obren "per sobre" (prestigi,
        // recerca, arena). La X torna d'on venies.
        public void AnarAEscena(string nom)
        {
            string activa = SceneManager.GetActiveScene().name;
            // D'una d'aquestes a una altra, es torna on eres abans de la primera.
            if (activa != escenaDelPrestigi && activa != escenaDeLaRecerca && activa != escenaDeLArena)
                _escenaDAbans = activa;
            SaveGameData();
            DeixarElPais();
            CarregarEscena(nom);
        }

        public void TornarDeLEscena() =>
            CarregarEscena(string.IsNullOrEmpty(_escenaDAbans) ? escenaDelMapa : _escenaDAbans);

        public void AnarAlPrestigi() => AnarAEscena(escenaDelPrestigi);
        public void AnarALaRecerca() { if (Funcionalitats.ArenaIRecerca) AnarAEscena(escenaDeLaRecerca); }
        public void AnarALArena() { if (Funcionalitats.ArenaIRecerca) AnarAEscena(escenaDeLArena); }
        public void SortirDelPrestigi() => TornarDeLEscena();

        private void MigrarAPaisos() => MigracioDePartida.PassarAPaisos(_dades);

        // Carrega una partida que ve de fora (la del núvol, en entrar amb un compte
        // en un altre mòbil): substitueix la d'aquí i torna a obrir el país.
        public bool CarregarPartidaDeFora(string json)
        {
            if (!ServeiDeGuardat.GuardarText(json)) return false;
            Analitica.Registrar("compte", ("accio", "carregar_del_nuvol"));
            DeixarElPais();
            _dades = ServeiDeGuardat.Carregar();
            _globalsCarregats = false;
            _paisDeLaMoneda = -1;
            zona = _dades != null && EsObert(_dades.zonaActual) ? _dades.zonaActual : 0;
            CarregarGlobals();
            CarregarEscena(escenaDelPais);
            return true;
        }

        // Esborra la partida i torna a començar al primer país.
        public void ReiniciarPartida()
        {
            ServeiDeGuardat.Esborrar();
            DeixarElPais();
            _dades = null;
            _globalsCarregats = false;
            _paisDeLaMoneda = -1;
            zona = 0;
            CarregarGlobals();
            CarregarEscena(escenaDelPais);
        }

        // Fins que l'escena vella es descarrega (al final del frame) els seus
        // objectes encara existeixen: que cap desat no hi llegeixi res.
        private void DeixarElPais()
        {
            _pais = null;
            PartidaCarregada = false;
            _marcaCarregada = DateTime.MinValue;
        }

        private static void CarregarEscena(string nom)
        {
            if (Application.CanStreamedLevelBeLoaded(nom))
            {
                SceneManager.LoadScene(nom);
                return;
            }
#if UNITY_EDITOR
            // A l'editor, encara que no sigui a la llista d'escenes del build.
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets($"{nom} t:Scene"))
            {
                string ruta = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(ruta) != nom) continue;
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(ruta, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            Debug.LogError($"GameManager: l'escena {nom} no existeix o no és a la llista d'escenes del build");
        }
    }
}
