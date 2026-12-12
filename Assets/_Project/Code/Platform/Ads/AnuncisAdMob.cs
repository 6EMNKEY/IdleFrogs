using System;
using UnityEngine;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using IdleFrogs.Game;

namespace IdleFrogs.Platform
{
    // Els vídeos amb recompensa de debò (AdMob). Substitueix el de prova al
    // GestorDeBotiga als mòbils.
    //
    // Abans de demanar anuncis, el consentiment de Google (UMP): a la UE és
    // obligatori i el formulari surt sol si cal (es configura a AdMob →
    // Privacy & messaging). Després s'inicialitza AdMob i se'n carrega un;
    // en veure'l se'n carrega el següent, perquè sempre n'hi hagi un a punt.
    // Si la càrrega falla es torna a provar (5 s, 10, 20... fins a 2 minuts)
    // i el motiu va a l'analítica (anunci_error).
    // Als ajustos, el BotoDePrivacitatDAnuncis torna a obrir el formulari.
    public class AnuncisAdMob : IServeiDAnuncis
    {
        private const int MaximDErrorsPerSessio = 30;

        private readonly string _bloc;
        private RewardedAd _anunci;
        private bool _carregant, _inicialitzat, _demanantConsentiment;
        private int _fallades, _errors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installar()
        {
            if (Application.isEditor) return;
            ConfiguracioDAnuncis c = ConfiguracioDAnuncis.Actual;
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (c == null || g == null) { Debug.LogWarning("AnuncisAdMob: falta Resources/Anuncis o la botiga"); return; }
            FilPrincipal.Crear();
            g.Anuncis = new AnuncisAdMob(c.Bloc);
        }

        public AnuncisAdMob(string bloc)
        {
            _bloc = bloc;
            // Totes les respostes de Google (consentiment, càrrega, vídeo tancat,
            // recompensa) passen per FilPrincipal, que les torna al fil del joc. No es
            // fa servir RaiseAdEventsOnUnityMainThread (obsolet): la seva cua no es
            // buidava fins a inicialitzar AdMob i el consentiment no tornava mai.
            // A l'iPhone, el joc s'atura mentre surt un vídeo (que el so sigui del vídeo).
            MobileAds.SetiOSAppPauseOnBackground(true);
            // El consentiment d'una altra vegada ja val: no cal esperar el formulari.
            if (ConsentInformation.CanRequestAds()) Inicialitzar();
            DemanarConsentiment();
        }

        // ---------------------------------------------------------------
        // Consentiment i inicialització
        // ---------------------------------------------------------------

        // Actualitza el consentiment i, si cal (UE, o encara no s'ha respost),
        // mostra el formulari de Google. Després, AdMob.
        private void DemanarConsentiment()
        {
            if (_demanantConsentiment) return;
            _demanantConsentiment = true;
            ConsentInformation.Update(new ConsentRequestParameters(), errorDActualitzar => FilPrincipal.Fer(() =>
            {
                if (errorDActualitzar != null) Error("consentiment", errorDActualitzar.ErrorCode, errorDActualitzar.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(errorDelFormulari => FilPrincipal.Fer(() =>
                {
                    _demanantConsentiment = false;
                    if (errorDelFormulari != null) Error("formulari", errorDelFormulari.ErrorCode, errorDelFormulari.Message);
                    if (ConsentInformation.CanRequestAds()) Inicialitzar();
                    else Error("sense_consentiment", -1, ConsentInformation.ConsentStatus.ToString());
                }));
            }));
        }

        private void Inicialitzar()
        {
            if (_inicialitzat) return;
            _inicialitzat = true;
            MobileAds.Initialize(_ => FilPrincipal.Fer(Carregar));
        }

        // ---------------------------------------------------------------
        // Carregar
        // ---------------------------------------------------------------

        public bool EstaLlest => _anunci != null && _anunci.CanShowAd();

        public void Preparar()
        {
            if (!ConsentInformation.CanRequestAds()) { DemanarConsentiment(); return; }
            Inicialitzar();
            Carregar();
        }

        private void Carregar()
        {
            if (!_inicialitzat || _carregant || EstaLlest) return;
            _carregant = true;
            RewardedAd.Load(_bloc, new AdRequest(), (anunci, error) => FilPrincipal.Fer(() =>
            {
                _carregant = false;
                if (error != null || anunci == null)
                {
                    _fallades++;
                    Error("carrega", error != null ? error.GetCode() : -1, error?.GetMessage());
                    // Es torna a provar, cada cop esperant més (sense passar de 2 minuts).
                    float espera = Mathf.Min(120f, 5f * Mathf.Pow(2f, Mathf.Min(_fallades - 1, 5)));
                    FilPrincipal.Despres(espera, Carregar);
                    return;
                }
                _fallades = 0;
                _anunci = anunci;
            }));
        }

        // ---------------------------------------------------------------
        // Mostrar
        // ---------------------------------------------------------------

        public void Mostrar(Action<bool> enAcabar)
        {
            if (!EstaLlest)
            {
                Preparar();
                enAcabar?.Invoke(false);
                return;
            }

            RewardedAd anunci = _anunci;
            _anunci = null;
            bool recompensa = false, acabat = false;
            void Acabar()
            {
                if (acabat) return;
                acabat = true;
                AudioListener.pause = false;
                anunci.Destroy();
                Carregar();
                enAcabar?.Invoke(recompensa);
            }
            // Tancat: un moment de marge, per si la recompensa arriba just després.
            anunci.OnAdFullScreenContentClosed += () => FilPrincipal.Fer(() => FilPrincipal.Despres(0.25f, Acabar));
            anunci.OnAdFullScreenContentFailed += error => FilPrincipal.Fer(() =>
            {
                Error("mostrar", error != null ? error.GetCode() : -1, error?.GetMessage());
                Acabar();
            });
            // La música i els efectes del joc, en pausa mentre es veu el vídeo.
            AudioListener.pause = true;
            anunci.Show(_ => FilPrincipal.Fer(() => recompensa = true));
        }

        // ---------------------------------------------------------------
        // Privacitat
        // ---------------------------------------------------------------

        // Google diu si cal (a la UE, un cop actualitzat el consentiment).
        public bool CalOpcionsDePrivacitat =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ObrirOpcionsDePrivacitat(Action enAcabar)
        {
            ConsentForm.ShowPrivacyOptionsForm(error => FilPrincipal.Fer(() =>
            {
                if (error != null) Error("opcions_de_privacitat", error.ErrorCode, error.Message);
                if (ConsentInformation.CanRequestAds()) { Inicialitzar(); Carregar(); }
                enAcabar?.Invoke();
            }));
        }

        // Al registre i a l'analítica (com a molt 30 per sessió, que els reintents no l'omplin).
        private void Error(string fase, int codi, string missatge)
        {
            Debug.LogWarning($"AnuncisAdMob ({fase}): {codi} {missatge}");
            if (_errors >= MaximDErrorsPerSessio) return;
            _errors++;
            Analitica.Registrar("anunci_error", ("fase", fase), ("codi", codi), ("missatge", missatge ?? string.Empty));
        }
    }
}
