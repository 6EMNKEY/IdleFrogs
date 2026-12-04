using TMPro;
using UnityEditor;
using UnityEngine;

namespace IdleFrogs.EditorTools
{
    // La lupa dels punts de recerca dins dels textos (<sprite name="lupa" tint=1>):
    // fa un Sprite Asset de TMP amb Art/Panels/icons/lupa.png (blanca, perquè
    // s'acoloreixi amb el color del país) i el penja dels fallbacks de
    // moneda.asset, com la gema. Per canviar-la: substitueix el png i torna-ho a fer.
    public static class CreadorDeLaLupa
    {
        private const string Png = "Assets/_Project/Art/Panels/icons/lupa.png";
        private const string Asset = "Assets/_Project/Art/Panels/icons/lupa.asset";
        private const string Moneda = "Assets/_Project/Art/Panels/icons/moneda.asset";

        [MenuItem("IdleFrogs/UI/Crear el sprite de la lupa")]
        public static void Crear()
        {
            // El png, com un sprite sol (igual que la gema).
            var importador = AssetImporter.GetAtPath(Png) as TextureImporter;
            if (importador == null)
            {
                EditorUtility.DisplayDialog("Lupa", $"No trobo {Png}.", "D'acord");
                return;
            }
            importador.textureType = TextureImporterType.Sprite;
            importador.spriteImportMode = SpriteImportMode.Single;
            importador.alphaIsTransparency = true;
            importador.mipmapEnabled = false;
            importador.SaveAndReimport();

            // El Sprite Asset, amb el mateix menú de TMP (Create → TextMeshPro → Sprite Asset).
            if (AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(Asset) == null)
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<Texture2D>(Png);
                EditorApplication.ExecuteMenuItem("Assets/Create/TextMeshPro/Sprite Asset");
                AssetDatabase.Refresh();
            }
            var lupa = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(Asset);
            if (lupa == null)
            {
                EditorUtility.DisplayDialog("Lupa", "TMP no ha creat el Sprite Asset. Fes-ho a mà: selecciona lupa.png → " +
                                                    "Create → TextMeshPro → Sprite Asset, i torna a executar aquest menú.", "D'acord");
                return;
            }

            // El nom amb què el busquen els textos.
            if (lupa.spriteCharacterTable.Count > 0) lupa.spriteCharacterTable[0].name = "lupa";
            lupa.UpdateLookupTables();
            EditorUtility.SetDirty(lupa);

            var moneda = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(Moneda);
            if (moneda != null)
            {
                if (moneda.fallbackSpriteAssets == null) moneda.fallbackSpriteAssets = new System.Collections.Generic.List<TMP_SpriteAsset>();
                if (!moneda.fallbackSpriteAssets.Contains(lupa)) moneda.fallbackSpriteAssets.Add(lupa);
                EditorUtility.SetDirty(moneda);
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Lupa", "Fet: lupa.asset, penjat dels fallbacks de moneda.asset.", "D'acord");
        }
    }
}
