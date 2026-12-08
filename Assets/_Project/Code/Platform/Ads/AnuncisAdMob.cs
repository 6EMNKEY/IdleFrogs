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
    // Als ajustos, el BotoDePrivacitatDAnuncis torna a obrir el formulari.
    public class AnuncisAdMob : IServeiDAnuncis
    {
        private readonly string _bloc;
        private RewardedAd _anunci;
        private bool _carregant, _inicialitzat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installar()
        {
            if (Application.isEditor) return;
            ConfiguracioDAnuncis c = ConfiguracioDAnuncis.Actual;
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (c == null || g == null) { Debug.LogWarning("AnuncisAdMob: falta Resources/Anuncis o la botiga"); return; }
            g.Anuncis = new AnuncisAdMob(c.Bloc);
        }

        public AnuncisAdMob(string bloc)
        {
            _bloc = bloc;
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            // El consentiment (si cal, el formulari) i després AdMob.
            ConsentInformation.Update(new ConsentRequestParameters(), errorDActualitzar =>
            {
                if (errorDActualitzar != null) Debug.LogWarning("AnuncisAdMob: consentiment: " + errorDActualitzar.Message);
                ConsentForm.LoadAndShowConsentFormIfRequired(errorDelFormulari =>
                {
                    if (errorDelFormulari != null) Debug.LogWarning("AnuncisAdMob: formulari: " + errorDelFormulari.Message);
                    if (ConsentInformation.CanRequestAds()) Inicialitzar();
                });
            });
        }

        private void Inicialitzar()
        {
            if (_inicialitzat) return;
            _inicialitzat = true;
            MobileAds.Initialize(_ => Carregar());
        }

        private void Carregar()
        {
            if (_carregant || (_anunci != null && _anunci.CanShowAd())) return;
            _carregant = true;
            RewardedAd.Load(_bloc, new AdRequest(), (anunci, error) =>
            {
                _carregant = false;
                if (error != null || anunci == null)
                {
                    Debug.LogWarning("AnuncisAdMob: no s'ha pogut carregar: " + error?.GetMessage());
                    return;
                }
                _anunci = anunci;
            });
        }

        // Google diu si cal (a la UE, un cop actualitzat el consentiment).
        public bool CalOpcionsDePrivacitat =>
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ObrirOpcionsDePrivacitat(Action enAcabar)
        {
            ConsentForm.ShowPrivacyOptionsForm(error =>
            {
                if (error != null) Debug.LogWarning("AnuncisAdMob: opcions de privacitat: " + error.Message);
                if (ConsentInformation.CanRequestAds()) Inicialitzar();
                enAcabar?.Invoke();
            });
        }

        public void Mostrar(Action<bool> enAcabar)
        {
            if (!_inicialitzat && ConsentInformation.CanRequestAds()) Inicialitzar();
            if (_anunci == null || !_anunci.CanShowAd())
            {
                // Encara no n'hi ha cap de carregat (o no hi ha connexió).
                Carregar();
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
                anunci.Destroy();
                Carregar();
                enAcabar?.Invoke(recompensa);
            }
            anunci.OnAdFullScreenContentClosed += Acabar;
            anunci.OnAdFullScreenContentFailed += error =>
            {
                Debug.LogWarning("AnuncisAdMob: no s'ha pogut mostrar: " + error?.GetMessage());
                Acabar();
            };
            anunci.Show(_ => recompensa = true);
        }
    }
}
