using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // Les pocions (x2, x10... durant un temps) i els sacs d'or (minuts d'ingressos),
    // objectes d'inventari:
    //  1. Els dibuixos (Art/Panels/Objectes) com a sprites.
    //  2. Resources/IconesDeRecompenses: gemes, monedes i sacs per al calendari.
    //  3. Els objectes (Resources/Objectes): una llista base i els que facin falta.
    //  4. El calendari i els productes que es compren (gemes o diners) passen a donar
    //     pocions i sacs en lloc del potenciador o les monedes al moment. Els de
    //     vídeo i els gratis no es toquen (s'apliquen al moment).
    //  5. Les caselles del calendari (UIGlobal): el dibuix i el numeret.
    // Es pot passar més d'un cop: només fa el que falta.
    public static class PreparadorDeLesPocions
    {
        private const string CarpetaDArt = "Assets/_Project/Art/Panels/Objectes/";
        private const string CarpetaDObjectes = "Assets/_Project/Resources/Objectes/";
        private const string RutaDIcones = "Assets/_Project/Resources/IconesDeRecompenses.asset";
        private const string RutaUIGlobal = "Assets/_Project/Resources/UIGlobal.prefab";

        // (multiplicador, minuts)
        private static readonly (double, double)[] PocionsBase =
            { (2, 5), (2, 30), (2, 120), (2, 240), (2, 480), (3, 60), (5, 20), (10, 5), (10, 60), (1000, 1) };
        private static readonly double[] SacsBase = { 5, 10, 30, 60, 120, 240, 360, 480, 720 };

        [MenuItem("IdleFrogs/Botiga/Pocions i sacs (i passar-hi el calendari i la botiga)")]
        public static void Preparar()
        {
            var informe = new List<string>();
            FerSprites();
            IconesDeRecompenses icones = Icones(informe);

            var objectes = new Dictionary<string, ObjecteDInventariSO>();
            foreach (ObjecteDInventariSO o in AssetDatabase.FindAssets("t:ObjecteDInventariSO")
                         .Select(g => AssetDatabase.LoadAssetAtPath<ObjecteDInventariSO>(AssetDatabase.GUIDToAssetPath(g))))
                if (o != null) objectes[o.name] = o;
            int abans = objectes.Count;
            foreach ((double m, double min) in PocionsBase) Pocio(objectes, icones, m, min);
            foreach (double min in SacsBase) Sac(objectes, icones, min);

            // El calendari i els productes que es paguen.
            CatalegDeBotiga cataleg = AssetDatabase.FindAssets("t:CatalegDeBotiga")
                .Select(g => AssetDatabase.LoadAssetAtPath<CatalegDeBotiga>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault();
            if (cataleg != null)
            {
                int dies = 0;
                foreach (DiaDelCalendari d in cataleg.mesInicial.Concat(cataleg.cicle))
                    if (d != null) dies += Convertir(d.recompenses, objectes, icones);
                if (dies > 0) { EditorUtility.SetDirty(cataleg); informe.Add($"Calendari: {dies} premis ara són pocions o sacs"); }

                foreach (ProducteDeBotiga p in cataleg.productes)
                {
                    if (p == null || p.pagament == TipusDePagament.Gratis || p.pagament == TipusDePagament.Anunci || p.obreElCalendari) continue;
                    int n = Convertir(p.recompenses, objectes, icones);
                    if (n == 0) continue;
                    EditorUtility.SetDirty(p);
                    informe.Add($"Botiga: {p.name} ara dona pocions o sacs");
                }
            }
            else informe.Add("No he trobat el CatalegDeBotiga");
            informe.Insert(0, $"Objectes: {objectes.Count} ({objectes.Count - abans} de nous) a {CarpetaDObjectes}");

            AssetDatabase.SaveAssets();
            Caselles(informe);

            EditorUtility.DisplayDialog("Pocions i sacs", string.Join("\n", informe) +
                "\n\nEls dibuixos són provisionals (Art/Panels/Objectes): canvia'ls quan vulguis, o l'Icona de cada objecte. " +
                "Per fer-ne un de nou: Create → IdleFrogs → Objecte d'inventari, a Resources/Objectes.", "D'acord");
        }

        private static void FerSprites()
        {
            foreach (string ruta in Directory.GetFiles(CarpetaDArt, "*.png"))
            {
                var imp = AssetImporter.GetAtPath(ruta.Replace('\\', '/')) as TextureImporter;
                if (imp == null || imp.textureType == TextureImporterType.Sprite) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
        }

        private static Sprite Dibuix(string ruta) => AssetDatabase.LoadAssetAtPath<Sprite>(ruta);

        private static IconesDeRecompenses Icones(List<string> informe)
        {
            var i = AssetDatabase.LoadAssetAtPath<IconesDeRecompenses>(RutaDIcones);
            if (i == null)
            {
                i = ScriptableObject.CreateInstance<IconesDeRecompenses>();
                AssetDatabase.CreateAsset(i, RutaDIcones);
                informe.Add("Resources/IconesDeRecompenses (posa-hi els dibuixos que falten: cofre, encarregat...)");
            }
            if (i.gemes == null) i.gemes = Dibuix("Assets/_Project/Art/Panels/icons/gema.png");
            if (i.doblers == null) i.doblers = Dibuix("Assets/_Project/Art/Panels/icons/moneda.png");
            if (i.sacPetit == null) i.sacPetit = Dibuix(CarpetaDArt + "Sac_Petit.png");
            if (i.sacMitja == null) i.sacMitja = Dibuix(CarpetaDArt + "Sac_Mitja.png");
            if (i.sacGran == null) i.sacGran = Dibuix(CarpetaDArt + "Sac_Gran.png");
            EditorUtility.SetDirty(i);
            return i;
        }

        private static string Temps(double minuts) => minuts % 60 == 0 ? $"{minuts / 60:0}h" : $"{minuts:0}m";

        private static ObjecteDInventariSO Pocio(Dictionary<string, ObjecteDInventariSO> tots, IconesDeRecompenses icones, double m, double minuts)
        {
            string nom = $"Pocio_x{m:0.##}_{Temps(minuts)}";
            if (tots.TryGetValue(nom, out ObjecteDInventariSO o)) return o;
            o = Nou(nom);
            o.tipus = TipusDObjecte.Pocio;
            o.multiplicador = m;
            o.minuts = minuts;
            // El dibuix del mateix multiplicador o, si no n'hi ha, el del més proper per sota.
            o.icona = Dibuix(CarpetaDArt + $"Pocio_x{m:0.##}.png");
            if (o.icona == null)
                foreach (double k in new double[] { 1000, 100, 10, 5, 3, 2 })
                    if (k <= m && (o.icona = Dibuix(CarpetaDArt + $"Pocio_x{k}.png")) != null) break;
            return Desar(tots, o);
        }

        private static ObjecteDInventariSO Sac(Dictionary<string, ObjecteDInventariSO> tots, IconesDeRecompenses icones, double minuts)
        {
            string nom = $"Sac_{Temps(minuts)}";
            if (tots.TryGetValue(nom, out ObjecteDInventariSO o)) return o;
            o = Nou(nom);
            o.tipus = TipusDObjecte.Sac;
            o.minuts = minuts;
            o.icona = icones.Sac(minuts);
            return Desar(tots, o);
        }

        private static ObjecteDInventariSO Nou(string nom)
        {
            var o = ScriptableObject.CreateInstance<ObjecteDInventariSO>();
            o.name = nom;
            o.id = nom;
            return o;
        }

        private static ObjecteDInventariSO Desar(Dictionary<string, ObjecteDInventariSO> tots, ObjecteDInventariSO o)
        {
            Directory.CreateDirectory(CarpetaDObjectes);
            AssetDatabase.CreateAsset(o, CarpetaDObjectes + o.name + ".asset");
            tots[o.name] = o;
            return o;
        }

        // Potenciador → poció; temps d'ingressos → sac. Quantes n'ha canviat.
        private static int Convertir(List<Recompensa> llista, Dictionary<string, ObjecteDInventariSO> tots, IconesDeRecompenses icones)
        {
            int n = 0;
            foreach (Recompensa r in llista)
            {
                if (r == null) continue;
                if (r.tipus == TipusDeRecompensa.Multiplicador)
                {
                    ObjecteDInventariSO o = Pocio(tots, icones, r.multiplicador, r.minuts);
                    if (r.minutsMaxims > 0 && o.minutsMaxims <= 0) { o.minutsMaxims = r.minutsMaxims; EditorUtility.SetDirty(o); }
                    r.objecte = o;
                    r.quantitat = 1;
                }
                else if (r.tipus == TipusDeRecompensa.TempsDIngressos)
                {
                    r.objecte = Sac(tots, icones, r.quantitat);
                    r.quantitat = 1;
                }
                else continue;
                r.tipus = TipusDeRecompensa.Objecte;
                n++;
            }
            return n;
        }

        // El dibuix i el numeret a la plantilla de les caselles del calendari.
        private static void Caselles(List<string> informe)
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(RutaUIGlobal);
            try
            {
                int fetes = 0;
                foreach (CasellaDelCalendari c in arrel.GetComponentsInChildren<CasellaDelCalendari>(true))
                {
                    var so = new SerializedObject(c);
                    if (so.FindProperty("icona").objectReferenceValue != null) continue;
                    var dia = so.FindProperty("textDia").objectReferenceValue as TMP_Text;

                    var icona = new GameObject("Icona", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    var ri = icona.rectTransform;
                    ri.SetParent(c.transform, false);
                    ri.anchorMin = new Vector2(0.14f, 0.06f);
                    ri.anchorMax = new Vector2(0.86f, 0.74f);
                    ri.offsetMin = ri.offsetMax = Vector2.zero;
                    icona.preserveAspect = true;
                    icona.raycastTarget = false;

                    TMP_Text numero = EinesDEscenes.Text("Numero", c.transform, 0.4f, 0.02f, 0.97f, 0.3f, "5m", 30,
                                                         new Color(0.33f, 0.05f, 0.05f), TextAlignmentOptions.BottomRight);
                    if (dia != null) numero.font = dia.font;
                    numero.fontStyle = FontStyles.Bold;

                    // El check, per sobre de tot.
                    var marca = so.FindProperty("marca").objectReferenceValue as GameObject;
                    if (marca != null) marca.transform.SetAsLastSibling();

                    so.FindProperty("icona").objectReferenceValue = icona;
                    so.FindProperty("textNumero").objectReferenceValue = numero;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    fetes++;
                }
                if (fetes > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(arrel, RutaUIGlobal);
                    informe.Add("Caselles del calendari: dibuix i numeret (UIGlobal → la plantilla: Icona i Numero)");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }
    }
}
