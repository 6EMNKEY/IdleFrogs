using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // Els estils de text de la UI: cada estil és un fitxer (TipusDeText, a
    // "Assets/_Project/Estils de text") que es posa al component EstilDeText de
    // cada text. Aquí: la paleta (Resources/EstilUI), passar els 6 papers
    // d'abans a fitxers, i proposar/assignar un estil a cada text sense (en
    // assignar-los canvien la lletra i la mida; el color es queda el que tenen).
    public static class PreparadorDelsEstils
    {
        private const string RutaDeLEstil = "Assets/_Project/Resources/EstilUI.asset";
        private const string RutaDeLaLletra = "Assets/_Project/Art/Fonts/Fredoka/Fredoka-SemiBold SDF.asset";
        private const string RutaDelContorn = "Assets/_Project/Art/Fonts/Fredoka/Fredoka-SemiBold Atlas Contour.mat";
        private const string CarpetaDEstils = "Assets/_Project/Estils de text";

        private static string NomDelRol(RolDeText r)
        {
            switch (r)
            {
                case RolDeText.Titol: return "Títol";
                case RolDeText.Subtitol: return "Subtítol";
                case RolDeText.Boto: return "Botó";
                default: return r.ToString();
            }
        }

        // El fitxer d'estil d'un dels 6 papers d'abans (es crea amb els seus valors si no hi és).
        private static TipusDeText TipusDelRol(RolDeText r)
        {
            string ruta = $"{CarpetaDEstils}/{NomDelRol(r)}.asset";
            var t = AssetDatabase.LoadAssetAtPath<TipusDeText>(ruta);
            if (t != null) return t;
            if (!AssetDatabase.IsValidFolder(CarpetaDEstils)) AssetDatabase.CreateFolder("Assets/_Project", "Estils de text");
            EstilDeTextUI vell = Estil().De(r);
            t = ScriptableObject.CreateInstance<TipusDeText>();
            t.lletra = vell.lletra;
            t.material = vell.material;
            t.estil = vell.estil;
            t.mida = vell.mida;
            t.autoajust = vell.autoajust;
            t.midaMinima = vell.midaMinima;
            t.color = vell.color;
            AssetDatabase.CreateAsset(t, ruta);
            return t;
        }

        [MenuItem("IdleFrogs/UI/7. Passar els estils a fitxers (un per paper)")]
        public static void PassarAFitxers()
        {
            if (!EditorUtility.DisplayDialog("Estils en fitxers",
                    $"Es crearan els fitxers Títol, Subtítol, Cos, Petit, Botó i Xifra a \"{CarpetaDEstils}\" (amb els valors " +
                    "de Resources/EstilUI) i cada text que ja tenia paper apuntarà al seu fitxer, amb el color que té ara. " +
                    "Es desaran les escenes i UIGlobal. Has fet un commit abans?", "Endavant", "Cancel·lar"))
                return;
            foreach (RolDeText r in System.Enum.GetValues(typeof(RolDeText))) TipusDelRol(r);
            AssetDatabase.SaveAssets();
            var informe = new List<string>();
            PreparadorDeLaUI.PerTot((arrels, nom) =>
            {
                int n = 0;
                foreach (EstilDeText e in arrels.SelectMany(a => a.GetComponentsInChildren<EstilDeText>(true)))
                {
                    if (e.Estil != null) continue;
                    var so = new SerializedObject(e);
                    so.FindProperty("estil").objectReferenceValue = TipusDelRol(e.Rol);
                    so.ApplyModifiedPropertiesWithoutUndo();
                    n++;
                }
                if (n > 0) informe.Add($"{nom}: {n} textos");
                return n > 0;
            }, desar: true);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>(CarpetaDEstils);
            PreparadorDeLaUI.Mostrar("Estils en fitxers", informe, "Tots els textos ja tenien fitxer d'estil.");
        }

        [MenuItem("IdleFrogs/UI/4. Crear la paleta de la UI (Resources/EstilUI)")]
        public static void CrearLEstil()
        {
            EstilDeLaUI e = Estil();
            Selection.activeObject = e;
            EditorUtility.DisplayDialog("Estil de la UI",
                $"{RutaDeLEstil}: la paleta i les mides de panell (Disseny/GUIA_UI.md). Els estils de text són fitxers a " +
                $"\"{CarpetaDEstils}\" (IdleFrogs → UI → 7, i Create → IdleFrogs → Estil de text per fer-ne de nous).", "D'acord");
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
                TipusDeText tipus = TipusDelRol(rol);
                informe.Add($"{escena}/{Cami(t.transform)}: {t.fontSize:0} → {tipus.name} ({tipus.mida:0}){motiu}");
                if (!assignar) continue;
                // Sense fitxer, el component no fa res en afegir-lo; després, l'estil sense el color.
                var e = t.gameObject.AddComponent<EstilDeText>();
                e.Configurar(tipus, false);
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
            RolDeText millor = candidats.OrderBy(r => Mathf.Abs(TipusDelRol(r).mida - t.fontSize)).First();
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
