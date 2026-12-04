using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // La corba de la fila dels clients, editable a l'escena: cada punt és un
    // cercle que s'arrossega (amb el seu número), i a l'inspector es poden
    // afegir punts entre dos (per fer una S) o treure'n. El primer és on
    // apareixen els clients; l'últim, el davant de la fila.
    [CustomEditor(typeof(TaulellDeComandes))]
    public class EditorDelTaulellDeComandes : Editor
    {
        private static readonly Color ColorDelPunt = new Color(1f, 0.85f, 0.2f);
        private static readonly Color ColorDeLAparicio = new Color(0.9f, 0.25f, 0.2f);
        private static readonly Color ColorDelDavant = new Color(0.3f, 0.9f, 0.4f);

        private TaulellDeComandes Fila => (TaulellDeComandes)target;

        private void OnSceneGUI()
        {
            List<Transform> punts = Fila.Punts();
            var estil = new GUIStyle(EditorStyles.boldLabel) { normal = { textColor = Color.white } };
            for (int i = 0; i < punts.Count; i++)
            {
                Transform p = punts[i];
                float mida = HandleUtility.GetHandleSize(p.position) * 0.12f;
                Handles.color = i == 0 ? ColorDeLAparicio : i == punts.Count - 1 ? ColorDelDavant : ColorDelPunt;
                EditorGUI.BeginChangeCheck();
                Vector3 nova = Handles.FreeMoveHandle(p.position, mida, Vector3.zero, Handles.SphereHandleCap);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(p, "Moure el punt de la fila");
                    nova.z = p.position.z;
                    p.position = nova;
                }
                string nom = i == 0 ? $"{i + 1} (aparició)" : i == punts.Count - 1 ? $"{i + 1} (davant)" : (i + 1).ToString();
                Handles.Label(p.position + Vector3.up * mida * 2f, nom, estil);
            }
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Punts de la corba", EditorStyles.boldLabel);

            if (!Fila.PuntsSonElsFills)
            {
                EditorGUILayout.HelpBox("Els punts són al camp 'Punts': mou-los a l'escena. Per afegir-ne o treure'n " +
                                        "des d'aquí, buida el camp i fes-los fills d'aquest objecte.", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox("Arrossega els cercles a l'escena. Vermell: on apareixen i per on se'n tornen. " +
                                    "Verd: el davant de la fila. + afegeix un punt entre aquest i el següent.", MessageType.None);

            List<Transform> punts = Fila.Punts();
            for (int i = 0; i < punts.Count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    string nom = i == 0 ? "aparició" : i == punts.Count - 1 ? "davant" : string.Empty;
                    EditorGUILayout.LabelField($"{i + 1}  {nom}", GUILayout.Width(110));
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.ObjectField(punts[i], typeof(Transform), true);
                    EditorGUI.EndDisabledGroup();
                    EditorGUI.BeginDisabledGroup(i == punts.Count - 1);
                    if (GUILayout.Button("+", GUILayout.Width(26))) { Afegir(punts, i); GUIUtility.ExitGUI(); }
                    EditorGUI.EndDisabledGroup();
                    EditorGUI.BeginDisabledGroup(punts.Count <= 2);
                    if (GUILayout.Button("−", GUILayout.Width(26))) { Treure(punts[i]); GUIUtility.ExitGUI(); }
                    EditorGUI.EndDisabledGroup();
                }
            }

            if (GUILayout.Button("Afegir un punt entre cada parell")) Subdividir(punts);
        }

        // Un punt nou al mig del tram i → i+1, just darrere de l'i a la jerarquia.
        private void Afegir(List<Transform> punts, int i)
        {
            Transform a = punts[i], b = punts[i + 1];
            var go = new GameObject("Punt");
            Undo.RegisterCreatedObjectUndo(go, "Afegir un punt a la fila");
            go.transform.SetParent(Fila.transform, false);
            go.transform.position = (a.position + b.position) / 2f;
            go.transform.SetSiblingIndex(a.GetSiblingIndex() + 1);
            Renumerar();
            Selection.activeGameObject = Fila.gameObject;
        }

        private void Treure(Transform punt)
        {
            Undo.DestroyObjectImmediate(punt.gameObject);
            Renumerar();
        }

        private void Subdividir(List<Transform> punts)
        {
            for (int i = punts.Count - 2; i >= 0; i--) Afegir(punts, i);
        }

        // Els noms segueixen l'ordre: "Punt 1 (aparició)" … "Punt N (davant)".
        private void Renumerar()
        {
            List<Transform> punts = Fila.Punts();
            for (int i = 0; i < punts.Count; i++)
            {
                string nom = i == 0 ? "Punt 1 (aparició)" : i == punts.Count - 1 ? $"Punt {i + 1} (davant)" : $"Punt {i + 1}";
                if (punts[i].name == nom) continue;
                Undo.RecordObject(punts[i].gameObject, "Renumerar");
                punts[i].name = nom;
            }
            EditorUtility.SetDirty(Fila);
        }
    }
}
