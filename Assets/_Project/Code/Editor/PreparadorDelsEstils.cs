using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // Els estils de text de la UI (Resources/EstilUI i EstilDeText): crear
    // l'asset, proposar a cada text el seu paper (títol, subtítol, cos...) i
    // posar-l'hi. En assignar-los només canvien la lletra i la mida (l'escala
    // comuna); el color es queda el que tenen (es pot activar a cada text).
    public static class PreparadorDelsEstils
    {
        private const string RutaDeLEstil = "Assets/_Project/Resources/EstilUI.asset";
        private const string RutaDeLaLletra = "Assets/_Project/Art/Fonts/Fredoka/Fredoka-SemiBold SDF.asset";
        private const string RutaDelContorn = "Assets/_Project/Art/Fonts/Fredoka/Fredoka-SemiBold Atlas Contour.mat";

        [MenuItem("IdleFrogs/UI/4. Crear l'estil de la UI (Resources/EstilUI)")]
        public static void CrearLEstil()
        {
            EstilDeLaUI e = Estil();
            Selection.activeObject = e;
            EditorUtility.DisplayDialog("Estil de la UI",
                $"{RutaDeLEstil}: els estils de text (Títol {e.titol.mida}, Subtítol {e.subtitol.mida}, Cos {e.cos.mida}, " +
                $"Petit {e.petit.mida}, Botó {e.boto.mida}, Xifra {e.xifra.mida}), la paleta i les mides de panell. " +
                "Són els mateixos que a Figma (Disseny/GUIA_UI.md).", "D'acord");
        }

        [MenuItem("IdleFrogs/UI/5a. Proposar estils als textos (només mira)")]
        public static void Proposar()
        {
            var informe = new List<string>();
            PreparadorDeLaUI.PerTot((arrels, nom) => { Recorrer(arrels, nom, informe, false); return false; }, desar: false);
            PreparadorDeLaUI.Mostrar("Estils proposats", informe, "Tots els textos ja tenen estil.");
        }

        [MenuItem("IdleFrogs/UI/5b. Assignar estils als textos")]
        public static void Assignar()
        {
            if (!EditorUtility.DisplayDialog("Assignar estils",
                    "A tots els textos de la UI sense estil se'ls posarà un paper (mira abans '5a. Proposar'): " +
                    "canviaran la lletra i la mida a l'escala comuna. Es desaran les escenes i UIGlobal. Has fet un commit?",
                    "Endavant", "Cancel·lar"))
                return;
            Estil();
            var informe = new List<string>();
            PreparadorDeLaUI.PerTot((arrels, nom) => Recorrer(arrels, nom, informe, true), desar: true);
            PreparadorDeLaUI.Mostrar("Estils assignats", informe, "Tots els textos ja tenien estil.");
        }

        // ---------------------------------------------------------------
        // Una vegada: tornar els colors que '5b' va canviar (Disseny/colors_dels_textos.json:
        // el color de git, o el del generador que va crear el text). Fitxer: fileID → color.
        // ---------------------------------------------------------------

        [System.Serializable] private class ColorDeText { public string fitxer; public long fileID; public float[] color; }
        [System.Serializable] private class Colors { public ColorDeText[] llista; }

        [MenuItem("IdleFrogs/UI/Recuperar els colors dels textos (una vegada)")]
        public static void RecuperarColors()
        {
            string ruta = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Disseny/colors_dels_textos.json");
            if (!System.IO.File.Exists(ruta)) { EditorUtility.DisplayDialog("Colors", "No trobo " + ruta, "D'acord"); return; }
            Colors colors = JsonUtility.FromJson<Colors>("{\"llista\":" + System.IO.File.ReadAllText(ruta) + "}");
            if (!UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string oberta = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            var informe = new List<string>();

            foreach (IGrouping<string, ColorDeText> perFitxer in colors.llista.GroupBy(c => c.fitxer))
            {
                var perId = perFitxer.ToDictionary(c => unchecked((ulong)c.fileID), c => c.color);
                int fets = 0;
                if (perFitxer.Key.EndsWith(".prefab"))
                {
                    foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(perFitxer.Key))
                        if (o is TMP_Text t && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(t, out string _, out long id) &&
                            perId.TryGetValue(unchecked((ulong)id), out float[] c))
                        {
                            t.color = new Color(c[0], c[1], c[2], c[3]);
                            EditorUtility.SetDirty(t);
                            fets++;
                        }
                    AssetDatabase.SaveAssets();
                }
                else
                {
                    var escena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(perFitxer.Key, UnityEditor.SceneManagement.OpenSceneMode.Single);
                    foreach (GameObject arrel in escena.GetRootGameObjects())
                        foreach (TMP_Text t in arrel.GetComponentsInChildren<TMP_Text>(true))
                            if (perId.TryGetValue(GlobalObjectId.GetGlobalObjectIdSlow(t).targetObjectId, out float[] c))
                            {
                                t.color = new Color(c[0], c[1], c[2], c[3]);
                                EditorUtility.SetDirty(t);
                                fets++;
                            }
                    if (fets > 0) UnityEditor.SceneManagement.EditorSceneManager.SaveScene(escena);
                }
                informe.Add($"{perFitxer.Key}: {fets} de {perFitxer.Count()} textos");
            }
            if (!string.IsNullOrEmpty(oberta)) UnityEditor.SceneManagement.EditorSceneManager.OpenScene(oberta);
            PreparadorDeLaUI.Mostrar("Colors recuperats", informe, "Res a fer.");
        }

        // Torna si n'ha assignat algun.
        private static bool Recorrer(GameObject[] arrels, string escena, List<string> informe, bool assignar)
        {
            EstilDeLaUI estil = Estil();
            bool canvi = false;
            foreach (TextMeshProUGUI t in arrels.SelectMany(a => a.GetComponentsInChildren<TextMeshProUGUI>(true)))
            {
                if (t.GetComponent<EstilDeText>() != null) continue;
                // Els de dins dels camps de text i dels desplegables els porta el seu control.
                if (t.GetComponentInParent<TMP_InputField>(true) != null || t.GetComponentInParent<TMP_Dropdown>(true) != null) continue;
                (RolDeText rol, string motiu) = Paper(t, estil);
                float nova = estil.De(rol).mida;
                informe.Add($"{escena}/{Cami(t.transform)}: {t.fontSize:0} → {rol} ({nova:0}){motiu}");
                if (!assignar) continue;
                var e = t.gameObject.AddComponent<EstilDeText>();
                e.Configurar(rol, false);
                e.Aplicar();
                EditorUtility.SetDirty(t);
                canvi = true;
            }
            return canvi;
        }

        // El paper que li toca: pel nom, per si és el text d'un botó, o per la mida més propera.
        private static (RolDeText, string) Paper(TMP_Text t, EstilDeLaUI e)
        {
            string nom = t.name.ToLowerInvariant();
            if (nom.Contains("titol") || nom.Contains("title")) return (RolDeText.Titol, " (pel nom)");
            if (nom.Contains("separador") || nom.Contains("subtitol")) return (RolDeText.Subtitol, " (pel nom)");
            Button b = t.GetComponentInParent<Button>(true);
            if (b != null && t.transform.parent == b.transform) return (RolDeText.Boto, " (text d'un botó)");
            if (t.fontSize >= 85f) return (RolDeText.Xifra, "");
            var candidats = new[] { RolDeText.Titol, RolDeText.Subtitol, RolDeText.Cos, RolDeText.Petit };
            RolDeText millor = candidats.OrderBy(r => Mathf.Abs(e.De(r).mida - t.fontSize)).First();
            return (millor, "");
        }

        private static string Cami(Transform t)
        {
            var parts = new List<string>();
            for (Transform x = t; x != null && parts.Count < 4; x = x.parent) parts.Add(x.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        // L'asset, i si no hi és es crea amb l'escala de partida (la lletra del joc, i el
        // contorn als títols, botons i xifres).
        private static EstilDeLaUI Estil()
        {
            var e = AssetDatabase.LoadAssetAtPath<EstilDeLaUI>(RutaDeLEstil);
            if (e != null) return e;
            e = ScriptableObject.CreateInstance<EstilDeLaUI>();
            var lletra = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaDeLaLletra);
            var contorn = AssetDatabase.LoadAssetAtPath<Material>(RutaDelContorn);
            foreach (RolDeText r in System.Enum.GetValues(typeof(RolDeText)))
            {
                EstilDeTextUI s = e.De(r);
                s.lletra = lletra;
                bool clar = r == RolDeText.Titol || r == RolDeText.Boto || r == RolDeText.Xifra;
                s.material = clar ? contorn : null;
                s.color = clar ? e.textClar : e.textFosc;
                s.autoajust = r != RolDeText.Xifra;
                s.midaMinima = Mathf.Round(s.mida * 0.6f);
            }
            AssetDatabase.CreateAsset(e, RutaDeLEstil);
            AssetDatabase.SaveAssets();
            return e;
        }
    }
}
