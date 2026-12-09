using System;
using UnityEngine;
using UnityEngine.Scripting;
using IdleFrogs.Game;
#if UNITY_IOS
using System.Runtime.InteropServices;
#endif

namespace IdleFrogs.Platform
{
    // Entrar sense sortir del joc (ClientDelServidor.Natiu):
    //  · iPhone: Sign in with Apple del sistema (la finestra amb Face ID) i la
    //    web de Google en una finestra del joc (ASWebAuthenticationSession),
    //    que torna l'adreça directament. Codi natiu: Plugins/iOS/IdleFrogsInici.mm.
    //  · Android: la web en una pestanya del joc (Custom Tabs); torna per
    //    l'enllaç idlefrogs:// com abans.
    // Les respostes de l'iPhone arriben amb UnitySendMessage a aquest objecte.
    public class IniciNatiu : MonoBehaviour, ClientDelServidor.IIniciNatiu
    {
        private const string NomDelReceptor = "IdleFrogsIniciNatiu";

        private Action<string, string> _apple, _web;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installar()
        {
            if (Application.isEditor) return;
            var go = new GameObject(NomDelReceptor);
            DontDestroyOnLoad(go);
            ClientDelServidor.Natiu = go.AddComponent<IniciNatiu>();
        }

#if UNITY_IOS
        [DllImport("__Internal")] private static extern void IdleFrogs_EntrarAmbApple(string receptor, string nonce);
        [DllImport("__Internal")] private static extern void IdleFrogs_ObrirWeb(string receptor, string url, string esquema);

        public bool AppleNatiu => true;

        public void EntrarAmbApple(string nonceAmbHash, Action<string, string> enAcabar)
        {
            _apple = enAcabar;
            IdleFrogs_EntrarAmbApple(NomDelReceptor, nonceAmbHash);
        }

        public bool ObrirWeb(string url, string esquema, Action<string, string> enAcabar)
        {
            _web = enAcabar;
            IdleFrogs_ObrirWeb(NomDelReceptor, url, esquema);
            return true;
        }
#else
        public bool AppleNatiu => false;

        public void EntrarAmbApple(string nonceAmbHash, Action<string, string> enAcabar) =>
            enAcabar?.Invoke(null, "no disponible");

        public bool ObrirWeb(string url, string esquema, Action<string, string> enAcabar)
        {
            if (!ObrirPestanya(url)) Application.OpenURL(url);
            return false;
        }

        // Una pestanya de Chrome dins del joc (androidx.browser, a IdleFrogsDependencies.xml).
        private static bool ObrirPestanya(string url)
        {
#if UNITY_ANDROID
            try
            {
                using (AndroidJavaObject activitat = UnityEngine.Android.AndroidApplication.currentActivity)
                using (var constructor = new AndroidJavaObject("androidx.browser.customtabs.CustomTabsIntent$Builder"))
                using (AndroidJavaObject intent = constructor.Call<AndroidJavaObject>("build"))
                using (var uris = new AndroidJavaClass("android.net.Uri"))
                using (AndroidJavaObject uri = uris.CallStatic<AndroidJavaObject>("parse", url))
                    intent.Call("launchUrl", activitat, uri);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("IniciNatiu: sense pestanya de Chrome, al navegador: " + e.Message);
                return false;
            }
#else
            return false;
#endif
        }
#endif

        // ---------------------------------------------------------------
        // Respostes de l'iPhone (UnitySendMessage)
        // ---------------------------------------------------------------

        [Preserve] private void AppleFet(string idToken) => Tornar(ref _apple, idToken, null);
        [Preserve] private void AppleError(string error) => Tornar(ref _apple, null, error);
        [Preserve] private void WebFet(string url) => Tornar(ref _web, url, null);
        [Preserve] private void WebError(string error) => Tornar(ref _web, null, error);

        private static void Tornar(ref Action<string, string> qui, string resultat, string error)
        {
            Action<string, string> a = qui;
            qui = null;
            a?.Invoke(resultat, error);
        }
    }
}
