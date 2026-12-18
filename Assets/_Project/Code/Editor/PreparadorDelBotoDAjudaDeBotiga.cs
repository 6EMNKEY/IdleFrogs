using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // El "?" de les targetes de la botiga (TargetaPetita i TargetaGran), a la cantonada
    // de dalt a la dreta: obre la bombolla que explica el pack. Té l'aspecte del "?"
    // de l'ingrés idle si la MainScene és oberta (se'n copia); si no, un cercle fosc.
    // Només el posa a les que no en tenen.
    public static class PreparadorDelBotoDAjudaDeBotiga
    {
        private static readonly string[] Targetes =
        {
            "Assets/_Project/Prefabs/UI/Fila/TargetaPetita.prefab",
            "Assets/_Project/Prefabs/UI/Fila/TargetaGran.prefab",
        };
        private const string Nom = "BotoAjuda";
        private const float MidaMaxima = 72f;

        [MenuItem("IdleFrogs/Botiga/Botó ? a les targetes")]
        public static void Preparar()
        {
            BotoDeLaCadena model = Object.FindObjectsByType<BotoDeLaCadena>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            var informe = new List<string>();

            foreach (string ruta in Targetes)
            {
                GameObject arrel = PrefabUtility.LoadPrefabContents(ruta);
                try
                {
                    var targeta = arrel.GetComponent<TargetaDeProducte>();
                    if (targeta == null) { informe.Add($"{ruta}: no té TargetaDeProducte"); continue; }
                    var so = new SerializedObject(targeta);
                    SerializedProperty camp = so.FindProperty("botoInfo");
                    if (camp.objectReferenceValue != null) { informe.Add($"{arrel.name}: ja en tenia"); continue; }

                    Button boto = model != null ? Copiar(model, arrel.transform) : Nou(arrel.transform);
                    var r = (RectTransform)boto.transform;
                    r.anchorMin = r.anchorMax = r.pivot = Vector2.one;
                    r.anchoredPosition = new Vector2(-10f, -10f);
                    Vector2 mida = r.sizeDelta;
                    float escala = Mathf.Min(1f, MidaMaxima / Mathf.Max(1f, Mathf.Max(mida.x, mida.y)));
                    r.sizeDelta = mida * escala;
                    r.localScale = Vector3.one;
                    r.SetAsLastSibling();

                    camp.objectReferenceValue = boto;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(arrel, ruta);
                    informe.Add($"{arrel.name}: \"?\" afegit" + (model != null ? " (copiat del de l'idle)" : ""));
                }
                finally { PrefabUtility.UnloadPrefabContents(arrel); }
            }

            EditorUtility.DisplayDialog("Botiga",
                string.Join("\n", informe) +
                (model == null ? "\n\nNo he trobat el \"?\" de l'idle (obre la MainScene per copiar-ne l'aspecte): n'he fet un de provisional." : "") +
                "\n\nÉs el fill \"" + Nom + "\" de cada targeta: mou-lo o canvia'n la mida al prefab.",
                "D'acord");
        }

        // Una còpia del "?" de l'escena, sense el que el lliga a l'escena.
        private static Button Copiar(BotoDeLaCadena model, Transform pare)
        {
            GameObject go = Object.Instantiate(model.gameObject, pare, false);
            go.name = Nom;
            Object.DestroyImmediate(go.GetComponent<BotoDeLaCadena>());
            go.SetActive(true);
            Button b = go.GetComponent<Button>();
            if (b == null) b = go.AddComponent<Button>();
            b.onClick = new Button.ButtonClickedEvent();
            return b;
        }

        private static Button Nou(Transform pare)
        {
            var go = new GameObject(Nom, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(pare, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(MidaMaxima, MidaMaxima);
            var img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            img.color = new Color(0.16f, 0.11f, 0.07f, 0.9f);
            TMP_Text t = EinesDEscenes.Text("Text", go.transform, 0f, 0f, 1f, 1f, "?", 52, Color.white);
            TMP_Text qualsevol = pare.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(x => x != t && x.font != null);
            if (qualsevol != null) t.font = qualsevol.font;
            return go.GetComponent<Button>();
        }
    }
}
