using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace IdleFrogs.Game
{
    // El compte del jugador a Supabase, sense SDK: només crides web.
    //
    //  · En obrir el joc, un compte anònim (sense demanar res). La sessió es
    //    recorda al mòbil i es renova sola.
    //  · Vincular-lo amb Apple o Google (per no perdre la partida). A l'iPhone,
    //    Apple amb la finestra del sistema (dona un id_token); la resta, una
    //    web dins del joc (o el navegador) i l'enllaç de tornada
    //    (idlefrogs://auth) porta el codi que es canvia per la sessió (PKCE).
    //  · Entrar amb Apple o Google en un altre mòbil: el mateix, i després
    //    s'ofereix carregar la partida del núvol.
    //  · Tancar la sessió (la partida queda al compte) i eliminar el compte
    //    (Apple ho exigeix): en tots dos casos, aquest mòbil torna a començar.
    //  · La partida es puja al núvol en desar (com a molt cada minut) i en
    //    sortir del joc.
    //
    // Sense configurar (Resources/Servidor buit) no fa res.
    public class ClientDelServidor : MonoBehaviour
    {
        public static ClientDelServidor Instancia { get; private set; }

        public enum Proveidor { Apple, Google }

        // El que la plataforma sap fer sense sortir del joc (Platform/IniciNatiu).
        public interface IIniciNatiu
        {
            // Sign in with Apple del sistema (iPhone).
            bool AppleNatiu { get; }
            // enAcabar(idToken, error); error "cancel" si el jugador l'ha tancat.
            void EntrarAmbApple(string nonceAmbHash, Action<string, string> enAcabar);
            // Obre la web d'entrar. true: tornarà l'adreça de tornada a enAcabar
            // (iPhone); false: tornarà per l'enllaç idlefrogs:// (Android).
            bool ObrirWeb(string url, string esquema, Action<string, string> enAcabar);
        }

        public static IIniciNatiu Natiu { get; set; }

        // Quan canvia l'estat del compte (sessió, vinculat...): el panell es repinta.
        public static event Action EnCanvi;
        // Missatges per al jugador (errors i avisos), ja traduïts.
        public static event Action<string> EnMissatge;
        // Has entrat amb un compte que té una partida al núvol: el jugador tria
        // (CarregarLaPartidaDelNuvol o QuedarseLaDAqui).
        public static event Action<string> EnPartidaAlNuvol;

        public bool TeSessio => _sessio != null && !string.IsNullOrEmpty(_sessio.access_token);
        // Va entrar en un compte amb partida i encara no ha triat quina es queda.
        public bool DecisioPendent => PlayerPrefs.GetInt(ClauDeDecisioPendent, 0) == 1;
        public bool EsAnonim => _sessio?.user == null || _sessio.user.is_anonymous;
        public string IdDelJugador => _sessio?.user?.id;
        public bool Ocupat { get; private set; }
        // Ha acabat d'arrencar (amb sessió, o sense connexió): la pantalla de càrrega l'espera.
        public bool Preparat { get; private set; }
        // La partida s'ha obert en un altre dispositiu: aquí ja no es desa al núvol.
        public bool Expulsat { get; private set; }
        public static event Action EnExpulsat;

        public bool EstaVinculatAmb(Proveidor p)
        {
            if (_sessio?.user?.identities == null) return false;
            string nom = NomDe(p);
            foreach (Identitat i in _sessio.user.identities) if (i != null && i.provider == nom) return true;
            return false;
        }

        private ConfiguracioDelServidor _config;
        private Sessio _sessio;
        private double _caducaA;                 // segons Unix
        private string _verificador;             // PKCE pendent
        private bool _entrant;                   // entrar (true) o vincular (false)
        private bool _esperantNavegador;         // s'ha obert fora i torna per l'enllaç
        // Entrant en un compte que té partida: fins que el jugador no tria si la
        // carrega, la d'aquest mòbil no s'hi puja (la xafaria).
        private bool _pujadesAturades;
        private float _properaPujada;
        private bool _pujadaPendent;

        private const string ClauDelRefresc = "IdleFrogs.Servidor.Refresc";
        // El verificador i què es feia, per si el sistema tanca el joc mentre és al navegador.
        private const string ClauDelVerificador = "IdleFrogs.Servidor.Verificador";
        private const string ClauDEntrar = "IdleFrogs.Servidor.Entrant";
        // S'ha entrat en un compte amb partida i el jugador encara no ha triat (ha tancat el joc).
        private const string ClauDeDecisioPendent = "IdleFrogs.Servidor.DecisioPendent";
        // La sessió d'abans d'entrar amb Apple o Google: cancel·lar hi torna.
        private const string ClauDelRefrescAnterior = "IdleFrogs.Servidor.RefrescAnterior";
        // Expulsat per un altre dispositiu: en tornar-hi, mana la partida del núvol.
        public const string ClauDePreferirElNuvol = "IdleFrogs.Servidor.PreferirElNuvol";

        // Un sol dispositiu per compte: cada obertura reclama la partida (taula
        // sessions_actives) i cada 20 s (i en tornar al joc) mira que encara sigui seva.
        private const float SegonsEntreBatecs = 20f;
        private float _properBatec = float.MaxValue;
        private bool _comprovantDispositiu;

        // ---------------------------------------------------------------
        // Arrencada
        // ---------------------------------------------------------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Arrencar()
        {
            // Fins que no s'accepta l'avís de privacitat, res: ni compte ni dades.
            if (Privacitat.Acceptada) Crear();
            else Privacitat.EnAcceptar += Crear;
        }

        private static void Crear()
        {
            Privacitat.EnAcceptar -= Crear;
            ConfiguracioDelServidor c = ConfiguracioDelServidor.Actual;
            if (c == null || !c.EstaConfigurat || Instancia != null) return;
            var go = new GameObject("ClientDelServidor");
            DontDestroyOnLoad(go);
            go.AddComponent<ClientDelServidor>()._config = c;
        }

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            Application.deepLinkActivated += EnllacDeTornada;
            ServeiDeGuardat.EnGuardar += EnDesar;
            Application.logMessageReceived += EnLog;
        }

        private void OnDestroy()
        {
            if (Instancia != this) return;
            Instancia = null;
            Application.deepLinkActivated -= EnllacDeTornada;
            ServeiDeGuardat.EnGuardar -= EnDesar;
            Application.logMessageReceived -= EnLog;
        }

        // Els errors del joc, a l'analítica (els del servidor mateix, no: farien voltes).
        private static void EnLog(string missatge, string pila, LogType tipus)
        {
            if (tipus != LogType.Exception && tipus != LogType.Error) return;
            if (missatge != null && missatge.StartsWith("Servidor")) return;
            Analitica.Error(missatge, pila);
        }

        private IEnumerator Start()
        {
            // El joc s'ha obert des de l'enllaç de tornada (iOS/Android el passen aquí).
            string obert = Application.absoluteURL;
            RegistrarLInici();
            string refresc = PlayerPrefs.GetString(ClauDelRefresc, "");
            if (!string.IsNullOrEmpty(refresc)) yield return Refrescar(refresc);
            if (!TeSessio) yield return EntrarAnonim();
            else if (PlayerPrefs.GetInt(ClauDeDecisioPendent, 0) == 1) yield return TornarAOferirLaPartida();
            yield return ReclamarElDispositiu();
            Preparat = true;
            if (!string.IsNullOrEmpty(obert) && obert.StartsWith(_config.esquema + "://")) EnllacDeTornada(obert);
        }

        private void Update()
        {
            if (_pujadaPendent && !_pujadesAturades && !Expulsat && Time.unscaledTime >= _properaPujada && !Ocupat) StartCoroutine(PujarPartida());
            if (!Expulsat && Time.unscaledTime >= _properBatec) StartCoroutine(ComprovarElDispositiu());
            if (Time.unscaledTime >= _properEnviament && !_enviant && TeSessio && Analitica.Pendents > 0)
                StartCoroutine(EnviarEsdeveniments());
        }

        // En sortir (o passar a segon pla), la partida al núvol i els esdeveniments.
        private float _pausaDes;
        private void OnApplicationPause(bool pausa)
        {
            if (pausa)
            {
                _pausaDes = Time.realtimeSinceStartup;
                Analitica.Registrar("sessio_pausa", ("segons_de_sessio", Math.Round(Time.realtimeSinceStartup, 1)));
                Analitica.Desar();
                if (TeSessio) { StartCoroutine(PujarPartida()); StartCoroutine(EnviarEsdeveniments()); }
            }
            else
            {
                if (_pausaDes > 0)
                    Analitica.Registrar("sessio_represa", ("segons_fora", Math.Round(Time.realtimeSinceStartup - _pausaDes, 1)));
                if (_esperantNavegador) StartCoroutine(TornatDelNavegador());
                // Potser mentrestant s'ha obert en un altre dispositiu.
                if (!Expulsat && _properBatec < float.MaxValue) StartCoroutine(ComprovarElDispositiu());
            }
        }

        // ---------------------------------------------------------------
        // Un sol dispositiu per compte (taula sessions_actives)
        // ---------------------------------------------------------------

        // Aquesta obertura del joc es queda la partida (la darrera guanya).
        public IEnumerator ReclamarElDispositiu()
        {
            if (!TeSessio) yield break;
            yield return TokenVigent();
            var fila = new FilaDeSessio
            {
                user_id = IdDelJugador,
                sessio = Analitica.Sessio,
                dispositiu = SystemInfo.deviceModel,
                actualitzat = Rellotge.Ara.ToString("o"),
            };
            bool fet = false;
            yield return Peticio("POST", "/rest/v1/sessions_actives?on_conflict=user_id", JsonUtility.ToJson(fila), true, (ok, text) =>
            {
                fet = ok;
                if (!ok) Debug.LogWarning("Servidor: no s'ha pogut reclamar el dispositiu: " + text);
            }, "resolution=merge-duplicates,return=minimal");
            if (!fet) yield break;
            Expulsat = false;
            _properBatec = Time.unscaledTime + SegonsEntreBatecs;
        }

        // Si una altra obertura del compte (un altre dispositiu) s'ha quedat la partida.
        private IEnumerator ComprovarElDispositiu()
        {
            _properBatec = Time.unscaledTime + SegonsEntreBatecs;
            if (_comprovantDispositiu || !TeSessio || Expulsat) yield break;
            _comprovantDispositiu = true;
            yield return TokenVigent();
            bool llegit = false;
            string sessio = null;
            yield return Peticio("GET", "/rest/v1/sessions_actives?select=sessio&user_id=eq." + IdDelJugador, null, true, (ok, text) =>
            {
                if (!ok) return;
                llegit = true;
                FilesDeSessio f = JsonUtility.FromJson<FilesDeSessio>("{\"files\":" + text + "}");
                if (f?.files != null && f.files.Length > 0) sessio = f.files[0].sessio;
            });
            _comprovantDispositiu = false;
            if (!llegit) yield break;
            if (sessio == null) { yield return ReclamarElDispositiu(); yield break; }
            if (sessio == Analitica.Sessio) yield break;
            Expulsat = true;
            _pujadaPendent = false;
            PlayerPrefs.SetInt(ClauDePreferirElNuvol, 1);
            PlayerPrefs.Save();
            Analitica.Registrar("sessio_expulsada");
            EnExpulsat?.Invoke();
        }

        // "Jugar aquí": aquest dispositiu torna a quedar-se la partida i carrega la del
        // núvol (la que ha jugat l'altre). enAcabar(false) si no s'ha pogut.
        public void RecuperarAqui(Action<bool> enAcabar)
        {
            if (!TeSessio) { enAcabar?.Invoke(false); return; }
            StartCoroutine(RecuperarAquiCo(enAcabar));
        }

        private IEnumerator RecuperarAquiCo(Action<bool> enAcabar)
        {
            yield return ReclamarElDispositiu();
            if (Expulsat) { enAcabar?.Invoke(false); yield break; }
            string partida = null;
            bool baixada = false;
            yield return BaixarPartida((h, b, json) => { baixada = b; partida = h ? json : null; });
            PlayerPrefs.DeleteKey(ClauDePreferirElNuvol);
            if (baixada && partida != null && GameManager.Instancia != null) GameManager.Instancia.CarregarPartidaDeFora(partida);
            enAcabar?.Invoke(baixada);
        }

        // ---------------------------------------------------------------
        // Per a la pantalla de càrrega
        // ---------------------------------------------------------------

        // La configuració del joc (taula configuracio: versio_minima, url_ios, url_android...).
        public IEnumerator LlegirConfiguracio(Action<Dictionary<string, string>> enAcabar)
        {
            var valors = new Dictionary<string, string>();
            yield return Peticio("GET", "/rest/v1/configuracio?select=clau,valor", null, false, (ok, text) =>
            {
                if (!ok) { Debug.LogWarning("Servidor: sense configuració: " + text); return; }
                FilesDeConfiguracio f = JsonUtility.FromJson<FilesDeConfiguracio>("{\"files\":" + text + "}");
                if (f?.files != null)
                    foreach (FilaDeConfiguracio c in f.files)
                        if (c != null && !string.IsNullOrEmpty(c.clau)) valors[c.clau] = c.valor;
            });
            enAcabar?.Invoke(valors);
        }

        // La partida del compte al núvol i quan es va desar (per triar la més nova).
        public IEnumerator PartidaDelNuvol(Action<string, DateTime> enAcabar)
        {
            if (!TeSessio) { enAcabar?.Invoke(null, DateTime.MinValue); yield break; }
            string dades = null;
            DateTime quan = DateTime.MinValue;
            yield return TokenVigent();
            yield return Peticio("GET", "/rest/v1/partides?select=dades,actualitzat&user_id=eq." + IdDelJugador, null, true, (ok, text) =>
            {
                if (!ok) return;
                Files f = JsonUtility.FromJson<Files>("{\"files\":" + text + "}");
                if (f?.files == null || f.files.Length == 0 || string.IsNullOrEmpty(f.files[0].dades)) return;
                dades = f.files[0].dades;
                if (DateTimeOffset.TryParse(f.files[0].actualitzat, System.Globalization.CultureInfo.InvariantCulture,
                                            System.Globalization.DateTimeStyles.AssumeUniversal, out DateTimeOffset d))
                    quan = d.UtcDateTime;
            });
            enAcabar?.Invoke(dades, quan);
        }

        // Ha tornat del navegador sense l'enllaç (l'ha tancat): els botons, actius un altre cop.
        private IEnumerator TornatDelNavegador()
        {
            yield return new WaitForSecondsRealtime(2f);
            if (!_esperantNavegador) yield break;
            _esperantNavegador = false;
            Ocupat = false;
            EnCanvi?.Invoke();
        }

        private void OnApplicationQuit()
        {
            Analitica.Registrar("sessio_pausa", ("segons_de_sessio", Math.Round(Time.realtimeSinceStartup, 1)), ("tancat", true));
            Analitica.Desar();
        }

        // ---------------------------------------------------------------
        // Analítica: els esdeveniments, en lots (cada 30 s i en sortir)
        // ---------------------------------------------------------------

        private const float SegonsEntreEnviaments = 30f;
        private const int MidaDelLot = 200;
        private float _properEnviament;
        private bool _enviant;

        private static void RegistrarLInici()
        {
            const string clau = "IdleFrogs.Analitica.JaHiHaJugat";
            bool primera = PlayerPrefs.GetInt(clau, 0) == 0;
            PlayerPrefs.SetInt(clau, 1);
            GameManager gm = GameManager.Instancia;
            Analitica.Registrar("sessio_inici",
                ("primera_vegada", primera),
                ("segons_fora", gm != null ? Math.Round(gm.RecompensaOfflinePendent.segonsFora) : 0),
                ("dispositiu", SystemInfo.deviceModel),
                ("so", SystemInfo.operatingSystem),
                ("idioma", Application.systemLanguage.ToString()));
        }

        private IEnumerator EnviarEsdeveniments()
        {
            if (_enviant || !TeSessio) yield break;
            _enviant = true;
            _properEnviament = Time.unscaledTime + SegonsEntreEnviaments;
            yield return TokenVigent();
            string lot = Analitica.Lot(MidaDelLot, out int quants);
            if (lot != null)
                yield return Peticio("POST", "/rest/v1/esdeveniments", lot, true, (ok, text) =>
                {
                    if (ok) Analitica.Enviats(quants);
                    else Debug.LogWarning("Servidor: no s'han pogut enviar els esdeveniments: " + text);
                }, "return=minimal");
            _enviant = false;
        }

        // ---------------------------------------------------------------
        // La sessió
        // ---------------------------------------------------------------

        private IEnumerator EntrarAnonim()
        {
            yield return Peticio("POST", "/auth/v1/signup", "{}", false, (ok, text) =>
            {
                if (ok) PosarSessio(text);
                else Debug.LogWarning("Servidor: no s'ha pogut crear el compte anònim: " + text);
            });
        }

        private IEnumerator Refrescar(string refresc)
        {
            string cos = "{\"refresh_token\":\"" + refresc + "\"}";
            yield return Peticio("POST", "/auth/v1/token?grant_type=refresh_token", cos, false, (ok, text) =>
            {
                if (ok) PosarSessio(text);
                else
                {
                    // Caducada o revocada: se'n fa una de nova (anònima).
                    Debug.LogWarning("Servidor: la sessió guardada no val: " + text);
                    PlayerPrefs.DeleteKey(ClauDelRefresc);
                }
            });
        }

        private IEnumerator TokenVigent()
        {
            if (_sessio == null) yield break;
            double ara = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (_caducaA - ara < 60 && !string.IsNullOrEmpty(_sessio.refresh_token)) yield return Refrescar(_sessio.refresh_token);
        }

        private void PosarSessio(string json)
        {
            Sessio s = JsonUtility.FromJson<Sessio>(json);
            if (s == null || string.IsNullOrEmpty(s.access_token)) return;
            _sessio = s;
            _caducaA = s.expires_at > 0 ? s.expires_at : DateTimeOffset.UtcNow.ToUnixTimeSeconds() + s.expires_in;
            PlayerPrefs.SetString(ClauDelRefresc, s.refresh_token ?? "");
            PlayerPrefs.Save();
            EnCanvi?.Invoke();
        }

        // ---------------------------------------------------------------
        // Apple i Google
        // ---------------------------------------------------------------

        // Vincula el compte d'ara (anònim) amb Apple o Google: la partida es queda.
        public void Vincular(Proveidor p)
        {
            if (Ocupat || !TeSessio) return;
            if (p == Proveidor.Apple && Natiu != null && Natiu.AppleNatiu) StartCoroutine(AppleNatiu(false));
            else StartCoroutine(VincularAmbLaWeb(p));
        }

        // Entrar amb Apple o Google (un sol botó): si el compte ja és d'aquesta partida, res;
        // si és nou, s'hi guarda la d'aquí (queda vinculada); si ja té partida, es pregunta
        // (EnPartidaAlNuvol): carregar-la, quedar-se la d'aquí, o cancel·lar (CancellarLEntrada).
        public void Entrar(Proveidor p)
        {
            if (Ocupat || EstaVinculatAmb(p)) return;
            PlayerPrefs.SetString(ClauDelRefrescAnterior, _sessio?.refresh_token ?? "");
            PlayerPrefs.Save();
            if (p == Proveidor.Apple && Natiu != null && Natiu.AppleNatiu) { StartCoroutine(AppleNatiu(true)); return; }
            Ocupat = true;
            EnCanvi?.Invoke();
            PrepararPkce(true);
            ObrirLaWeb(_config.url.TrimEnd('/') + "/auth/v1/authorize?provider=" + NomDe(p) +
                       "&redirect_to=" + Uri.EscapeDataString(_config.Tornada) +
                       "&code_challenge=" + Pkce.Repte(_verificador) + "&code_challenge_method=s256");
        }

        // Sign in with Apple del sistema: l'id_token es canvia per la sessió
        // (vincular: amb link_identity, sobre el compte d'ara).
        private IEnumerator AppleNatiu(bool entrant)
        {
            Ocupat = true;
            EnCanvi?.Invoke();
            string nonce = Pkce.Verificador();
            string token = null, error = null;
            bool fet = false;
            Natiu.EntrarAmbApple(Pkce.Sha256Hex(nonce), (t, e) => { token = t; error = e; fet = true; });
            while (!fet) yield return null;
            if (string.IsNullOrEmpty(token))
            {
                Ocupat = false;
                if (error != "cancel") { Avisar("compte.error", error); Analitica.Registrar("compte_error", ("fase", "apple"), ("detall", error ?? "")); }
                EnCanvi?.Invoke();
                yield break;
            }
            if (!entrant) yield return TokenVigent();
            string cos = "{\"provider\":\"apple\",\"id_token\":\"" + token + "\",\"nonce\":\"" + nonce + "\"" +
                         (entrant ? "" : ",\"link_identity\":true") + "}";
            yield return AcabarDEntrar(entrant, "/auth/v1/token?grant_type=id_token", cos, !entrant);
        }

        private IEnumerator VincularAmbLaWeb(Proveidor p)
        {
            Ocupat = true;
            EnCanvi?.Invoke();
            yield return TokenVigent();
            PrepararPkce(false);
            string ruta = "/auth/v1/user/identities/authorize?provider=" + NomDe(p) +
                          "&redirect_to=" + Uri.EscapeDataString(_config.Tornada) +
                          "&code_challenge=" + Pkce.Repte(_verificador) + "&code_challenge_method=s256" +
                          "&skip_http_redirect=true";
            yield return Peticio("GET", ruta, null, true, (ok, text) =>
            {
                Adreca a = ok ? JsonUtility.FromJson<Adreca>(text) : null;
                if (a != null && !string.IsNullOrEmpty(a.url)) ObrirLaWeb(a.url);
                else { Ocupat = false; AvisarDeLError("web", text); EnCanvi?.Invoke(); }
            });
        }

        private void PrepararPkce(bool entrant)
        {
            _verificador = Pkce.Verificador();
            _entrant = entrant;
            PlayerPrefs.SetString(ClauDelVerificador, _verificador);
            PlayerPrefs.SetInt(ClauDEntrar, entrant ? 1 : 0);
            PlayerPrefs.Save();
        }

        // Dins del joc si la plataforma pot (iPhone: torna l'adreça aquí mateix);
        // si no, al navegador, i torna per l'enllaç idlefrogs://.
        private void ObrirLaWeb(string url)
        {
            bool tornaAqui = Natiu != null && Natiu.ObrirWeb(url, _config.esquema, (tornada, error) =>
            {
                if (!string.IsNullOrEmpty(tornada)) { EnllacDeTornada(tornada); return; }
                Ocupat = false;
                OblidarPkce();
                if (error != "cancel") { Avisar("compte.error", error); Analitica.Registrar("compte_error", ("fase", "web"), ("detall", error ?? "")); }
                EnCanvi?.Invoke();
            });
            if (tornaAqui) return;
            _esperantNavegador = true;
            if (Natiu == null) Application.OpenURL(url);
        }

        private void OblidarPkce()
        {
            _verificador = null;
            PlayerPrefs.DeleteKey(ClauDelVerificador);
            PlayerPrefs.DeleteKey(ClauDEntrar);
        }

        // idlefrogs://auth?code=... (o amb l'error): es canvia el codi per la sessió.
        private void EnllacDeTornada(string url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith(_config.esquema + "://")) return;
            _esperantNavegador = false;
            // Si el sistema ha tancat el joc mentre era al navegador, es recupera del disc.
            if (string.IsNullOrEmpty(_verificador))
            {
                _verificador = PlayerPrefs.GetString(ClauDelVerificador, null);
                _entrant = PlayerPrefs.GetInt(ClauDEntrar, 0) == 1;
            }
            string codi = Pkce.Parametre(url, "code");
            string error = Pkce.Parametre(url, "error_description") ?? Pkce.Parametre(url, "error");
            if (string.IsNullOrEmpty(codi) || string.IsNullOrEmpty(_verificador))
            {
                Ocupat = false;
                OblidarPkce();
                if (error != null) AvisarDeLError("tornada", error);
                EnCanvi?.Invoke();
                return;
            }
            string cos = "{\"auth_code\":\"" + codi + "\",\"code_verifier\":\"" + _verificador + "\"}";
            bool entrant = _entrant;
            OblidarPkce();
            StartCoroutine(AcabarDEntrar(entrant, "/auth/v1/token?grant_type=pkce", cos, false));
        }

        // La sessió nova (codi PKCE o id_token d'Apple) i el que ve després:
        // vincular → es puja la partida d'aquí; entrar → es mira la del compte.
        private IEnumerator AcabarDEntrar(bool entrant, string ruta, string cos, bool ambUsuari)
        {
            Ocupat = true;
            string abans = IdDelJugador;
            // Abans de canviar de sessió: que cap pujada pendent no xafi la partida del compte.
            if (entrant) _pujadesAturades = true;
            bool ok = false;
            string resposta = null;
            yield return Peticio("POST", ruta, cos, ambUsuari, (fet, text) => { ok = fet; resposta = text; });
            if (ok) PosarSessio(resposta);
            if (!ok || !TeSessio)
            {
                _pujadesAturades = false;
                Ocupat = false;
                AvisarDeLError(entrant ? "entrar" : "vincular", resposta);
                EnCanvi?.Invoke();
                yield break;
            }
            if (!entrant)
            {
                Ocupat = false;
                Analitica.Registrar("compte", ("accio", "vincular"));
                Avisar("compte.vinculat", null);
                yield return PujarPartida();
                EnCanvi?.Invoke();
                yield break;
            }

            bool nou = IdDelJugador != abans;
            Analitica.Registrar("compte", ("accio", "entrar"), ("mateix", !nou));
            if (!nou) { _pujadesAturades = false; Ocupat = false; EnCanvi?.Invoke(); yield break; }
            yield return MirarLaPartidaDelCompte();
        }

        // Un altre compte: si té partida al núvol, el jugador tria (EnPartidaAlNuvol);
        // si no en té (no s'havia vinculat mai), s'hi guarda la d'aquest mòbil; si no
        // s'ha pogut mirar, se'n surt sense tocar-lo.
        private IEnumerator MirarLaPartidaDelCompte()
        {
            Ocupat = true;
            bool hiHavia = false, baixada = false;
            string partida = null;
            yield return BaixarPartida((h, b, json) => { hiHavia = h; baixada = b; partida = json; });
            if (baixada && hiHavia)
            {
                PlayerPrefs.SetInt(ClauDeDecisioPendent, 1);
                PlayerPrefs.Save();
                Ocupat = false;
                EnCanvi?.Invoke();
                EnPartidaAlNuvol?.Invoke(partida);
                yield break;
            }
            if (baixada)
            {
                _pujadesAturades = false;
                Ocupat = false;
                PlayerPrefs.DeleteKey(ClauDelRefrescAnterior);
                Avisar("compte.sense_partida", null);
                yield return PujarPartida();
                EnCanvi?.Invoke();
                yield break;
            }
            Avisar("compte.error", null);
            yield return CancellarLEntradaCo();
        }

        // El joc es va tancar abans de triar: es torna a preguntar.
        private IEnumerator TornarAOferirLaPartida()
        {
            _pujadesAturades = true;
            yield return MirarLaPartidaDelCompte();
        }

        // El jugador carrega la partida del compte: substitueix la d'aquí.
        public void CarregarLaPartidaDelNuvol(string json)
        {
            PlayerPrefs.DeleteKey(ClauDeDecisioPendent);
            if (GameManager.Instancia != null && GameManager.Instancia.CarregarPartidaDeFora(json))
            {
                _pujadesAturades = false;
                EnCanvi?.Invoke();
                return;
            }
            Avisar("compte.error", null);
            StartCoroutine(CancellarLEntradaCo());
        }

        // "No": el jugador es queda la partida d'aquí, que passa a desar-se en aquest
        // compte (la que hi havia al núvol es substitueix).
        public void QuedarseLaDAqui()
        {
            if (Ocupat) return;
            PlayerPrefs.DeleteKey(ClauDeDecisioPendent);
            PlayerPrefs.DeleteKey(ClauDelRefrescAnterior);
            _pujadesAturades = false;
            Analitica.Registrar("compte", ("accio", "quedar_la_del_mobil"));
            Avisar("compte.vinculat", null);
            StartCoroutine(PujarPartida());
            EnCanvi?.Invoke();
        }

        // La creu: no canvia res. Es surt del compte d'Apple o Google i es torna a la
        // sessió d'abans (la partida d'aquí, com estava).
        public void CancellarLEntrada()
        {
            if (Ocupat) return;
            StartCoroutine(CancellarLEntradaCo());
        }

        private IEnumerator CancellarLEntradaCo()
        {
            Ocupat = true;
            EnCanvi?.Invoke();
            PlayerPrefs.DeleteKey(ClauDeDecisioPendent);
            string anterior = PlayerPrefs.GetString(ClauDelRefrescAnterior, "");
            PlayerPrefs.DeleteKey(ClauDelRefrescAnterior);
            yield return TokenVigent();
            yield return Peticio("POST", "/auth/v1/logout?scope=local", null, true, (ok, text) =>
            {
                if (!ok) Debug.LogWarning("Servidor: no s'ha pogut tancar la sessió al servidor: " + text);
            });
            _sessio = null;
            PlayerPrefs.DeleteKey(ClauDelRefresc);
            if (!string.IsNullOrEmpty(anterior)) yield return Refrescar(anterior);
            if (!TeSessio) yield return EntrarAnonim();
            _pujadesAturades = false;
            Ocupat = false;
            yield return ReclamarElDispositiu();
            Analitica.Registrar("compte", ("accio", "cancellar_entrada"));
            EnCanvi?.Invoke();
        }

        // ---------------------------------------------------------------
        // Tancar la sessió i eliminar el compte
        // ---------------------------------------------------------------

        // Només amb el compte vinculat: la partida queda al núvol i aquest mòbil
        // torna a començar amb un compte anònim nou. Per tornar-hi, Entrar.
        public void TancarSessio()
        {
            if (Ocupat || !TeSessio || EsAnonim || _pujadesAturades) return;
            StartCoroutine(TancarSessioCo());
        }

        private IEnumerator TancarSessioCo()
        {
            Ocupat = true;
            EnCanvi?.Invoke();
            yield return PujarPartida();
            Analitica.Registrar("compte", ("accio", "tancar_sessio"));
            yield return EnviarEsdeveniments();
            yield return TokenVigent();
            yield return Peticio("POST", "/auth/v1/logout?scope=local", null, true, (ok, text) =>
            {
                if (!ok) Debug.LogWarning("Servidor: no s'ha pogut tancar la sessió al servidor: " + text);
            });
            yield return CompteNou(true);
        }

        // Esborra el compte i tot el que és seu (la funció eliminar_el_meu_compte
        // de Servidor/supabase.sql: partida, esdeveniments i comentaris, en cascada).
        public void EliminarCompte()
        {
            if (Ocupat || !TeSessio) return;
            StartCoroutine(EliminarCompteCo());
        }

        private IEnumerator EliminarCompteCo()
        {
            Ocupat = true;
            EnCanvi?.Invoke();
            yield return TokenVigent();
            bool fet = false;
            string resposta = null;
            yield return Peticio("POST", "/rest/v1/rpc/eliminar_el_meu_compte", "{}", true, (ok, text) => { fet = ok; resposta = text; });
            if (!fet)
            {
                Ocupat = false;
                Avisar("compte.error_eliminar", resposta);
                Analitica.Registrar("compte_error", ("fase", "eliminar"), ("detall", Tallar(resposta)));
                EnCanvi?.Invoke();
                yield break;
            }
            Analitica.Buidar();
            yield return CompteNou(true);
            Avisar("compte.eliminat", null);
        }

        // Un compte anònim nou en aquest mòbil: amb partida nova (reiniciar) o
        // amb la d'ara, que s'hi puja.
        private IEnumerator CompteNou(bool reiniciar)
        {
            _sessio = null;
            _pujadaPendent = false;
            _pujadesAturades = false;
            PlayerPrefs.DeleteKey(ClauDelRefresc);
            PlayerPrefs.DeleteKey(ClauDeDecisioPendent);
            PlayerPrefs.Save();
            EnCanvi?.Invoke();
            if (reiniciar && GameManager.Instancia != null) GameManager.Instancia.ReiniciarPartida();
            yield return EntrarAnonim();
            Ocupat = false;
            if (!reiniciar) EnDesar();
            EnCanvi?.Invoke();
        }

        // ---------------------------------------------------------------
        // La partida al núvol (taula "partides", una fila per jugador)
        // ---------------------------------------------------------------

        private void EnDesar()
        {
            if (!TeSessio) return;
            if (!_pujadaPendent) _properaPujada = Mathf.Max(_properaPujada, Time.unscaledTime);
            _pujadaPendent = true;
        }

        public IEnumerator PujarPartida()
        {
            if (!TeSessio || _pujadesAturades || Expulsat) yield break;
            // Abans de xafar la del núvol: encara és d'aquest dispositiu?
            if (_properBatec < float.MaxValue) yield return ComprovarElDispositiu();
            if (Expulsat) yield break;
            string dades = ServeiDeGuardat.LlegirText();
            if (string.IsNullOrEmpty(dades)) yield break;
            _pujadaPendent = false;
            _properaPujada = Time.unscaledTime + _config.segonsEntrePujades;
            yield return TokenVigent();
            var fila = new FilaDePartida
            {
                user_id = IdDelJugador,
                dades = dades,
                versio = Application.version,
                actualitzat = Rellotge.Ara.ToString("o"),
            };
            yield return Peticio("POST", "/rest/v1/partides?on_conflict=user_id", JsonUtility.ToJson(fila), true, (ok, text) =>
            {
                if (!ok) Debug.LogWarning("Servidor: no s'ha pogut pujar la partida: " + text);
            }, "resolution=merge-duplicates,return=minimal");
        }

        // enAcabar(hiHavia, baixada, partida): si el compte tenia partida, si s'ha pogut mirar, i la partida.
        private IEnumerator BaixarPartida(Action<bool, bool, string> enAcabar)
        {
            yield return TokenVigent();
            yield return Peticio("GET", "/rest/v1/partides?select=dades,actualitzat&user_id=eq." + IdDelJugador, null, true, (ok, text) =>
            {
                if (!ok)
                {
                    Debug.LogWarning("Servidor: no s'ha pogut baixar la partida: " + text);
                    Analitica.Registrar("compte_error", ("fase", "baixar"), ("detall", Tallar(text)));
                    enAcabar?.Invoke(false, false, null);
                    return;
                }
                Files f = JsonUtility.FromJson<Files>("{\"files\":" + text + "}");
                bool hiHa = f?.files != null && f.files.Length > 0 && !string.IsNullOrEmpty(f.files[0].dades);
                enAcabar?.Invoke(hiHa, true, hiHa ? f.files[0].dades : null);
            });
        }

        // ---------------------------------------------------------------
        // Comentaris dels testers (taula comentaris)
        // ---------------------------------------------------------------

        public const int LlargadaMaximaDelComentari = 2000;

        public void EnviarComentari(string text, Action<bool> enAcabar)
        {
            text = (text ?? string.Empty).Trim();
            if (text.Length == 0 || !TeSessio) { enAcabar?.Invoke(false); return; }
            if (text.Length > LlargadaMaximaDelComentari) text = text.Substring(0, LlargadaMaximaDelComentari);
            StartCoroutine(EnviarComentariCo(text, enAcabar));
        }

        private IEnumerator EnviarComentariCo(string text, Action<bool> enAcabar)
        {
            yield return TokenVigent();
            bool fet = false;
            yield return Peticio("POST", "/rest/v1/comentaris", Analitica.FilaDeComentari(text), true, (ok, resposta) =>
            {
                fet = ok;
                if (!ok) Debug.LogWarning("Servidor: no s'ha pogut enviar el comentari: " + resposta);
            }, "return=minimal");
            if (fet) Analitica.Registrar("comentari", ("lletres", text.Length));
            enAcabar?.Invoke(fet);
        }

        // ---------------------------------------------------------------
        // Crides
        // ---------------------------------------------------------------

        private IEnumerator Peticio(string metode, string ruta, string cos, bool ambUsuari, Action<bool, string> enAcabar,
                                    string prefer = null)
        {
            using (var r = new UnityWebRequest(_config.url.TrimEnd('/') + ruta, metode))
            {
                if (cos != null)
                {
                    r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cos));
                    r.SetRequestHeader("Content-Type", "application/json");
                }
                r.downloadHandler = new DownloadHandlerBuffer();
                r.SetRequestHeader("apikey", _config.clauAnonima);
                r.SetRequestHeader("Authorization", "Bearer " + (ambUsuari && TeSessio ? _sessio.access_token : _config.clauAnonima));
                if (prefer != null) r.SetRequestHeader("Prefer", prefer);
                r.timeout = 20;
                yield return r.SendWebRequest();
                // L'hora del servidor (antitrampes del rellotge del mòbil).
                string data = r.GetResponseHeader("Date");
                if (!string.IsNullOrEmpty(data) && Rellotge.LlegirCapcalera(data, out DateTime servidor)) Rellotge.Sincronitzar(servidor);
                bool ok = r.result == UnityWebRequest.Result.Success;
                enAcabar?.Invoke(ok, r.downloadHandler != null ? r.downloadHandler.text : r.error);
            }
        }

        private void Avisar(string clau, string detall)
        {
            string text = Textos.T(clau);
            if (!string.IsNullOrEmpty(detall)) Debug.LogWarning($"Servidor ({clau}): {detall}");
            EnMissatge?.Invoke(text);
        }

        // Un error d'entrar o vincular: al jugador (el compte ja és d'una altra
        // partida, o un error) i a l'analítica.
        private void AvisarDeLError(string fase, string detall)
        {
            bool jaVinculat = detall != null && (detall.IndexOf("already", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                                 detall.IndexOf("identity_already_exists", StringComparison.OrdinalIgnoreCase) >= 0);
            Avisar(jaVinculat ? "compte.ja_vinculat" : "compte.error", detall);
            Analitica.Registrar("compte_error", ("fase", fase), ("detall", Tallar(detall)));
        }

        private static string Tallar(string s) => s == null ? "" : s.Length <= 300 ? s : s.Substring(0, 300);

        private static string NomDe(Proveidor p) => p == Proveidor.Apple ? "apple" : "google";

        // ---------------------------------------------------------------
        // El JSON de Supabase (els noms dels camps, com els envia)
        // ---------------------------------------------------------------

        [Serializable] private class Identitat { public string provider; }
        [Serializable] private class Usuari { public string id; public bool is_anonymous; public string email; public List<Identitat> identities; }
        [Serializable] private class Sessio { public string access_token; public string refresh_token; public long expires_in; public long expires_at; public Usuari user; }
        [Serializable] private class Adreca { public string url; }
        [Serializable] private class FilaDePartida { public string user_id; public string dades; public string versio; public string actualitzat; }
        [Serializable] private class FilaBaixada { public string dades; public string actualitzat; }
        [Serializable] private class Files { public FilaBaixada[] files; }
        [Serializable] private class FilaDeSessio { public string user_id; public string sessio; public string dispositiu; public string actualitzat; }
        [Serializable] private class FilaDeSessioLlegida { public string sessio; }
        [Serializable] private class FilesDeSessio { public FilaDeSessioLlegida[] files; }
        [Serializable] private class FilaDeConfiguracio { public string clau; public string valor; }
        [Serializable] private class FilesDeConfiguracio { public FilaDeConfiguracio[] files; }
    }
}
