using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using IdleFrogs.Game;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // El nom de cada pestanya de la botiga (Ofertes, Pase, Gratis, Gemes, Millores),
    // traduït i amb l'estil "Botó", a les pestanyes de Resources/UIGlobal. Provisional:
    // quan hi hagi icones, s'esborra el text o es fa petit a sota. Només fa el que falta.
    public static class PreparadorDeLesPestanyes
    {
        private const string RutaUIGlobal = "Assets/_Project/Resources/UIGlobal.prefab";
        private const string RutaDeLEstil = "Assets/_Project/Estils de text/Botó.asset";
        private const string NomDelText = "TextPestanya";

        [MenuItem("IdleFrogs/Botiga/Text a les pestanyes")]
        public static void Preparar()
        {
            GameObject contingut = PrefabUtility.LoadPrefabContents(RutaUIGlobal);
            var fetes = new List<string>();
            try
            {
                var pestanyes = contingut.GetComponentsInChildren<PestanyaDeBotiga>(true);
                // La lletra del joc: la de qualsevol text del prefab.
                TMP_Text model = contingut.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.font != null);
                var estil = AssetDatabase.LoadAssetAtPath<TipusDeText>(RutaDeLEstil);

                foreach (PestanyaDeBotiga p in pestanyes)
                {
                    if (p.transform.Find(NomDelText) != null) continue;
                    var go = new GameObject(NomDelText, typeof(RectTransform));
                    var r = (RectTransform)go.transform;
                    r.SetParent(p.transform, false);
                    r.anchorMin = Vector2.zero;
                    r.anchorMax = Vector2.one;
                    r.offsetMin = new Vector2(10f, 6f);
                    r.offsetMax = new Vector2(-10f, -6f);
                    r.SetAsLastSibling();

                    var t = go.AddComponent<TextMeshProUGUI>();
                    if (model != null) t.font = model.font;
                    string clau = "botiga." + p.Seccio.ToString().ToLowerInvariant();
                    t.text = Textos.T(clau);
                    t.alignment = TextAlignmentOptions.Center;
                    t.enableWordWrapping = false;
                    t.enableAutoSizing = true;
                    t.fontSizeMin = 14;
                    t.fontSizeMax = 40;
                    t.color = Color.white;
                    t.raycastTarget = false; // el toc és del botó
                    EinesDEscenes.Localitzat(t, clau);
                    if (estil != null) go.AddComponent<EstilDeText>().Configurar(estil, true);
                    fetes.Add($"{p.name}: {t.text}");
                }
                if (fetes.Count > 0) PrefabUtility.SaveAsPrefabAsset(contingut, RutaUIGlobal);
            }
            finally { PrefabUtility.UnloadPrefabContents(contingut); }

            EditorUtility.DisplayDialog("Botiga",
                fetes.Count > 0
                    ? "Text afegit a:\n" + string.Join("\n", fetes) + "\n\nÉs un fill \"" + NomDelText + "\" de cada pestanya: mou-lo, canvia'n la mida o l'estil (Botó) com vulguis."
                    : "Totes les pestanyes ja tenien el text (o no n'hi ha cap a UIGlobal).",
                "D'acord");
        }
    }
}
