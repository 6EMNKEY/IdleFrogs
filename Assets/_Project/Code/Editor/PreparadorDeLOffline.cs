using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // El panell de l'offline, a l'escena oberta (MainScene):
    //  · La il·lustració animada (IlustracioDeLOffline) al lloc de la imatge
    //    d'abans, que s'apaga: monedes que leviten, partícules, la granota i la
    //    moneda central (Art/Panels/Offline, tretes d'Offline_ilustracion.png, la granota sense les monedes soltes).
    //  · El títol i el subtítol ("Total money earned"), traduïts. Si ja hi eren
    //    (Text titol, Text Separador) només s'hi posa la traducció.
    // Només crea el que falta: el que ja hi és i has retocat no es toca.
    public static class PreparadorDeLOffline
    {
        private const string Carpeta = "Assets/_Project/Art/Panels/Offline/";
        private const string RutaDeLaMonedaQueLevita = "Assets/_Project/Art/Panels/icons/moneda.png";
        private const string NomDeLaIlustracio = "IlustracioAnimada";

        // La granota retallada (amplada / alçada) i on hi ha la moneda central, en fracció.
        private const float AspecteDeLaGranota = 0.9753f;
        private static readonly Vector2 MonedaMin = new Vector2(0.3850f, 0.2032f);
        private static readonly Vector2 MonedaMax = new Vector2(0.6449f, 0.4567f);

        [MenuItem("IdleFrogs/Offline/Il·lustració animada i títols")]
        public static void Preparar()
        {
            var panell = Object.FindObjectsByType<PanellDeProgresOffline>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (panell == null)
            {
                EditorUtility.DisplayDialog("Offline", "Obre la MainScene primer (no hi ha cap PanellDeProgresOffline).", "D'acord");
                return;
            }
            var so = new SerializedObject(panell);
            var arrel = so.FindProperty("arrel").objectReferenceValue as GameObject;
            var total = so.FindProperty("textTotal").objectReferenceValue as TMP_Text;
            Transform pare = arrel != null ? arrel.transform : panell.transform;
            var informe = new System.Collections.Generic.List<string>();

            if (pare.Find(NomDeLaIlustracio) == null)
            {
                if (CrearLaIlustracio(pare)) informe.Add("Il·lustració animada (la imatge d'abans, apagada)");
                else informe.Add($"Falten els dibuixos a {Carpeta} (OfflineGranota, OfflineMoneda, Particula)");
            }

            if (Titol(pare, "Text titol", "offline.titol", total, 1f)) informe.Add("Títol");
            if (Titol(pare, "Text Separador", "offline.subtitol", total, 0f)) informe.Add("Subtítol");

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Offline",
                (informe.Count > 0 ? string.Join("\n", informe) : "Ja hi era tot.") +
                "\n\nEl text del càlcul (segons x idle) ja no surt. Mou el subtítol i el total on vulguis, i desa l'escena.",
                "D'acord");
        }

        private static bool CrearLaIlustracio(Transform pare)
        {
            Sprite granota = AssetDatabase.LoadAssetAtPath<Sprite>(Carpeta + "OfflineGranota.png");
            Sprite moneda = AssetDatabase.LoadAssetAtPath<Sprite>(Carpeta + "OfflineMoneda.png");
            Sprite particula = AssetDatabase.LoadAssetAtPath<Sprite>(Carpeta + "Particula.png");
            Sprite monedaQueLevita = AssetDatabase.LoadAssetAtPath<Sprite>(RutaDeLaMonedaQueLevita);
            if (granota == null || moneda == null || particula == null) return false;

            // Al lloc de la imatge d'abans (la "Idle Image"), amb la seva mida i posició.
            Image vella = pare.GetComponentsInChildren<Image>(true)
                .FirstOrDefault(i => i.transform.parent == pare &&
                                     (i.name == "Idle Image" || (i.sprite != null && i.sprite.name.StartsWith("IlustracioIdle"))));

            var arrel = new GameObject(NomDeLaIlustracio, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(arrel, "Il·lustració de l'offline");
            var rt = (RectTransform)arrel.transform;
            rt.SetParent(pare, false);
            if (vella != null)
            {
                RectTransform v = vella.rectTransform;
                rt.anchorMin = v.anchorMin;
                rt.anchorMax = v.anchorMax;
                rt.pivot = v.pivot;
                rt.anchoredPosition = v.anchoredPosition;
                rt.sizeDelta = v.sizeDelta;
                // La primera: per sota dels textos i els botons (el número no queda tapat).
                rt.SetAsFirstSibling();
                Undo.RecordObject(vella.gameObject, "Il·lustració de l'offline");
                vella.gameObject.SetActive(false);
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.6f);
                rt.sizeDelta = new Vector2(690f, 500f);
                rt.SetAsFirstSibling();
            }

            // A dins, amb la proporció del dibuix: totes les capes l'omplen.
            RectTransform contingut = Capa("Contingut", rt);
            var fitter = contingut.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = AspecteDeLaGranota;

            RectTransform monedes = Capa("MonedesDeFons", contingut);
            RectTransform particulesGranota = Capa("ParticulesDeLaGranota", contingut);
            RectTransform imatgeGranota = Capa("Granota", contingut);
            Imatge(imatgeGranota, granota);
            RectTransform particulesMoneda = Capa("ParticulesDeLaMoneda", contingut);
            RectTransform imatgeMoneda = Capa("Moneda", contingut);
            imatgeMoneda.anchorMin = MonedaMin;
            imatgeMoneda.anchorMax = MonedaMax;
            Imatge(imatgeMoneda, moneda);

            var il = arrel.AddComponent<IlustracioDeLOffline>();
            EinesDEscenes.Assignar(il, "monedesDeFons", monedes);
            EinesDEscenes.Assignar(il, "particulesDeLaGranota", particulesGranota);
            EinesDEscenes.Assignar(il, "granota", imatgeGranota);
            EinesDEscenes.Assignar(il, "particulesDeLaMoneda", particulesMoneda);
            EinesDEscenes.Assignar(il, "moneda", imatgeMoneda);
            EinesDEscenes.Assignar(il, "spriteDeMoneda", monedaQueLevita);
            EinesDEscenes.Assignar(il, "spriteDeParticula", particula);
            // Les monedes que leviten, ja a l'escena: es poden moure, duplicar o esborrar a mà.
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            il.GenerarLesMonedes();
            return true;
        }

        private static RectTransform Capa(string nom, Transform pare)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(pare, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        private static void Imatge(RectTransform r, Sprite s)
        {
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        // El títol (a dalt) o el subtítol (just a sobre del total), traduït. Si ja hi
        // és un text amb aquest nom, només se li posa la traducció.
        private static bool Titol(Transform pare, string nom, string clau, TMP_Text total, float aDalt)
        {
            Transform existent = pare.Find(nom);
            TMP_Text t = existent != null ? existent.GetComponent<TMP_Text>() : null;
            if (t != null)
            {
                if (t.GetComponent<TextLocalitzat>() != null) return false;
                EinesDEscenes.Localitzat(t, clau);
                return true;
            }

            var go = new GameObject(nom, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, nom);
            var rt = (RectTransform)go.transform;
            rt.SetParent(pare, false);
            t = go.AddComponent<TextMeshProUGUI>();
            if (total != null) { t.font = total.font; t.color = total.color; }
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = false;
            if (aDalt > 0.5f)
            {
                rt.anchorMin = new Vector2(0.08f, 0.88f);
                rt.anchorMax = new Vector2(0.92f, 0.97f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                t.fontSize = 68;
            }
            else
            {
                // Just a sobre del total, amb la mateixa amplada.
                RectTransform r = total != null ? total.rectTransform : null;
                rt.anchorMin = r != null ? r.anchorMin : new Vector2(0.5f, 0.4f);
                rt.anchorMax = r != null ? r.anchorMax : new Vector2(0.5f, 0.4f);
                rt.pivot = r != null ? r.pivot : new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(r != null ? r.sizeDelta.x : 600f, 50f);
                rt.anchoredPosition = (r != null ? r.anchoredPosition : Vector2.zero) + Vector2.up * ((r != null ? r.rect.height : 100f) * 0.5f + 30f);
                t.fontSize = 34;
            }
            t.text = Game.Textos.T(clau);
            EinesDEscenes.Localitzat(t, clau);
            return true;
        }
    }
}
