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
    //  · Vincular-lo amb Apple o Google (per no perdre la partida): s'obre el
    //    navegador, es tria el compte i l'enllaç de tornada (idlefrogs://auth)
    //    porta el codi que es canvia per la sessió (PKCE).
    //  · Entrar amb Apple o Google en un altre mòbil: el mateix, i després
    //    s'ofereix carregar la partida del núvol.
    //  · La partida es puja al núvol en desar (com a molt cada minut) i en
    //    sortir del joc.
    //
    // Sense configurar (Resources/Servidor buit) no fa res.
    public class ClientDelServidor : MonoBehaviour
    {
        public static ClientDelServidor Instancia { get; private set; }

        public enum Proveidor { Apple, Google }

        // Quan canvia l'estat del compte (sessió, vinculat...): el panell es repinta.
        public static event Action EnCanvi;
        // Missatges per al jugador (errors i avisos), ja traduïts.
        public static event Action<string> EnMissatge;
        // Has entrat amb un compte que té una partida al núvol: es pot carregar.
        public static event Action<string> EnPartidaAlNuvol;

        public bool TeSessio => _sessio != null && !string.IsNullOrEmpty(_sessio.access_token);
        public bool EsAnonim => _sessio?.user == null || _sessio.user.is_anonymous;
        public string IdDelJugador => _sessio?.user?.id;
        public bool Ocupat { get; private set; }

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
        private float _properaPujada;
        private bool _pujadaPendent;

        private const string ClauDelRefresc = "IdleFrogs.Servidor.Refresc";

        // ---------------------------------------------------------------
        // Arrencada
        // ---------------------------------------------------------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Crear()
        {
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
        }

        private void OnDestroy()
        {
            if (Instancia != this) return;
            Instancia = null;
            Application.deepLinkActivated -= EnllacDeTornada;
            ServeiDeGuardat.EnGuardar -= EnDesar;
        }

        private IEnumerator Start()
        {
            // El joc s'ha obert des de l'enllaç de tornada (iOS/Android el passen aquí).
            string obert = Application.absoluteURL;
            string refresc = PlayerPrefs.GetString(ClauDelRefresc, "");
            if (!string.IsNullOrEmpty(refresc)) yield return Refrescar(refresc);
            if (!TeSessio) yield return EntrarAnonim();
            if (!string.IsNullOrEmpty(obert) && obert.StartsWith(_config.esquema + "://")) EnllacDeTornada(obert);
        }

        private void Update()
        {
            if (_pujadaPendent && Time.unscaledTime >= _properaPujada && !Ocupat) StartCoroutine(PujarPartida());
        }

        // En sortir (o passar a segon pla), la partida al núvol.
        private void OnApplicationPause(bool pausa)
        {
            if (pausa && TeSessio) StartCoroutine(PujarPartida());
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
        // Apple i Google (navegador + PKCE)
        // ---------------------------------------------------------------

        // Vincula el compte d'ara (anònim) amb Apple o Google: la partida es queda.
        public void Vincular(Proveidor p)
        {
            if (Ocupat || !TeSessio) return;
            StartCoroutine(VincularCo(p));
        }

        private IEnumerator VincularCo(Proveidor p)
        {
            Ocupat = true;
            yield return TokenVigent();
            _verificador = Pkce.Verificador();
            _entrant = false;
            string ruta = "/auth/v1/user/identities/authorize?provider=" + NomDe(p) +
                          "&redirect_to=" + Uri.EscapeDataString(_config.Tornada) +
                          "&code_challenge=" + Pkce.Repte(_verificador) + "&code_challenge_method=s256" +
                          "&skip_http_redirect=true";
            yield return Peticio("GET", ruta, null, true, (ok, text) =>
            {
                Adreca a = ok ? JsonUtility.FromJson<Adreca>(text) : null;
                if (a != null && !string.IsNullOrEmpty(a.url)) Application.OpenURL(a.url);
                else { Ocupat = false; Avisar("compte.error", text); }
            });
        }

        // Entra amb un compte d'Apple o Google que ja té partida (un altre mòbil).
        public void Entrar(Proveidor p)
        {
            if (Ocupat) return;
            _verificador = Pkce.Verificador();
            _entrant = true;
            Ocupat = true;
            Application.OpenURL(_config.url.TrimEnd('/') + "/auth/v1/authorize?provider=" + NomDe(p) +
                                "&redirect_to=" + Uri.EscapeDataString(_config.Tornada) +
                                "&code_challenge=" + Pkce.Repte(_verificador) + "&code_challenge_method=s256");
        }

        // idlefrogs://auth?code=... (o amb l'error): es canvia el codi per la sessió.
        private void EnllacDeTornada(string url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith(_config.esquema + "://")) return;
            string codi = Pkce.Parametre(url, "code");
            string error = Pkce.Parametre(url, "error_description") ?? Pkce.Parametre(url, "error");
            if (string.IsNullOrEmpty(codi) || string.IsNullOrEmpty(_verificador))
            {
                Ocupat = false;
                // El compte de Google/Apple ja és d'una altra partida: es pot entrar-hi.
                if (error != null && error.IndexOf("already", StringComparison.OrdinalIgnoreCase) >= 0) Avisar("compte.ja_vinculat", null);
                else if (error != null) Avisar("compte.error", error);
                EnCanvi?.Invoke();
                return;
            }
            StartCoroutine(Canviar(codi));
        }

        private IEnumerator Canviar(string codi)
        {
            string cos = "{\"auth_code\":\"" + codi + "\",\"code_verifier\":\"" + _verificador + "\"}";
            _verificador = null;
            string abans = IdDelJugador;
            bool entrant = _entrant;
            yield return Peticio("POST", "/auth/v1/token?grant_type=pkce", cos, false, (ok, text) =>
            {
                if (ok) PosarSessio(text);
                else Avisar("compte.error", text);
            });
            Ocupat = false;
            if (!TeSessio) yield break;
            if (!entrant) { Avisar("compte.vinculat", null); yield return PujarPartida(); }
            // Un altre compte: si té partida al núvol, s'ofereix carregar-la.
            else if (IdDelJugador != abans) yield return BaixarPartida();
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
            if (!TeSessio) yield break;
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
                actualitzat = DateTime.UtcNow.ToString("o"),
            };
            yield return Peticio("POST", "/rest/v1/partides?on_conflict=user_id", JsonUtility.ToJson(fila), true, (ok, text) =>
            {
                if (!ok) Debug.LogWarning("Servidor: no s'ha pogut pujar la partida: " + text);
            }, "resolution=merge-duplicates,return=minimal");
        }

        private IEnumerator BaixarPartida()
        {
            yield return TokenVigent();
            yield return Peticio("GET", "/rest/v1/partides?select=dades,actualitzat&user_id=eq." + IdDelJugador, null, true, (ok, text) =>
            {
                if (!ok) { Debug.LogWarning("Servidor: no s'ha pogut baixar la partida: " + text); return; }
                Files f = JsonUtility.FromJson<Files>("{\"files\":" + text + "}");
                if (f?.files != null && f.files.Length > 0 && !string.IsNullOrEmpty(f.files[0].dades))
                    EnPartidaAlNuvol?.Invoke(f.files[0].dades);
            });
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
    }
}
