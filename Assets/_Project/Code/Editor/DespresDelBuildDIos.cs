#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace IdleFrogs.EditorTools
{
    // El projecte de Xcode, en acabar el build d'iOS:
    //  · la capacitat Sign in with Apple (l'entrar natiu, Plugins/iOS/IdleFrogsInici.mm)
    //    i AuthenticationServices enllaçat al UnityFramework, on es compila el .mm;
    //  · ITSAppUsesNonExemptEncryption = NO: el joc només fa servir l'HTTPS del
    //    sistema, i així App Store Connect no pregunta pel xifratge a cada build.
    public static class DespresDelBuildDIos
    {
        private const string Entitlements = "Unity-iPhone/idlefrogs.entitlements";

        [PostProcessBuild(100)]
        public static void Preparar(BuildTarget objectiu, string ruta)
        {
            if (objectiu != BuildTarget.iOS) return;

            string rutaDelProjecte = PBXProject.GetPBXProjectPath(ruta);
            var projecte = new PBXProject();
            projecte.ReadFromFile(rutaDelProjecte);
            projecte.AddFrameworkToProject(projecte.GetUnityFrameworkTargetGuid(), "AuthenticationServices.framework", false);
            string app = projecte.GetUnityMainTargetGuid();
            projecte.WriteToFile(rutaDelProjecte);

            var capacitats = new ProjectCapabilityManager(rutaDelProjecte, Entitlements, null, app);
            capacitats.AddSignInWithApple();
            capacitats.WriteToFile();

            string rutaDelPlist = System.IO.Path.Combine(ruta, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(rutaDelPlist);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.WriteToFile(rutaDelPlist);
        }
    }
}
#endif
