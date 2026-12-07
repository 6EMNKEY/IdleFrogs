using UnityEngine;

namespace IdleFrogs.Platform
{
    // Els anuncis amb recompensa d'AdMob: l'id del bloc d'anuncis de cada
    // plataforma (AdMob → Apps → Ad units → Rewarded). Va a Resources/Anuncis.
    // L'App ID de cada plataforma va a part: Assets → Google Mobile Ads → Settings.
    [CreateAssetMenu(menuName = "IdleFrogs/Anuncis", fileName = "Anuncis")]
    public class ConfiguracioDAnuncis : ScriptableObject
    {
        [Tooltip("ca-app-pub-XXXXXXXX/YYYYYYYY (Android)")]
        public string blocAndroid = "";
        [Tooltip("ca-app-pub-XXXXXXXX/YYYYYYYY (iOS)")]
        public string blocIos = "";
        [Tooltip("Els anuncis de prova de Google (no paguen, però no compten com a clics falsos). " +
                 "Marcat sempre a les versions de desenvolupament; desmarca'l per a la de testers si vols anuncis reals")]
        public bool anuncisDeProva = true;

        // Els de prova oficials de Google per a anuncis amb recompensa.
        private const string ProvaAndroid = "ca-app-pub-3940256099942544/5224354917";
        private const string ProvaIos = "ca-app-pub-3940256099942544/1712485313";

        public string Bloc
        {
            get
            {
                bool prova = anuncisDeProva || Debug.isDebugBuild;
#if UNITY_IOS
                return prova || string.IsNullOrEmpty(blocIos) ? ProvaIos : blocIos;
#else
                return prova || string.IsNullOrEmpty(blocAndroid) ? ProvaAndroid : blocAndroid;
#endif
            }
        }

        public static ConfiguracioDAnuncis Actual => Resources.Load<ConfiguracioDAnuncis>("Anuncis");
    }
}
