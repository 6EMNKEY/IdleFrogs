using UnityEditor;
using UnityEditor.Build;

namespace IdleFrogs.EditorTools
{
    // Els identificadors de l'app a les botigues i la signatura d'iOS.
    //
    // iOS: el bundle id ja és a App Store Connect (amb l'app creada), no es pot canviar.
    // Android: es pot triar fins a la primera pujada a Google Play; després, mai més.
    public static class PreparadorDelProjecte
    {
        public const string NomVisible = "Idle Frogs";
        public const string IdIos = "com.nares2410.idlefrogs";
        public const string IdAndroid = "com.aresgamescompany.idlefrogs";
        public const string EquipDApple = "ZU5C9CLW7Y";

        [MenuItem("IdleFrogs/Projecte/Identificadors i signatura")]
        public static void Aplicar()
        {
            // El nom sota la icona (a l'editor també mou on es desa la partida).
            PlayerSettings.productName = NomVisible;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, IdIos);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, IdAndroid);
            PlayerSettings.iOS.appleDeveloperTeamID = EquipDApple;
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog("Projecte",
                $"Nom: {NomVisible}\niOS: {IdIos}\nAndroid: {IdAndroid}\nEquip d'Apple: {EquipDApple} (signatura automàtica)", "D'acord");
        }
    }
}
