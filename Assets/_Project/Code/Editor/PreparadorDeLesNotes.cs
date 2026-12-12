using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // Les notes del tauler de comandes (a l'escena oberta, MainScene), a la
    // plantilla de la nota que fa servir el PanellDeComandes:
    //  · Tot el que porta (paper, vora, textos, medalla, marca) va dins d'un
    //    objecte "Nota" amb el pivot a la xinxeta, que es balanceja en tocar-la
    //    (BalanceigDeNota); la xinxeta es queda fora, quieta i per sobre.
    //  · El text del nom del client, si no n'hi ha.
    // Només fa el que falta.
    public static class PreparadorDeLesNotes
    {
        private const string NomDeLaNota = "Nota";
        private const string NomDeLaXinxeta = "Xinxeta";

        [MenuItem("IdleFrogs/Cuina/Notes de comandes (balanceig i nom del client)")]
        public static void Preparar()
        {
            var panell = Object.FindObjectsByType<PanellDeComandes>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            var plantilla = panell != null ? new SerializedObject(panell).FindProperty("plantilla").objectReferenceValue as TargetaDeComanda : null;
            if (plantilla == null)
            {
                EditorUtility.DisplayDialog("Comandes", "Obre la MainScene primer (no hi ha cap PanellDeComandes amb plantilla).", "D'acord");
                return;
            }

            var informe = new List<string>();
            var arrel = (RectTransform)plantilla.transform;
            Transform xinxeta = arrel.Find(NomDeLaXinxeta);
            var nota = arrel.Find(NomDeLaNota) as RectTransform;

            if (nota == null)
            {
                var go = new GameObject(NomDeLaNota, typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, "Nota");
                nota = (RectTransform)go.transform;
                nota.SetParent(arrel, false);
                // Omple la nota, amb el pivot al centre de la xinxeta (o a dalt al mig).
                Vector2 pivot = new Vector2(0.5f, 0.92f);
                if (xinxeta is RectTransform x) pivot = (x.anchorMin + x.anchorMax) / 2f;
                nota.anchorMin = Vector2.zero;
                nota.anchorMax = Vector2.one;
                nota.pivot = pivot;
                nota.offsetMin = nota.offsetMax = Vector2.zero;
                nota.SetAsFirstSibling();

                // Tot el que hi havia, menys la xinxeta, a dins (en el mateix ordre).
                var fills = new List<Transform>();
                foreach (Transform t in arrel) if (t != nota && t != xinxeta) fills.Add(t);
                foreach (Transform t in fills) Undo.SetTransformParent(t, nota, "Nota");
                if (xinxeta != null) xinxeta.SetAsLastSibling();
                informe.Add("Nota (el paper i els textos), amb el pivot a la xinxeta");
            }

            var soTargeta = new SerializedObject(plantilla);
            if (soTargeta.FindProperty("textNom").objectReferenceValue == null)
            {
                var recompensa = soTargeta.FindProperty("textRecompensa").objectReferenceValue as TMP_Text;
                var go = new GameObject("TextNom", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, "Nom del client");
                var r = (RectTransform)go.transform;
                r.SetParent(nota, false);
                r.anchorMin = new Vector2(0.08f, 0.66f);
                r.anchorMax = new Vector2(0.92f, 0.82f);
                r.offsetMin = r.offsetMax = Vector2.zero;
                var t = go.AddComponent<TextMeshProUGUI>();
                if (recompensa != null) { t.font = recompensa.font; t.color = recompensa.color; t.fontSize = recompensa.fontSize * 0.8f; }
                t.enableAutoSizing = true;
                t.fontSizeMin = 12;
                t.fontSizeMax = recompensa != null ? recompensa.fontSize * 0.8f : 30;
                t.alignment = TextAlignmentOptions.Center;
                t.text = "Don Croac";
                t.raycastTarget = false;
                soTargeta.FindProperty("textNom").objectReferenceValue = t;
                informe.Add("Text del nom del client (a dalt del paper: mou-lo on vulguis)");
            }

            var balanceig = plantilla.GetComponent<BalanceigDeNota>();
            if (balanceig == null)
            {
                balanceig = Undo.AddComponent<BalanceigDeNota>(plantilla.gameObject);
                informe.Add("Balanceig en tocar-la");
            }
            var soBal = new SerializedObject(balanceig);
            if (soBal.FindProperty("nota").objectReferenceValue == null)
            {
                soBal.FindProperty("nota").objectReferenceValue = nota;
                soBal.ApplyModifiedProperties();
            }
            if (soTargeta.FindProperty("balanceig").objectReferenceValue == null)
                soTargeta.FindProperty("balanceig").objectReferenceValue = balanceig;
            soTargeta.ApplyModifiedProperties();

            Selection.activeGameObject = plantilla.gameObject;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Comandes",
                (informe.Count > 0 ? string.Join("\n", informe) : "Ja hi era tot.") +
                "\n\nLa plantilla (seleccionada) és la de totes les notes: posa el paper a Nota → Paper i la " +
                "xinxeta a Xinxeta. El balanceig es canvia al component BalanceigDeNota. Les medalles F…S, a " +
                "Resources/Cuina → Rangs → Medalla. Desa l'escena.", "D'acord");
        }
    }
}
