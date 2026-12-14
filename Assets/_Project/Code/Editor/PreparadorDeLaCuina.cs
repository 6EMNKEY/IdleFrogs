using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IdleFrogs.Game;
using IdleFrogs.UI;
using static IdleFrogs.EditorTools.EinesDEscenes;

namespace IdleFrogs.EditorTools
{
    // Munta la cuina i les comandes, amb l'escena del país oberta:
    //  - Resources/Cuina amb 10 ingredients i 6 plats (icones de mostra a Art/Cuina);
    //  - GestorDeLaCuina a Resources/Sistemes;
    //  - el primer país, 4 territoris;
    //  - als prefabs dels pantans, el toc a l'aigua (TocDelPanta) que obre el seu panell;
    //  - a l'escena: el panell del pantà, la cuina, les comandes, el botó de comandes
    //    del HUD, el taulell amb els clients i l'efecte dels ingredients;
    //  - a UIGlobal: el panell d'inventari (l'obre el botó del mapa).
    public static class PreparadorDeLaCuina
    {
        private const string Art = "Assets/_Project/Art/Cuina";
        private const string Dades = "Assets/_Project/Data/Cuina";
        private const string Config = "Assets/_Project/Resources/Cuina.asset";
        private const string UIGlobal = "Assets/_Project/Resources/UIGlobal.prefab";

        private static readonly Color Taronja = new Color(0.95f, 0.55f, 0.15f);

        [MenuItem("IdleFrogs/Cuina/Muntar la cuina i les comandes")]
        public static void Muntar()
        {
            var tenda = Object.FindFirstObjectByType<Tenda>(FindObjectsInactive.Include);
            if (tenda == null)
            {
                EditorUtility.DisplayDialog("Cuina", "Obre l'escena del país (MainScene) primer.", "D'acord");
                return;
            }
            var informe = new List<string>();

            PrepararLArt();
            CrearElsDades(informe, false);
            AfegirASistemes<GestorDeLaCuina>();
            QuatreTerritoris(informe);
            TocsAlsPantans(informe);
            BombollaAlsPantans(informe);
            BotonsDeLaBarrera(informe);
            IconaDelBotoDHabilitat(informe);
            IconesDHabilitat(informe);
            InventariAUIGlobal(informe);
            CalendariAUIGlobal(informe);
            CadenaAUIGlobal(informe);
            CompteAUIGlobal(informe);
            PrivacitatIComentarisAUIGlobal(informe);
            Escena(tenda, informe);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("PreparadorDeLaCuina:\n- " + string.Join("\n- ", informe));
            EditorUtility.DisplayDialog("Cuina", string.Join("\n", informe) +
                "\n\nSelecciona TaulellDeComandes i mou els seus punts: és la corba de la fila (el primer, on apareixen; l'últim, el davant). Després desa l'escena.", "D'acord");
        }

        // ---------------------------------------------------------------
        // Ingredients, plats i config
        // ---------------------------------------------------------------

        // Els valors de simulador_cuina.py, a sobre dels que hi hagi (ingredients,
        // plats i equilibri de Resources/Cuina). Només si ho demanes: muntar la
        // cuina no toca mai els assets que ja existeixen.
        [MenuItem("IdleFrogs/Cuina/Tornar als valors del simulador (sobreescriu)")]
        public static void ValorsDelSimulador()
        {
            if (!EditorUtility.DisplayDialog("Cuina",
                    "Això sobreescriu els temps de les mosques, les receptes dels plats i l'equilibri de " +
                    "Resources/Cuina (k, prima, rebost, comandes) amb els del simulador. Els canvis que hi hagis fet a mà es perden.",
                    "Sobreescriure", "Cancel·lar"))
                return;
            var informe = new List<string>();
            CrearElsDades(informe, true);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Cuina", string.Join("\n", informe), "D'acord");
        }

        // sobreescriure = false: només s'omplen els assets nous (els que ja hi
        // són, amb els teus valors, no es toquen; la icona, només si no en tenen).
        private static void CrearElsDades(List<string> informe, bool sobreescriure)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (imp == null || imp.textureType == TextureImporterType.Sprite) continue;
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }

            // El primer pantà del primer territori no en caça cap (és com
            // abans: tot diners); la primera mosca, des del segon.
            // Temps de caça (al mig), a l'estil de Hay Day: les primeres, minuts; les
            // rares, hores. No sempre puja: una de més endins pot ser més ràpida.
            (string id, string en, string es, string ca, Color c, int t, int p, float s)[] ings =
            {
                // La primera de debò (art de Krita): el blat, per al pa. Substitueix la blava.
                ("ing_blat", "Corn fly", "Mosca de maíz", "Mosca de blat", new Color(0.96f, 0.76f, 0.15f), 0, 1, 60),
                // La mosca d'ou (art de Krita) substitueix la vermella. Des del cinquè pantà.
                ("ing_ou", "Egg fly", "Mosca de huevo", "Mosca d'ou", new Color(0.93f, 0.66f, 0.36f), 0, 4, 3 * 60),
                ("ing_verda", "Green fly", "Mosca verde", "Mosca verda", new Color(0.27f, 0.7f, 0.27f), 0, 9, 5 * 60),   // des del pantà 10
                ("ing_mosquit", "Mosquito", "Mosquito", "Mosquit", new Color(0.6f, 0.6f, 0.63f), 0, 14, 12 * 60),   // des del pantà 15
                ("ing_libellula", "Dragonfly", "Libélula", "Libèl·lula", new Color(0.16f, 0.78f, 0.82f), 0, 21, 25 * 60),   // des del pantà 22
                ("ing_escarabat", "Beetle", "Escarabajo", "Escarabat", new Color(0.47f, 0.31f, 0.16f), 1, 0, 8 * 60),
                ("ing_cuc_llum", "Firefly", "Luciérnaga", "Cuc de llum", new Color(0.94f, 0.86f, 0.24f), 1, 4, 40 * 60),
                ("ing_papallona", "Butterfly", "Mariposa", "Papallona", new Color(0.94f, 0.51f, 0.78f), 1, 8, 90 * 60),
                ("ing_abella", "Bee", "Abeja", "Abella", new Color(0.96f, 0.63f, 0.16f), 1, 12, 30 * 60),
                ("ing_grill", "Cricket", "Grillo", "Grill", new Color(0.16f, 0.43f, 0.2f), 1, 17, 2 * 3600),
            };
            var ingredients = new Dictionary<string, IngredientSO>();
            foreach (var x in ings)
            {
                string ruta = $"{Dades}/Ingredients/{x.id}.asset";
                bool omplir = sobreescriure || AssetDatabase.LoadAssetAtPath<IngredientSO>(ruta) == null;
                IngredientSO so = Asset<IngredientSO>(ruta);
                if (omplir)
                {
                    so.id = x.id;
                    so.nom = new TextTraduit { angles = x.en, castella = x.es, catala = x.ca };
                    so.color = x.c;
                    so.territori = x.t;
                    so.pantaMinim = x.p;
                    so.segonsDeCaca = x.s;
                }
                if (so.icona == null) so.icona = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{x.id}.png");
                EditorUtility.SetDirty(so);
                ingredients[x.id] = so;
            }

            // Plats de més ingredients i amb temps de cuina de debò (minuts). La
            // mosca verda surt a tres plats: és el coll d'ampolla, cal dedicar-hi
            // més pantans. Més llargs, encallarien les comandes amb un sol fogó
            // (simulador_cuina.py).
            (string id, string en, string es, string ca, (string, int)[] recepta, float s)[] plats =
            {
                // El primer de debò: 3 mosques de blat, 2 min.
                ("plat_pa", "Bread", "Pan", "Pa", new[] { ("ing_blat", 3) }, 2 * 60),
                // El segon de debò (substitueix la broqueta): 2 de blat i 1 ou.
                ("plat_torrada", "Egg toast", "Tostada con huevo", "Torrada amb ou", new[] { ("ing_blat", 2), ("ing_ou", 1) }, 90),
                ("plat_amanida", "Mosquito salad", "Ensalada de mosquitos", "Amanida de mosquits", new[] { ("ing_mosquit", 2), ("ing_verda", 3) }, 5 * 60),
                ("plat_sopa", "Dragonfly soup", "Sopa de libélula", "Sopa de libèl·lula", new[] { ("ing_libellula", 1), ("ing_verda", 2), ("ing_blat", 2) }, 10 * 60),
                ("plat_taco", "Beetle taco", "Taco de escarabajo", "Taco d'escarabat", new[] { ("ing_escarabat", 2), ("ing_ou", 2) }, 6 * 60),
                ("plat_pastis", "Firefly pie", "Pastel de luciérnaga", "Pastís de cuc de llum", new[] { ("ing_cuc_llum", 3), ("ing_abella", 2) }, 20 * 60),
                ("plat_hamburguesa", "Cricket burger", "Hamburguesa de grillo", "Hamburguesa de grill", new[] { ("ing_grill", 2), ("ing_papallona", 1), ("ing_verda", 2) }, 40 * 60),
            };
            var llistaDePlats = new List<PlatSO>();
            foreach (var x in plats)
            {
                string ruta = $"{Dades}/Plats/{x.id}.asset";
                bool omplir = sobreescriure || AssetDatabase.LoadAssetAtPath<PlatSO>(ruta) == null;
                PlatSO so = Asset<PlatSO>(ruta);
                if (omplir)
                {
                    so.id = x.id;
                    so.nom = new TextTraduit { angles = x.en, castella = x.es, catala = x.ca };
                    so.segonsDeCuina = x.s;
                    so.ingredients = x.recepta.Select(r => new QuantitatDIngredient { ingredient = ingredients[r.Item1], quantitat = r.Item2 }).ToList();
                    so.color = ingredients[x.recepta[0].Item1].color;
                }
                if (so.icona == null) so.icona = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{x.id}.png");
                EditorUtility.SetDirty(so);
                llistaDePlats.Add(so);
            }

            bool configNova = AssetDatabase.LoadAssetAtPath<CuinaConfigSO>(Config) == null;
            CuinaConfigSO config = Asset<CuinaConfigSO>(Config);
            // Les llistes: buides (o si es demana), senceres; si no, només s'hi
            // afegeixen les mosques i els plats nous del generador.
            List<IngredientSO> totsElsIngredients = ings.Select(x => ingredients[x.id]).ToList();
            if (sobreescriure || config.ingredients == null || config.ingredients.Count == 0)
                config.ingredients = totsElsIngredients;
            else
                foreach (IngredientSO nou in AfegirLesQueFalten(config.ingredients, totsElsIngredients))
                    informe.Add($"Resources/Cuina: ingredient nou, {nou.name}");
            if (sobreescriure || config.plats == null || config.plats.Count == 0)
                config.plats = llistaDePlats;
            else
                foreach (PlatSO nou in AfegirLesQueFalten(config.plats, llistaDePlats))
                    informe.Add($"Resources/Cuina: plat nou, {nou.name}");
            if (sobreescriure || configNova) ValorsDEquilibri(config);
            EditorUtility.SetDirty(config);
            informe.Add(sobreescriure
                ? $"Resources/Cuina i els seus {config.ingredients.Count} ingredients i {config.plats.Count} plats: valors del simulador"
                : $"Resources/Cuina: {config.ingredients.Count} ingredients i {config.plats.Count} plats (els que ja hi eren, sense tocar)");
        }

        // Les que el generador coneix i la llista encara no té, al lloc que els
        // toca (just darrere de la que tenen davant). Les que ja hi són, ni
        // es toquen ni es mouen. Torna les afegides.
        private static List<T> AfegirLesQueFalten<T>(List<T> llista, List<T> enOrdre) where T : Object
        {
            var afegides = new List<T>();
            for (int i = 0; i < enOrdre.Count; i++)
            {
                if (enOrdre[i] == null || llista.Contains(enOrdre[i])) continue;
                int on = 0;
                for (int j = i - 1; j >= 0; j--)
                {
                    int k = llista.IndexOf(enOrdre[j]);
                    if (k >= 0) { on = k + 1; break; }
                }
                llista.Insert(on, enOrdre[i]);
                afegides.Add(enOrdre[i]);
            }
            return afegides;
        }

        // L'equilibri que surt de simulador_cuina.py (5 des 2026).
        private static void ValorsDEquilibri(CuinaConfigSO config)
        {
            config.capacitatDelInventari = 100;
            config.ingredientsFora = false;
            config.rebostPerNivell = 25;
            config.nivellsDelRebost = 0;
            config.segonsDIngressosPerAmpliar = 600;
            config.creixementDelPreuDelRebost = 1.5;
            config.segonsMinimsPerLinia = 240;
            config.segonsMaximsPerLinia = 900;
            config.segonsMaximsDeFacil = 300;
            config.quantitatPerPantaFacilPerTram = new[] { 2, 3, 4 };
            config.quantitatMaxima = 40;
            config.quantitatMaximaDificil = 5;
            config.quantitatMaximaDePlat = 3;
            config.probabilitatDePlat = 0.3f;
            config.segonsDeProduccioPerSegonDeFeina = 1.5;
            config.primaDePlat = 2;
            config.pantansPerClient = new[] { 1, 2, 4, 6, 8, 11, 14, 18, 23 };
        }

        private static void QuatreTerritoris(List<string> informe)
        {
            var sistemes = Resources.Load<GameObject>("Sistemes");
            var g = sistemes != null ? sistemes.GetComponentInChildren<GestorDePaisos>(true) : null;
            PaisSO primer = g != null && g.Paisos != null ? g.Paisos.FirstOrDefault(p => p != null && !p.esCiutatComercial) : null;
            if (primer == null) return;
            primer.territoris = 4;
            EditorUtility.SetDirty(primer);
            informe.Add($"{primer.NomVisible}: 4 territoris");
        }

        // El botonet d'activar l'habilitat dels encarregats: un fill de cada
        // silueta (es pot moure i editar al prefab): un cercle que es pinta del
        // color de la raresa, amb l'espurna. Als prefabs i a l'escena (tren).
        private static void IconaDelBotoDHabilitat(List<string> informe)
        {
            string rutaDelFons = ArtUI + "icons/BotoHabilitat.png";
            var imp = AssetImporter.GetAtPath(rutaDelFons) as TextureImporter;
            if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            Sprite fons = AssetDatabase.LoadAssetAtPath<Sprite>(rutaDelFons);
            Sprite espurna = ArtDePanell("icons/espurna.png");
            if (fons == null) return;

            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (prefab == null || prefab.GetComponentInChildren<SiluetaDEncarregat>(true) == null) continue;
                GameObject contingut = PrefabUtility.LoadPrefabContents(ruta);
                try
                {
                    bool canvi = false;
                    foreach (SiluetaDEncarregat sil in contingut.GetComponentsInChildren<SiluetaDEncarregat>(true))
                        if (FerBotoDHabilitat(sil, fons, espurna)) { canvi = true; n++; }
                    if (canvi) PrefabUtility.SaveAsPrefabAsset(contingut, ruta);
                }
                finally { PrefabUtility.UnloadPrefabContents(contingut); }
            }
            // Les de l'escena que no són d'un prefab (el tren, l'estació).
            foreach (SiluetaDEncarregat sil in Object.FindObjectsByType<SiluetaDEncarregat>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (PrefabUtility.IsPartOfPrefabInstance(sil)) continue;
                if (FerBotoDHabilitat(sil, fons, espurna)) n++;
            }
            if (n > 0) informe.Add($"Encarregats: botó d'habilitat editable (BotoDHabilitat, fill de la silueta) a {n} llocs");
        }

        // La icona de cada habilitat (segons l'efecte), a la llista del panell
        // d'encarregats; el botó de sobre de l'encarregat també la fa servir.
        // Només si la llista encara no en té cap (si les has posat tu, no es toquen).
        [MenuItem("IdleFrogs/Encarregats/Icones d'habilitat")]
        public static void IconesDHabilitatDelMenu()
        {
            var informe = new List<string>();
            IconesDHabilitat(informe);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Encarregats", informe.Count > 0 ? string.Join("\n", informe) : "La llista ja té icones: no es toca.", "D'acord");
        }

        private static void IconesDHabilitat(List<string> informe)
        {
            var panell = Object.FindFirstObjectByType<PanellDEncarregats>(FindObjectsInactive.Include);
            if (panell == null) return;
            var so = new SerializedObject(panell);
            SerializedProperty llista = so.FindProperty("iconesDHabilitat");
            for (int i = 0; i < llista.arraySize; i++)
                if (llista.GetArrayElementAtIndex(i).FindPropertyRelative("icona").objectReferenceValue != null) return;

            (TipusDEfecte efecte, string ruta)[] icones =
            {
                (TipusDEfecte.VelocitatDeTreball, "icons/Velocitat.png"),
                (TipusDEfecte.VelocitatDeMoviment, "icons/granotacorrent.png"),
                (TipusDEfecte.Capacitat, "icons/IconaCarrega.png"),
                (TipusDEfecte.ReduccioDeCost, "icons/moneda.png"),
            };
            llista.arraySize = icones.Length;
            for (int i = 0; i < icones.Length; i++)
            {
                SerializedProperty e = llista.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("lloc").enumValueIndex = (int)TipusDeLloc.Panta;
                e.FindPropertyRelative("efecte").enumValueIndex = (int)icones[i].efecte;
                e.FindPropertyRelative("icona").objectReferenceValue = ArtDePanell(icones[i].ruta);
            }
            so.ApplyModifiedProperties();
            informe.Add("Encarregats: icones d'habilitat (velocitat, moviment, càrrega, cost) al panell i als botons");
        }

        private static bool FerBotoDHabilitat(SiluetaDEncarregat sil, Sprite fons, Sprite icona)
        {
            var so = new SerializedObject(sil);
            if (so.FindProperty("botoDHabilitat").objectReferenceValue != null) return false;
            SpriteRenderer retrat = sil.GetComponent<SpriteRenderer>();

            var go = new GameObject("BotoDHabilitat");
            go.transform.SetParent(sil.transform, false);
            var f = go.AddComponent<SpriteRenderer>();
            f.sprite = fons;
            if (retrat != null) { f.sortingLayerID = retrat.sortingLayerID; f.sortingOrder = retrat.sortingOrder + 5; }
            if (icona != null)
            {
                var ic = new GameObject("Icona").AddComponent<SpriteRenderer>();
                ic.transform.SetParent(go.transform, false);
                ic.sprite = icona;
                ic.sortingLayerID = f.sortingLayerID;
                ic.sortingOrder = f.sortingOrder + 1;
                float m = icona.bounds.size.y > 0 ? 0.7f * fons.bounds.size.y / icona.bounds.size.y : 1f;
                ic.transform.localScale = Vector3.one * m;
            }
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = fons.bounds.extents.x;
            go.AddComponent<BotoDHabilitatAlMon>();

            // 0,6 unitats del món, una mica per sobre del dibuix.
            float dalt = retrat != null && retrat.sprite != null ? retrat.sprite.bounds.max.y : 1f;
            Vector3 e = sil.transform.lossyScale;
            float mida = 0.6f / Mathf.Max(0.01f, fons.bounds.size.y);
            go.transform.localScale = new Vector3(mida / Mathf.Max(0.01f, e.x), mida / Mathf.Max(0.01f, e.y), 1f);
            go.transform.localPosition = new Vector3(0f, dalt + 0.3f / Mathf.Max(0.01f, e.y), 0f);
            go.SetActive(false);

            so.FindProperty("botoDHabilitat").objectReferenceValue = go;
            so.FindProperty("fonsDelBotoDHabilitat").objectReferenceValue = f;
            if (icona != null) so.FindProperty("iconaDelBoto").objectReferenceValue = icona;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (!PrefabUtility.IsPartOfPrefabAsset(sil)) Undo.RegisterCreatedObjectUndo(go, "Botó d'habilitat");
            return true;
        }

        // ---------------------------------------------------------------
        // La barrera: acabar-la amb gemes o treure-li 15 min amb un vídeo
        // ---------------------------------------------------------------

        private const string PrefabDeLaBarrera = "Assets/_Project/Prefabs/Game/Barrera/Barrera.prefab";

        [MenuItem("IdleFrogs/Barreres/Botons d'acabar (gemes i vídeo)")]
        public static void BotonsDeLaBarreraDelMenu()
        {
            var informe = new List<string>();
            PrepararLArt();
            BotonsDeLaBarrera(informe);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Barrera", informe.Count > 0 ? string.Join("\n", informe) : "Ja hi eren.", "D'acord");
        }

        // Dos botons sota el compte enrere, dins de la roca (marxen amb ella):
        // a l'esquerra el de gemes, a la dreta el del vídeo. Només es veuen
        // mentre compta; es poden moure i canviar al prefab.
        private static void BotonsDeLaBarrera(List<string> informe)
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(PrefabDeLaBarrera);
            try
            {
                Barrera barrera = arrel.GetComponent<Barrera>();
                BotoDeBarrera boto = arrel.GetComponentInChildren<BotoDeBarrera>(true);
                if (barrera == null || boto == null) return;

                bool canvi = false;
                Transform pare = boto.transform.parent != null ? boto.transform.parent : arrel.transform;
                TMP_Text model = boto.GetComponentInChildren<TMP_Text>(true);
                Vector3 centre = boto.transform.position;
                if (arrel.GetComponentInChildren<BotoDeGemesDeBarrera>(true) == null)
                {
                    BotoDeBarreraAlMon<BotoDeGemesDeBarrera>("BotoGemesBarrera", pare, centre + new Vector3(-0.95f, -0.9f, 0f),
                        ArtDePanell("Buttons/BotoTaronja.png"), Taronja, "60", model);
                    canvi = true;
                }
                if (arrel.GetComponentInChildren<BotoDAnunciDeBarrera>(true) == null)
                {
                    var sb = new SerializedObject(barrera);
                    sb.FindProperty("minutsPerAnunci").floatValue = 15f;
                    sb.ApplyModifiedPropertiesWithoutUndo();
                    BotoDeBarreraAlMon<BotoDAnunciDeBarrera>("BotoVideoBarrera", pare, centre + new Vector3(0.95f, -0.9f, 0f),
                        ArtDePanell("Buttons/Boto Millora.png"), BotoVerd, "Video -15m", model);
                    canvi = true;
                }
                if (canvi) PrefabUtility.SaveAsPrefabAsset(arrel, PrefabDeLaBarrera);
                if (canvi) informe.Add("Barrera: botons d'acabar amb gemes i de vídeo (-15 min) sota el compte enrere");
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }

        // Un botó al món: el dibuix (estirat a 1,6 x 0,6), el text a sobre i el collider.
        private static void BotoDeBarreraAlMon<T>(string nom, Transform pare, Vector3 lloc, Sprite dibuix, Color color,
                                                  string text, TMP_Text model) where T : Component
        {
            var mida = new Vector2(1.6f, 0.6f);
            var go = new GameObject(nom);
            go.transform.SetParent(pare, false);
            go.transform.position = lloc;
            Vector3 e = pare.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, e.x), 1f / Mathf.Max(0.01f, e.y), 1f);

            var fons = new GameObject("Fons").AddComponent<SpriteRenderer>();
            fons.transform.SetParent(go.transform, false);
            fons.sprite = dibuix != null ? dibuix : Rodona;
            fons.color = dibuix != null ? Color.white : color;
            fons.sortingOrder = 5;
            Vector2 s = fons.sprite.bounds.size;
            fons.transform.localScale = new Vector3(mida.x / Mathf.Max(0.01f, s.x), mida.y / Mathf.Max(0.01f, s.y), 1f);

            var t = new GameObject("Text").AddComponent<TextMeshPro>();
            t.transform.SetParent(go.transform, false);
            t.rectTransform.sizeDelta = new Vector2(mida.x * 0.9f, mida.y * 0.8f);
            if (model != null) { t.font = model.font; t.fontSharedMaterial = model.fontSharedMaterial; }
            t.text = text;
            t.enableAutoSizing = true;
            t.fontSizeMin = 0.5f;
            t.fontSizeMax = 7f;
            t.fontStyle = FontStyles.Bold;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Center;
            t.sortingOrder = 6;

            go.AddComponent<BoxCollider2D>().size = mida;
            go.AddComponent<T>();
        }

        // La bombolla de la cistella, dins del prefab del pantà (editable): a
        // la dreta de la cistella, dins de Contingut (només es veu comprat).
        private static void BombollaAlsPantans(List<string> informe)
        {
            const string ruta_ = "Assets/_Project/Art/Cuina/BombollaDeCaca.png";
            var imp = AssetImporter.GetAtPath(ruta_) as TextureImporter;
            if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.spriteImportMode != SpriteImportMode.Single))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            Sprite dibuix = AssetDatabase.LoadAssetAtPath<Sprite>(ruta_);
            if (dibuix == null) return;

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (prefab == null || prefab.GetComponentInChildren<Panta>(true) == null) continue;
                GameObject contingut = PrefabUtility.LoadPrefabContents(ruta);
                try
                {
                    int n = 0;
                    foreach (Panta p in contingut.GetComponentsInChildren<Panta>(true))
                        if (FerBombollaDeCaca(p, dibuix)) n++;
                    if (n > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(contingut, ruta);
                        informe.Add($"{System.IO.Path.GetFileNameWithoutExtension(ruta)}: la bombolla de caça (BombollaDeCaca), editable");
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(contingut); }
            }
        }

        private static bool FerBombollaDeCaca(Panta p, Sprite dibuix)
        {
            var so = new SerializedObject(p);
            if (so.FindProperty("bombollaDeCaca").objectReferenceValue != null) return false;
            var cont = so.FindProperty("contingut").objectReferenceValue as GameObject;
            var cistella = so.FindProperty("renderitzadorDeCapsa").objectReferenceValue as SpriteRenderer;
            Transform pare = cont != null ? cont.transform : p.transform;

            var go = new GameObject("BombollaDeCaca");
            go.transform.SetParent(pare, false);
            var fons = go.AddComponent<SpriteRenderer>();
            fons.sprite = dibuix;
            fons.sortingOrder = 72;
            var ic = new GameObject("Icona").AddComponent<SpriteRenderer>();
            ic.transform.SetParent(go.transform, false);
            ic.sortingOrder = 73;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = dibuix.bounds.size;
            col.offset = dibuix.bounds.center;
            go.AddComponent<TocDeLaBombolla>();
            var b = go.AddComponent<BombollaDeCaca>();
            var sb = new SerializedObject(b);
            sb.FindProperty("fons").objectReferenceValue = fons;
            sb.FindProperty("icona").objectReferenceValue = ic;
            sb.ApplyModifiedPropertiesWithoutUndo();

            // 1,15 unitats d'alt, amb la punta tocant la vora dreta de la cistella.
            float escala = 1.15f / Mathf.Max(0.01f, dibuix.bounds.size.y);
            Vector3 e = pare.lossyScale;
            go.transform.localScale = new Vector3(escala / Mathf.Max(0.01f, e.x), escala / Mathf.Max(0.01f, e.y), 1f);
            // (Amb el transform i no amb renderer.bounds: amb Contingut apagat, els bounds són zero.)
            Vector3 lloc = p.transform.position;
            if (cistella != null && cistella.sprite != null)
            {
                Bounds sb_ = cistella.sprite.bounds;
                Vector3 dreta = cistella.transform.TransformPoint(new Vector3(sb_.max.x, sb_.center.y, 0f));
                lloc = new Vector3(dreta.x + 0.05f - dibuix.bounds.min.x * escala, dreta.y, cistella.transform.position.z);
            }
            go.transform.position = lloc;
            go.SetActive(false);

            so.FindProperty("bombollaDeCaca").objectReferenceValue = go;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        // L'aigua de cada pantà, tocable (sota les granotes i els botons).
        private static void TocsAlsPantans(List<string> informe)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                if (prefab == null || prefab.GetComponentInChildren<Panta>(true) == null) continue;
                GameObject contingut = PrefabUtility.LoadPrefabContents(ruta);
                try
                {
                    int n = 0;
                    foreach (Panta p in contingut.GetComponentsInChildren<Panta>(true))
                    {
                        var fons = new SerializedObject(p).FindProperty("renderitzadorDeFons").objectReferenceValue as SpriteRenderer;
                        if (fons == null || fons.GetComponent<TocDelPanta>() != null) continue;
                        if (fons.GetComponent<Collider2D>() == null)
                        {
                            var box = fons.gameObject.AddComponent<BoxCollider2D>();
                            if (fons.sprite != null) { box.size = fons.sprite.bounds.size; box.offset = fons.sprite.bounds.center; }
                        }
                        fons.gameObject.AddComponent<TocDelPanta>();
                        n++;
                    }
                    if (n > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(contingut, ruta);
                        informe.Add($"{System.IO.Path.GetFileNameWithoutExtension(ruta)}: toc a l'aigua");
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(contingut); }
            }
        }

        // ---------------------------------------------------------------
        // L'escena del país
        // ---------------------------------------------------------------

        // Congelat: el que ja hi és no es toca mai (s'hi pot posar l'art a mà).
        // Només es crea el que falta; per refer-ne una peça, esborra-la i torna-hi.
        // A qualsevol fondària: els canvas poden ser dins de carpetes (UI/Panells...).
        private static GameObject ALEscena(string nom)
        {
            foreach (GameObject g in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (g.name == nom) return g;
                Transform t = EinesDEscenes.TrobarFill(g.transform, nom);
                if (t != null) return t.gameObject;
            }
            return null;
        }

        private static void Escena(Tenda tenda, List<string> informe)
        {
            // La fila es conserva (els seus punts els has col·locat tu), menys
            // la d'abans, que era una filera de llocs i no una corba.
            GameObject filaVella = GameObject.Find("TaulellDeComandes");
            if (filaVella != null && filaVella.transform.Find("Lloc 1") != null)
            {
                Undo.DestroyObjectImmediate(filaVella);
                filaVella = null;
            }

            if (ALEscena("CanvasCuina") == null)
            {
                Transform canvas = NouCanvas("CanvasCuina", 10, null);
                Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Cuina");
                PanellDelPanta(canvas);
                PanellDeCuina(canvas);
                PanellDeComandes(canvas);
                informe.Add("CanvasCuina: panell del pantà, cuina i comandes");
            }
            else informe.Add("CanvasCuina: es conserva com l'has deixat");
            // El ventall, al seu canvas: si ja hi és (i potser l'has retocat), no es toca.
            if (Object.FindFirstObjectByType<VentallDeComanda>(FindObjectsInactive.Include) == null)
            {
                Transform canvasDelVentall = NouCanvas("CanvasVentall", 11, null);
                Undo.RegisterCreatedObjectUndo(canvasDelVentall.gameObject, "Ventall");
                Ventall(canvasDelVentall);
                informe.Add("CanvasVentall: el ventall dels clients (editable: muntar la cuina ja no el refà)");
            }
            else informe.Add("CanvasVentall: el ventall es conserva com l'has deixat");
            LlocsDelVentall(informe);
            if (ALEscena("CanvasGuiaCuina") == null)
            {
                Guia();
                informe.Add("CanvasGuiaCuina: la guia del panell del pantà i del primer client");
            }

            // El botó de comandes, al costat del de la botiga.
            var botiga = Object.FindObjectsByType<BotoDePanellGlobal>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(b => new SerializedObject(b).FindProperty("accio").enumValueIndex == (int)AccioDeBoto.Botiga);
            if (botiga != null)
            {
                var ref_ = (RectTransform)botiga.transform;
                Transform anterior = botiga.transform.parent.Find("BotoComandes");
                RectTransform r;
                if (anterior != null) r = (RectTransform)anterior;
                else
                {
                Image img = Caixa("BotoComandes", ref_.parent, 0, 0, 0, 0, Taronja);
                r = img.rectTransform;
                r.anchorMin = ref_.anchorMin; r.anchorMax = ref_.anchorMax; r.pivot = ref_.pivot;
                r.sizeDelta = ref_.sizeDelta;
                r.anchoredPosition = ref_.anchoredPosition - new Vector2(ref_.sizeDelta.x * 1.15f, 0);
                img.gameObject.AddComponent<Button>();
                Localitzat(Text("Text", r, -0.1f, -0.4f, 1.1f, 0, "Orders", 32, Color.black), "comandes.titol");
                // El dibuix del porta-papers; quantes n'hi ha, a la cantonada.
                IconaDeBoto(img, "icons/missions.png");
                TMP_Text nombre = Text("Nombre", r, 0.62f, 0.62f, 1.08f, 1.08f, "0", 40, Color.white);
                nombre.fontStyle = FontStyles.Bold;
                nombre.outlineWidth = 0.25f;
                nombre.outlineColor = Color.black;
                var b = img.gameObject.AddComponent<BotoDeComandes>();
                Assignar(b, "textNombre", nombre);
                Undo.RegisterCreatedObjectUndo(img.gameObject, "Botó de comandes");
                informe.Add("HUD: botó de comandes al costat de la botiga");
                }

                // I l'inventari, a l'altre costat del de comandes.
                if (botiga.transform.parent.Find("BotoInventari") == null)
                {
                Image inv = Caixa("BotoInventari", ref_.parent, 0, 0, 0, 0, Pergami);
                var ri = inv.rectTransform;
                ri.anchorMin = ref_.anchorMin; ri.anchorMax = ref_.anchorMax; ri.pivot = ref_.pivot;
                ri.sizeDelta = ref_.sizeDelta;
                ri.anchoredPosition = r.anchoredPosition - new Vector2(ref_.sizeDelta.x * 1.15f, 0);
                inv.gameObject.AddComponent<Button>();
                inv.gameObject.AddComponent<BotoDInventari>();
                IconaDeBoto(inv, "icons/Inventari.png");
                Assignar(inv.gameObject.AddComponent<AparicioAlHUD>(), "quan", (int)GameManager.BotoDelHUD.Comandes);
                Localitzat(Text("Text", ri, -0.1f, -0.4f, 1.1f, 0, "Inventory", 32, Color.black), "inventari.objectes");
                Undo.RegisterCreatedObjectUndo(inv.gameObject, "Botó d'inventari");
                informe.Add("HUD: botó d'inventari");
                }
            }

            // Tocar el restaurant obre la cuina: el dibuix necessita un collider
            // (abans es tocaven els clients, no l'edifici).
            SpriteRenderer edifici = DibuixDelRestaurant(tenda);
            if (edifici != null && edifici.GetComponent<Collider2D>() == null)
            {
                var box = Undo.AddComponent<BoxCollider2D>(edifici.gameObject);
                if (edifici.sprite != null) { box.size = edifici.sprite.bounds.size; box.offset = edifici.sprite.bounds.center; }
                informe.Add($"{edifici.name}: collider (tocar-lo obre la cuina)");
            }

            // La botiga i el mapa, amagats fins que són rellevants.
            foreach (BotoDePanellGlobal b in Object.FindObjectsByType<BotoDePanellGlobal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                GameManager.BotoDelHUD? quan = b.Accio == AccioDeBoto.Botiga ? GameManager.BotoDelHUD.Botiga
                                             : b.Accio == AccioDeBoto.Mapa ? GameManager.BotoDelHUD.Mapa : (GameManager.BotoDelHUD?)null;
                if (quan == null || b.GetComponent<AparicioAlHUD>() != null) continue;
                Assignar(Undo.AddComponent<AparicioAlHUD>(b.gameObject), "quan", (int)quan.Value);
                informe.Add($"HUD: {b.name}, amagat fins que és rellevant");
            }

            // La fila dels clients, en corba fins al restaurant.
            if (filaVella == null)
            {
                Fila(tenda);
                informe.Add("TaulellDeComandes: la fila de clients (mou els punts per fer la corba)");
            }
            else informe.Add("TaulellDeComandes: es conserva la teva corba");
            if (ALEscena("EfecteDIngredient") == null) new GameObject("EfecteDIngredient").AddComponent<EfecteDIngredient>();
            if (ALEscena("VisorDeCaces") == null) new GameObject("VisorDeCaces").AddComponent<VisorDeCaces>();
            // El restaurant, espatllat fins que es repara (gris i amb el preu).
            if (tenda.GetComponent<RestaurantPerReparar>() == null)
            {
                Undo.AddComponent<RestaurantPerReparar>(tenda.gameObject);
                informe.Add("Restaurant: espatllat fins que es repara");
            }
            if (BotoDeLaCadenaAlHUD()) informe.Add("HUD: \"?\" al costat de l'ingrés idle (pantans i tren)");
            if (AutoRecollir()) informe.Add("HUD: \"Recollir sol\" sota els diners");
            else informe.Add("HUD: \"Recollir sol\" es conserva com l'has deixat");
        }

        // El dibuix de l'edifici: el SpriteRenderer fill que no és un botó ni l'encarregat.
        private static SpriteRenderer DibuixDelRestaurant(Tenda tenda)
        {
            Transform t = tenda.transform.Find("RestaurantSprite");
            if (t != null && t.GetComponent<SpriteRenderer>() != null) return t.GetComponent<SpriteRenderer>();
            return tenda.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(r => r.GetComponent<MonoBehaviour>() == null)
                .OrderByDescending(r => r.sprite != null ? r.sprite.bounds.size.x * r.sprite.bounds.size.y * r.transform.lossyScale.x * r.transform.lossyScale.y : 0)
                .FirstOrDefault();
        }

        // La casella "Recollir sol", just a sota de la píndola dels diners.
        // Només si encara no hi és: si ja hi és (i potser l'has retocat), no es toca.
        private static bool AutoRecollir()
        {
            if (Object.FindFirstObjectByType<CommutadorDAutoRecollir>(FindObjectsInactive.Include) != null) return false;
            TextDeDoblers diners = Object.FindFirstObjectByType<TextDeDoblers>(FindObjectsInactive.Include);
            if (diners == null || diners.transform.parent == null) return false;
            var pindola = (RectTransform)diners.transform.parent;
            if (!(pindola.parent is RectTransform pare)) return false;

            Image caixa = Caixa("AutoRecollir", pare, 0, 0, 0, 0, new Color(0, 0, 0, 0.35f));
            RectTransform r = caixa.rectTransform;
            r.anchorMin = pindola.anchorMin; r.anchorMax = pindola.anchorMax; r.pivot = pindola.pivot;
            r.sizeDelta = new Vector2(pindola.rect.width, 64);
            r.anchoredPosition = pindola.anchoredPosition - new Vector2(0, pindola.rect.height * 0.5f + 44);
            Image casella = Caixa("Casella", r, 0.03f, 0.12f, 0.03f, 0.88f, Color.white);
            casella.rectTransform.sizeDelta = new Vector2(50, 0);
            casella.rectTransform.anchoredPosition = new Vector2(25, 0);
            Image marca = Caixa("Marca", casella.transform, 0.1f, 0.1f, 0.9f, 0.9f, new Color(0.2f, 0.65f, 0.25f));
            marca.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            marca.preserveAspect = true;
            marca.raycastTarget = false;
            Localitzat(Text("Text", r, 0.26f, 0.05f, 0.97f, 0.95f, "Auto collect", 30, Color.white, TextAlignmentOptions.Left), "caca.auto");
            Toggle t = caixa.gameObject.AddComponent<Toggle>();
            t.targetGraphic = casella;
            t.graphic = marca;
            t.isOn = false;
            caixa.gameObject.AddComponent<CommutadorDAutoRecollir>();
            Undo.RegisterCreatedObjectUndo(caixa.gameObject, "Recollir sol");
            return true;
        }

        private static Transform NouCanvas(string nom, int ordre, Transform pare)
        {
            // L'ordre i la carpeta de la llista comuna, si el canvas hi és.
            if (OrdresDeCanvas.Lloc(nom, out int ordreComu, out _)) ordre = ordreComu;
            pare = EinesDEscenes.PareDelCanvas(nom, pare);
            var go = new GameObject(nom, typeof(RectTransform));
            if (pare != null) go.transform.SetParent(pare, false);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = ordre;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = IgualadorDeCanvas.Referencia;
            s.matchWidthOrHeight = IgualadorDeCanvas.Match;
            go.AddComponent<GraphicRaycaster>();
            return go.transform;
        }

        // Fons fosc (tocar-lo tanca) i la caixa del panell.
        private static (Image ombra, Transform caixa) Finestra(string nom, Transform pare, float x0, float y0, float x1, float y1)
        {
            Image ombra = Caixa(nom, pare, 0, 0, 1, 1, Ombra);
            ombra.gameObject.AddComponent<SensePulsacio>();
            Image caixa = Caixa("Caixa", ombra.transform, x0, y0, x1, y1, EinesDEscenes.Panell);
            caixa.gameObject.AddComponent<Outline>().effectColor = Vora;
            return (ombra, caixa.transform);
        }

        // Tocar fora de la caixa tanca. El botó va en un germà de darrere de la
        // caixa, no a l'ombra: si fos el pare de tot, Unity li enviaria els clics
        // de dins del panell (deixar anar el control, tocar un buit) i el tancaria.
        private static void TancarAmbElFons(Image ombra, UnityEngine.Events.UnityAction tancar)
        {
            Image fora = Caixa("TocarFora", ombra.transform, 0, 0, 1, 1, new Color(0, 0, 0, 0));
            fora.transform.SetAsFirstSibling();
            Button b = fora.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, tancar);
        }

        // Mides de lletra (amb autoajust, és el màxim): grans perquè es llegeixin al mòbil.
        private const float LletraTitol = 64, LletraSeccio = 46, LletraText = 42, LletraBoto = 46, LletraPetita = 36;

        // El panell d'un pantà: a l'esquerra les files (diners i les mosques), a
        // la dreta les granotes; s'arrossega una granota a una fila.
        private static void PanellDelPanta(Transform canvas)
        {
            var (ombra, c) = Finestra("PanellDelPanta", canvas, 0.1f, 0.05f, 0.9f, 0.95f);
            TMP_Text titol = Text("TextTitol", c, 0.03f, 0.9f, 0.85f, 0.985f, "Pantà", LletraTitol, Color.black, TextAlignmentOptions.Left);
            Button tancar = CreuA(c, 0.93f, 0.915f, 0.99f, 0.995f);

            RectTransform files = Llista("Files", c, 0.02f, 0.1f, 0.7f, 0.89f);
            FilaDeMosca fila = FilaDeMosca(files);

            Localitzat(Text("Granotes", c, 0.72f, 0.82f, 0.98f, 0.89f, "Frogs", LletraSeccio, Vora), "panta.granotes");
            RectTransform columna = Buit("ColumnaDeGranotes", c, 0.72f, 0.1f, 0.98f, 0.81f);
            var v = columna.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 10;
            v.childControlWidth = true; v.childControlHeight = false;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            v.childAlignment = TextAnchor.UpperCenter;
            FitxaDeGranota fitxa = FitxaDeGranota(columna);

            Localitzat(Text("Ajuda", c, 0.03f, 0.015f, 0.97f, 0.09f, "", LletraPetita, Vora), "panta.ajuda");

            // La granota que segueix el dit (a sobre de tot, sense raycast).
            Image fantasma = Caixa("Fantasma", ombra.transform, 0.5f, 0.5f, 0.5f, 0.5f, Color.white);
            fantasma.rectTransform.sizeDelta = new Vector2(150, 150);
            fantasma.raycastTarget = false;
            fantasma.preserveAspect = true;

            var p = ombra.gameObject.AddComponent<PanellDelPanta>();
            Assignar(p, "arrel", ombra.gameObject);
            Assignar(p, "textTitol", titol);
            Assignar(p, "botoTancar", tancar);
            Assignar(p, "contingut", files);
            Assignar(p, "plantillaDeFila", fila);
            Assignar(p, "columnaDeGranotes", columna);
            Assignar(p, "plantillaDeGranota", fitxa);
            Assignar(p, "fantasma", fantasma);
            TancarAmbElFons(ombra, p.Tancar);
        }

        // Una fila: icona (la de la plantilla és la de diners: una moneda), nom,
        // temps, el forat amb les granotes i la barra de la caça.
        private static FilaDeMosca FilaDeMosca(Transform pare)
        {
            Image fons = Fila("FilaDeMosca", pare, 150);
            Image icona = Caixa("Icona", fons.transform, 0.01f, 0.08f, 0.15f, 0.92f, new Color(1f, 0.8f, 0.2f));
            icona.sprite = Rodona;
            IconaDeBoto(icona, "icons/moneda.png");   // la de diners: la moneda del joc
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            // Sense nom: mantenir premuda la icona diu quina mosca és.
            TMP_Text temps = Text("TextTemps", fons.transform, 0.17f, 0.14f, 0.5f, 0.86f, "", 40, Vora, TextAlignmentOptions.Left);
            temps.fontStyle = FontStyles.Bold;

            // El forat: on surten les granotes d'aquesta fila.
            Image forat = Caixa("Forat", fons.transform, 0.52f, 0.12f, 0.99f, 0.88f, new Color(0, 0, 0, 0.12f));
            forat.raycastTarget = false;
            var h = forat.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 6;
            h.padding = new RectOffset(6, 6, 4, 4);
            h.childControlWidth = false; h.childControlHeight = false;
            h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.MiddleLeft;
            Image mini = Caixa("Granota", forat.transform, 0, 0, 0, 0, Color.white);
            mini.rectTransform.sizeDelta = new Vector2(84, 84);
            mini.preserveAspect = true;
            Button bmini = mini.gameObject.AddComponent<Button>();
            TMP_Text num = Text("Numero", mini.transform, 0.55f, -0.05f, 1.05f, 0.4f, "1", 26, Color.white);
            num.fontStyle = FontStyles.Bold;
            num.outlineWidth = 0.25f;
            num.outlineColor = Color.black;

            Image barra = Caixa("Barra", fons.transform, 0.17f, 0.02f, 0.5f, 0.1f, new Color(0, 0, 0, 0.25f));
            barra.raycastTarget = false;
            Image emplenat = Caixa("Progres", barra.transform, 0, 0, 0.5f, 1, BotoVerd);
            emplenat.raycastTarget = false;

            var f = fons.gameObject.AddComponent<FilaDeMosca>();
            Assignar(f, "fons", fons);
            Assignar(f, "icona", icona);
            Assignar(f, "textTemps", temps);
            Assignar(f, "forat", forat.rectTransform);
            Assignar(f, "plantillaDeMini", bmini);
            Assignar(f, "barra", barra.gameObject);
            Assignar(f, "progres", emplenat.rectTransform);
            return f;
        }

        // Una granota de la columna: dibuix, número i a què es dedica.
        private static FitxaDeGranota FitxaDeGranota(Transform pare)
        {
            Image fons = Caixa("FitxaDeGranota", pare, 0, 1, 1, 1, Pergami);
            fons.rectTransform.pivot = new Vector2(0.5f, 1f);
            fons.rectTransform.sizeDelta = new Vector2(0, 128);
            fons.gameObject.AddComponent<Outline>().effectColor = Vora;
            Image icona = Caixa("Icona", fons.transform, 0.03f, 0.06f, 0.36f, 0.94f, Color.white);
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            TMP_Text numero = Text("TextNumero", fons.transform, 0.38f, 0.52f, 0.97f, 0.96f, "1", 40, Color.black, TextAlignmentOptions.Left);
            numero.fontStyle = FontStyles.Bold;
            TMP_Text estat = Text("TextEstat", fons.transform, 0.38f, 0.06f, 0.97f, 0.52f, "", 30, Vora, TextAlignmentOptions.Left);
            var g = fons.gameObject.AddComponent<FitxaDeGranota>();
            Assignar(g, "fons", fons);
            Assignar(g, "icona", icona);
            Assignar(g, "textNumero", numero);
            Assignar(g, "textEstat", estat);
            return g;
        }

        private static void PanellDeCuina(Transform canvas)
        {
            var (ombra, c) = Finestra("PanellDeCuina", canvas, 0.03f, 0.04f, 0.97f, 0.96f);
            Localitzat(Text("TextTitol", c, 0.02f, 0.915f, 0.35f, 0.99f, "Kitchen", LletraTitol, Color.black, TextAlignmentOptions.Left), "cuina.titol");
            Button tancar = CreuA(c, 0.935f, 0.92f, 0.99f, 0.995f);
            TMP_Text missatge = Text("TextMissatge", c, 0.35f, 0.92f, 0.92f, 0.99f, "", LletraText, Vermell);

            // Catàleg (esquerra).
            Localitzat(Text("Receptes", c, 0.02f, 0.855f, 0.48f, 0.915f, "Recipes", LletraSeccio, Vora, TextAlignmentOptions.Left), "cuina.receptes");
            RectTransform cataleg = Llista("Cataleg", c, 0.02f, 0.29f, 0.48f, 0.855f);
            TargetaDeRecepta recepta = Recepta(cataleg);

            // Cua (dreta).
            Localitzat(Text("Cuinant", c, 0.52f, 0.855f, 0.76f, 0.915f, "Cooking", LletraSeccio, Vora, TextAlignmentOptions.Left), "cuina.cua_titol");
            TMP_Text textCua = Text("TextCua", c, 0.76f, 0.855f, 0.98f, 0.915f, "0/100", LletraText, Color.black, TextAlignmentOptions.Right);
            // La zona on es deixen anar: a dalt, el plat d'ara en gran (icona, barra
            // i el temps que falta); a sota, la resta de la cua.
            Image zona = Caixa("ZonaDeLaCua", c, 0.52f, 0.42f, 0.98f, 0.855f, new Color(0, 0, 0, 0.15f));
            Localitzat(Text("Pista", zona.transform, 0.05f, 0.35f, 0.95f, 0.65f, "", LletraText, new Color(0, 0, 0, 0.35f)), "cuina.arrossega");
            Image ara = Caixa("CuinantAra", zona.transform, 0.02f, 0.62f, 0.98f, 0.97f, Pergami);
            ara.gameObject.AddComponent<Outline>().effectColor = Vora;
            Image iconaAra = Caixa("Icona", ara.transform, 0.02f, 0.06f, 0.22f, 0.94f, Color.white);
            iconaAra.preserveAspect = true;
            iconaAra.raycastTarget = false;
            Image fonsBarra = Caixa("Barra", ara.transform, 0.25f, 0.22f, 0.97f, 0.78f, new Color(0, 0, 0, 0.35f));
            fonsBarra.raycastTarget = false;
            Image ple = Caixa("Emplenat", fonsBarra.transform, 0, 0, 0.5f, 1, BotoVerd);
            ple.raycastTarget = false;
            TMP_Text tempsAra = Text("TextTemps", fonsBarra.transform, 0.02f, 0.02f, 0.98f, 0.98f, "1m 30s", 46, Color.white);
            tempsAra.fontStyle = FontStyles.Bold;
            tempsAra.outlineWidth = 0.25f;
            tempsAra.outlineColor = Color.black;
            tempsAra.raycastTarget = false;
            RectTransform cua = Llista("Cua", zona.transform, 0.02f, 0.03f, 0.98f, 0.59f, new Vector2(120, 120));
            cua.parent.parent.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            AlInici(cua);
            CasellaDeCuina casellaCua = Casella(cua, "CasellaCua", true, false, 34);
            Button perComandes = BotoA("BotoPerALesComandes", c, 0.52f, 0.3f, 0.98f, 0.405f, BotoVerd, "Cook for orders", LletraBoto, "cuina.per_comandes");

            // Rebost (a baix).
            Localitzat(Text("Rebost", c, 0.02f, 0.228f, 0.3f, 0.285f, "Pantry", LletraSeccio, Vora, TextAlignmentOptions.Left), "cuina.rebost");
            TMP_Text textInventari = Text("TextInventari", c, 0.3f, 0.228f, 0.98f, 0.285f, "0/100", LletraText, Color.black, TextAlignmentOptions.Right);
            RectTransform rebost = Llista("RebostLlista", c, 0.02f, 0.02f, 0.98f, 0.225f, new Vector2(140, 170));
            AlInici(rebost);
            CasellaDeCuina casellaRebost = Casella(rebost, "CasellaRebost", false, true, 38);

            Image fantasma = Caixa("Fantasma", c, 0.5f, 0.5f, 0.5f, 0.5f, Color.white);
            fantasma.rectTransform.sizeDelta = new Vector2(140, 140);
            fantasma.raycastTarget = false;
            fantasma.preserveAspect = true;

            var p = ombra.gameObject.AddComponent<PanellDeCuina>();
            Assignar(p, "arrel", ombra.gameObject);
            Assignar(p, "botoTancar", tancar);
            Assignar(p, "contingutDelCataleg", cataleg);
            Assignar(p, "plantillaDeRecepta", recepta);
            Assignar(p, "zonaDeLaCua", zona.rectTransform);
            Assignar(p, "cuinantAra", ara.gameObject);
            Assignar(p, "iconaCuinantAra", iconaAra);
            Assignar(p, "barraCuinantAra", ple.rectTransform);
            Assignar(p, "tempsCuinantAra", tempsAra);
            Assignar(p, "contingutDeLaCua", cua);
            Assignar(p, "plantillaDeLaCua", casellaCua);
            Assignar(p, "textCua", textCua);
            Assignar(p, "botoPerALesComandes", perComandes);
            Assignar(p, "contingutDInventari", rebost);
            Assignar(p, "plantillaDInventari", casellaRebost);
            Assignar(p, "textInventari", textInventari);
            Assignar(p, "textMissatge", missatge);
            Assignar(p, "fantasma", fantasma);
            TancarAmbElFons(ombra, p.Tancar);
        }

        // Una graella que s'omple des de la cantonada de dalt a l'esquerra, d'esquerra a dreta.
        private static void AlInici(RectTransform graella)
        {
            var g = graella.GetComponent<GridLayoutGroup>();
            if (g == null) return;
            g.startCorner = GridLayoutGroup.Corner.UpperLeft;
            g.startAxis = GridLayoutGroup.Axis.Horizontal;
            g.childAlignment = TextAnchor.UpperLeft;
        }

        // Una fila d'una llista vertical (Llista): el VerticalLayoutGroup no
        // controla l'alçada dels fills, així que l'alçada la porta la fila.
        private static Image Fila(string nom, Transform pare, float alcada)
        {
            Image fons = Caixa(nom, pare, 0, 1, 1, 1, Pergami);
            fons.rectTransform.pivot = new Vector2(0.5f, 1f);
            fons.rectTransform.sizeDelta = new Vector2(0, alcada);
            fons.gameObject.AddComponent<LayoutElement>().preferredHeight = alcada;
            return fons;
        }

        private static TargetaDeRecepta Recepta(Transform pare)
        {
            Image fons = Fila("TargetaDeRecepta", pare, 190);
            Button b = fons.gameObject.AddComponent<Button>();
            Image icona = Caixa("Icona", fons.transform, 0.01f, 0.06f, 0.2f, 0.94f, Color.white);
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            // Sense nom: mantenir premuda la targeta (o un ingredient) diu què és.
            TMP_Text temps = Text("TextTemps", fons.transform, 0.8f, 0.3f, 0.98f, 0.7f, "6s", 40, Vora, TextAlignmentOptions.Right);
            // Els ingredients: icones en fila, cadascuna amb "tens/cal" a baix a la dreta.
            RectTransform ingr = Buit("Ingredients", fons.transform, 0.22f, 0.08f, 0.8f, 0.92f);
            var fila = ingr.gameObject.AddComponent<HorizontalLayoutGroup>();
            fila.spacing = 18;
            fila.childControlWidth = false; fila.childControlHeight = false;
            fila.childForceExpandWidth = false; fila.childForceExpandHeight = false;
            fila.childAlignment = TextAnchor.MiddleLeft;
            Image ingIcona = Caixa("Ingredient", ingr, 0, 0, 0, 0, Color.white);
            ingIcona.rectTransform.sizeDelta = new Vector2(120, 120);
            ingIcona.preserveAspect = true;
            ingIcona.raycastTarget = false;
            TMP_Text ingNum = Cantonada(ingIcona.transform, 34);
            ingNum.text = "0/3";
            TMP_Text bloqueig = Text("TextBloqueig", fons.transform, 0.22f, 0.04f, 0.98f, 0.54f, "", LletraPetita, Vermell, TextAlignmentOptions.Left);
            var t = fons.gameObject.AddComponent<TargetaDeRecepta>();
            Assignar(t, "boto", b);
            Assignar(t, "icona", icona);
            Assignar(t, "ingredients", ingr);
            Assignar(t, "plantillaDIngredient", ingIcona);
            Assignar(t, "textTemps", temps);
            Assignar(t, "textBloqueig", bloqueig);
            Assignar(t, "fons", fons);
            return t;
        }

        // Una casella: només la icona i el número a la cantonada de baix a la
        // dreta (i la barra de progrés, a la cua). El fons és transparent: hi
        // és per rebre els tocs (mantenir premut diu què és).
        private static CasellaDeCuina Casella(Transform pare, string nom, bool ambProgres, bool numeroABaix, float lletra)
        {
            Image fons = Caixa(nom, pare, 0, 0, 1, 1, new Color(0, 0, 0, 0));
            Button b = fons.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            if (!ambProgres) b.interactable = false;
            Image icona = Caixa("Icona", fons.transform, 0.04f, ambProgres ? 0.12f : 0.04f, 0.96f, 0.96f, Color.white);
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            TMP_Text text = Cantonada(fons.transform, lletra);
            RectTransform progres = null;
            if (ambProgres)
            {
                Image barra = Caixa("Progres", fons.transform, 0.06f, 0, 0.94f, 0.08f, BotoVerd);
                barra.raycastTarget = false;
                progres = barra.rectTransform;
            }
            var c = fons.gameObject.AddComponent<CasellaDeCuina>();
            Assignar(c, "boto", b);
            Assignar(c, "icona", icona);
            Assignar(c, "text", text);
            Assignar(c, "progres", progres);
            return c;
        }

        // El número de la cantonada de baix a la dreta: blanc amb vora negra,
        // que es llegeixi sobre qualsevol dibuix.
        private static TMP_Text Cantonada(Transform pare, float lletra)
        {
            TMP_Text t = Text("Quantitat", pare, 0.3f, -0.06f, 1.06f, 0.36f, "", lletra, Color.white, TextAlignmentOptions.BottomRight);
            t.fontStyle = FontStyles.Bold;
            t.outlineWidth = 0.25f;
            t.outlineColor = Color.black;
            t.raycastTarget = false;
            return t;
        }

        // Com un tauler de notes: les comandes a l'esquerra i la triada a la dreta.
        private static readonly Color Suro = new Color(0.72f, 0.55f, 0.38f);
        private static readonly Color Nota = new Color(1f, 0.96f, 0.7f);
        private static readonly Color VerdMarca = new Color(0.25f, 0.72f, 0.3f);

        // La Fredoka no té ✓: el dibuix de check de Unity, en blanc.
        private static void Check(Transform pare)
        {
            Image v = Caixa("Check", pare, 0.12f, 0.12f, 0.88f, 0.88f, Color.white);
            v.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
            v.preserveAspect = true;
            v.raycastTarget = false;
        }

        // ---------------------------------------------------------------
        // L'art que ja hi ha (Art/Panels): botons i icones en lloc dels quadrats
        // ---------------------------------------------------------------

        private const string ArtUI = "Assets/_Project/Art/Panels/";

        private static Sprite ArtDePanell(string ruta) => AssetDatabase.LoadAssetAtPath<Sprite>(ArtUI + ruta);

        // Les vores perquè es puguin estirar sense deformar (9 trossos).
        private static void Vores(string ruta, int vora)
        {
            var imp = AssetImporter.GetAtPath(ArtUI + ruta) as TextureImporter;
            if (imp == null) return;
            var b = new Vector4(vora, vora, vora, vora);
            bool canvi = false;
            if (imp.spriteImportMode == SpriteImportMode.Multiple)
            {
#pragma warning disable 0618
                SpriteMetaData[] fulls = imp.spritesheet;
                for (int i = 0; i < fulls.Length; i++)
                    if (fulls[i].border != b) { fulls[i].border = b; canvi = true; }
                if (canvi) imp.spritesheet = fulls;
#pragma warning restore 0618
            }
            else if (imp.spriteBorder != b) { imp.spriteBorder = b; canvi = true; }
            if (canvi) imp.SaveAndReimport();
        }

        private static void PrepararLArt()
        {
            Vores("Buttons/Boto Millora.png", 28);
            Vores("Buttons/BigButtonRed.png", 28);
            Vores("Buttons/BotoTaronja.png", 34);
        }

        // Un botó amb el dibuix del seu color (verd, vermell, taronja); els altres, com eren.
        private static Button BotoA(string nom, Transform pare, float x0, float y0, float x1, float y1,
                                    Color color, string text, float mida = 40, string clau = null)
        {
            Button b = EinesDEscenes.Boto(nom, pare, x0, y0, x1, y1, color, text, mida, clau);
            string ruta = color == BotoVerd ? "Buttons/Boto Millora.png"
                        : color == Vermell ? "Buttons/BigButtonRed.png"
                        : color == Taronja ? "Buttons/BotoTaronja.png" : null;
            Sprite s = ruta != null ? ArtDePanell(ruta) : null;
            if (s != null)
            {
                b.image.sprite = s;
                b.image.color = Color.white;
                b.image.type = s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }
            return b;
        }

        // La creu de tancar: el dibuix del botó vermell amb la X (el text, fora).
        private static Button CreuA(Transform pare, float x0, float y0, float x1, float y1)
        {
            Button b = EinesDEscenes.Creu(pare, x0, y0, x1, y1);
            Sprite s = ArtDePanell("Buttons/BotoTancar.png");
            if (s == null) return b;
            b.image.sprite = s;
            b.image.color = Color.white;
            b.image.preserveAspect = true;
            foreach (TMP_Text t in b.GetComponentsInChildren<TMP_Text>(true)) t.gameObject.SetActive(false);
            return b;
        }

        // Un botó del HUD amb una icona (la icona fa de botó; el text, a sota).
        private static void IconaDeBoto(Image img, string ruta)
        {
            Sprite s = ArtDePanell(ruta);
            if (s == null) return;
            img.sprite = s;
            img.color = Color.white;
            img.preserveAspect = true;
        }

        private static Sprite Rodona => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        private static void PanellDeComandes(Transform canvas)
        {
            var (ombra, c) = Finestra("PanellDeComandes", canvas, 0.07f, 0.04f, 0.93f, 0.96f);
            Localitzat(Text("TextTitol", c, 0.3f, 0.915f, 0.7f, 0.99f, "Orders", LletraTitol, Color.black), "comandes.titol");
            Button tancar = CreuA(c, 0.935f, 0.92f, 0.99f, 0.995f);

            // Les notes, clavades al suro: 3 x 2.
            RectTransform notes = Llista("Notes", c, 0.02f, 0.12f, 0.6f, 0.905f, new Vector2(280, 330));
            notes.parent.parent.GetComponent<Image>().color = Suro;
            var graella = notes.GetComponent<GridLayoutGroup>();
            graella.spacing = new Vector2(16, 18);
            graella.padding = new RectOffset(16, 16, 18, 18);
            TargetaDeComanda plantilla = NotaDeComanda(notes);

            // El detall de la triada.
            Image detall = Caixa("Detall", c, 0.62f, 0.12f, 0.98f, 0.905f, Pergami);
            detall.gameObject.AddComponent<Outline>().effectColor = Vora;
            Transform d = detall.transform;
            Image retrat = Caixa("Retrat", d, 0.3f, 0.64f, 0.7f, 0.98f, Color.white);
            retrat.preserveAspect = true;
            retrat.raycastTarget = false;
            Image insignia = Caixa("Insignia", d, 0.04f, 0.72f, 0.24f, 0.94f, Color.gray);
            insignia.sprite = Rodona;
            insignia.preserveAspect = true;
            TMP_Text rang = Text("TextRang", insignia.transform, 0, 0, 1, 1, "F", 64, Color.white);
            rang.fontStyle = FontStyles.Bold;
            TMP_Text recompensa = Text("TextRecompensa", d, 0.04f, 0.53f, 0.96f, 0.63f, "", 52, Color.black);
            recompensa.fontStyle = FontStyles.Bold;
            TMP_Text multiplicador = Text("TextMultiplicador", d, 0.04f, 0.46f, 0.96f, 0.53f, "", LletraPetita, Vora);

            RectTransform linies = Buit("Linies", d, 0.03f, 0.18f, 0.97f, 0.45f);
            var g = linies.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(150, 185);
            g.spacing = new Vector2(14, 14);
            g.childAlignment = TextAnchor.MiddleCenter;
            CasellaDeCuina linia = Casella(linies, "Linia", false, true, 40);

            Button descartar = BotoA("BotoDescartar", d, 0.04f, 0.03f, 0.42f, 0.15f, Vermell, "Discard", LletraBoto, "comandes.descartar");
            Button enviar = BotoA("BotoEnviar", d, 0.46f, 0.03f, 0.96f, 0.15f, BotoVerd, "Send", LletraBoto, "comandes.enviar");
            TMP_Text buit = Text("TextBuit", d, 0.06f, 0.4f, 0.94f, 0.6f, "", LletraSeccio, Vora);

            // A baix: la cuina i el rebost.
            Button cuina = BotoA("BotoCuina", c, 0.02f, 0.02f, 0.3f, 0.105f, Taronja, "Kitchen", LletraBoto, "comandes.cuina");
            Localitzat(Text("Rebost", c, 0.5f, 0.02f, 0.78f, 0.105f, "Pantry", LletraSeccio, Vora, TextAlignmentOptions.Right), "cuina.rebost");
            TMP_Text inventari = Text("TextInventari", c, 0.79f, 0.02f, 0.98f, 0.105f, "0/300", LletraSeccio, Color.black, TextAlignmentOptions.Right);

            var p = ombra.gameObject.AddComponent<PanellDeComandes>();
            Assignar(p, "arrel", ombra.gameObject);
            Assignar(p, "botoTancar", tancar);
            Assignar(p, "contingut", notes);
            Assignar(p, "plantilla", plantilla);
            Assignar(p, "retrat", retrat);
            Assignar(p, "textRecompensa", recompensa);
            Assignar(p, "insignia", insignia);
            Assignar(p, "textRang", rang);
            Assignar(p, "textMultiplicador", multiplicador);
            Assignar(p, "linies", linies);
            Assignar(p, "plantillaDeLinia", linia);
            Assignar(p, "botoEnviar", enviar);
            Assignar(p, "botoDescartar", descartar);
            Assignar(p, "textBuit", buit);
            Assignar(p, "botoCuina", cuina);
            Assignar(p, "textInventari", inventari);
            TancarAmbElFons(ombra, p.Tancar);
        }

        // Una nota: la vora (la triada), el paper, la xinxeta, què paga, el
        // rang i la marca verda.
        private static TargetaDeComanda NotaDeComanda(Transform pare)
        {
            Image arrel = Caixa("NotaDeComanda", pare, 0, 0, 1, 1, new Color(0, 0, 0, 0));
            Button b = arrel.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            Image vora = Caixa("Vora", arrel.transform, -0.04f, -0.035f, 1.04f, 1.035f, Taronja);
            vora.raycastTarget = false;
            Image paper = Caixa("Paper", arrel.transform, 0, 0, 1, 1, Nota);
            paper.raycastTarget = false;
            paper.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(4, -4);
            Image xinxeta = Caixa("Xinxeta", arrel.transform, 0.42f, 0.88f, 0.58f, 1.0f, Vermell);
            xinxeta.sprite = Rodona;
            xinxeta.preserveAspect = true;
            xinxeta.raycastTarget = false;

            TMP_Text recompensa = Text("TextRecompensa", arrel.transform, 0.05f, 0.56f, 0.95f, 0.84f, "", 46, Color.black);
            recompensa.fontStyle = FontStyles.Bold;
            Image insignia = Caixa("Insignia", arrel.transform, 0.3f, 0.14f, 0.7f, 0.52f, Color.gray);
            insignia.sprite = Rodona;
            insignia.preserveAspect = true;
            insignia.raycastTarget = false;
            TMP_Text rang = Text("TextRang", insignia.transform, 0, 0, 1, 1, "F", 64, Color.white);
            rang.fontStyle = FontStyles.Bold;
            Image marca = Caixa("Marca", arrel.transform, 0.66f, 0.02f, 0.98f, 0.3f, VerdMarca);
            marca.sprite = Rodona;
            marca.preserveAspect = true;
            marca.raycastTarget = false;
            Check(marca.transform);
            TMP_Text espera = Text("TextEspera", arrel.transform, 0.06f, 0.25f, 0.94f, 0.75f, "", LletraPetita, Vora);

            var t = arrel.gameObject.AddComponent<TargetaDeComanda>();
            Assignar(t, "boto", b);
            Assignar(t, "fons", paper);
            Assignar(t, "vora", vora.gameObject);
            Assignar(t, "textRecompensa", recompensa);
            Assignar(t, "insignia", insignia);
            Assignar(t, "textRang", rang);
            Assignar(t, "marca", marca.gameObject);
            Assignar(t, "textEspera", espera);
            return t;
        }

        // Els llocs editables del ventall: un grup per quantitat (1 a 4 coses),
        // amb un cercle numerat per a cada cosa, a les posicions de l'arc
        // d'abans. Només si encara no n'hi ha (si els has mogut, no es toquen).
        [MenuItem("IdleFrogs/Cuina/Llocs del ventall")]
        public static void LlocsDelVentallDelMenu()
        {
            var informe = new List<string>();
            LlocsDelVentall(informe);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Ventall", informe.Count > 0 ? string.Join("\n", informe)
                : "No hi ha ventall a l'escena, o ja té els llocs.", "D'acord");
        }

        private static void LlocsDelVentall(List<string> informe)
        {
            var v = Object.FindFirstObjectByType<VentallDeComanda>(FindObjectsInactive.Include);
            if (v == null) return;
            var so = new SerializedObject(v);
            SerializedProperty grups = so.FindProperty("llocsPerQuantitat");
            for (int i = 0; i < grups.arraySize; i++)
                if (grups.GetArrayElementAtIndex(i).objectReferenceValue != null) return;
            var arrel = so.FindProperty("arrel").objectReferenceValue as RectTransform;
            if (arrel == null) return;
            float radi = so.FindProperty("radi").floatValue;
            float obertura = so.FindProperty("obertura").floatValue;
            float separacio = so.FindProperty("separacioMaxima").floatValue;

            const int maxim = 4;
            grups.arraySize = maxim;
            for (int n = 1; n <= maxim; n++)
            {
                RectTransform grup = Buit($"Llocs amb {n}", arrel, 0.5f, 0.5f, 0.5f, 0.5f);
                grup.sizeDelta = Vector2.zero;
                for (int i = 0; i < n; i++)
                {
                    Image punt = Caixa($"Lloc {i + 1}", grup, 0.5f, 0.5f, 0.5f, 0.5f, new Color(1f, 1f, 1f, 0.35f));
                    punt.sprite = Rodona;
                    punt.raycastTarget = false;
                    punt.rectTransform.sizeDelta = new Vector2(150, 150);
                    punt.rectTransform.anchoredPosition = VentallDeComanda.LlocEnArc(n, i, radi, obertura, separacio);
                    TMP_Text t = Text("Numero", punt.transform, 0, 0, 1, 1, (i + 1).ToString(), 60, Vora);
                    t.fontStyle = FontStyles.Bold;
                    t.raycastTarget = false;
                }
                // Apagat: activa'l per veure'l i moure'n els cercles.
                grup.gameObject.SetActive(false);
                grups.GetArrayElementAtIndex(n - 1).objectReferenceValue = grup;
                Undo.RegisterCreatedObjectUndo(grup.gameObject, "Llocs del ventall");
            }
            so.ApplyModifiedProperties();
            informe.Add("Ventall: llocs editables (Arrel → \"Llocs amb 1\" … \"Llocs amb 4\"; activa'n un i mou els cercles)");
        }

        // El ventall: tot el canvas (sense res que bloquegi tocs) i, a dins,
        // l'arrel que segueix el client, amb els plats.
        private static void Ventall(Transform canvas)
        {
            RectTransform tot = Buit("VentallDeComanda", canvas, 0, 0, 1, 1);
            RectTransform arrel = Buit("Arrel", tot, 0.5f, 0.5f, 0.5f, 0.5f);
            arrel.sizeDelta = Vector2.zero;

            // A sota de l'arc: el que paga i el botó de rebutjar.
            Image fonsRecompensa = Caixa("Recompensa", arrel, 0.5f, 0.5f, 0.5f, 0.5f, new Color(0, 0, 0, 0.55f));
            fonsRecompensa.rectTransform.sizeDelta = new Vector2(360, 76);
            fonsRecompensa.rectTransform.anchoredPosition = new Vector2(-40, -150);
            fonsRecompensa.raycastTarget = false;
            TMP_Text recompensa = Text("TextRecompensa", fonsRecompensa.transform, 0.04f, 0.05f, 0.96f, 0.95f, "+0", 46, new Color(1f, 0.85f, 0.3f));
            recompensa.fontStyle = FontStyles.Bold;
            Image rebutjar = Caixa("BotoRebutjar", arrel, 0.5f, 0.5f, 0.5f, 0.5f, Vermell);
            rebutjar.sprite = Rodona;
            Sprite creu = ArtDePanell("Buttons/BotoTancar.png");
            if (creu != null) { rebutjar.sprite = creu; rebutjar.color = Color.white; rebutjar.preserveAspect = true; }
            rebutjar.rectTransform.sizeDelta = new Vector2(84, 84);
            rebutjar.rectTransform.anchoredPosition = new Vector2(200, -150);
            rebutjar.gameObject.AddComponent<Outline>().effectColor = Color.black;
            Button botoRebutjar = rebutjar.gameObject.AddComponent<Button>();
            if (creu == null) Text("X", rebutjar.transform, 0, 0, 1, 1, "X", 48, Color.white).fontStyle = FontStyles.Bold;

            Image element = Caixa("ElementDelVentall", arrel, 0.5f, 0.5f, 0.5f, 0.5f, new Color(0, 0, 0, 0));
            element.rectTransform.sizeDelta = new Vector2(160, 200);
            element.rectTransform.sizeDelta = new Vector2(170, 170);
            Image icona = Caixa("Icona", element.transform, 0.02f, 0.02f, 0.98f, 0.98f, Color.white);
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            icona.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -5);
            TMP_Text quantitat = Cantonada(element.transform, 44);
            quantitat.text = "0/0";
            var e = element.gameObject.AddComponent<ElementDelVentall>();
            Assignar(e, "icona", icona);
            Assignar(e, "textQuantitat", quantitat);

            var v = tot.gameObject.AddComponent<VentallDeComanda>();
            Assignar(v, "arrel", arrel);
            Assignar(v, "plantilla", e);
            Assignar(v, "textRecompensa", recompensa);
            Assignar(v, "botoRebutjar", botoRebutjar);
        }

        // La guia de la cuina, en un canvas per sobre dels panells de la cuina
        // (i per sota de la botiga i la confirmació): la bombolla a l'esquerra,
        // on no tapa el panell del pantà, i la fletxa.
        private static void Guia()
        {
            Transform canvas = NouCanvas("CanvasGuiaCuina", 35, null);
            Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Guia de la cuina");

            Image bombolla = Caixa("Bombolla", canvas, 0.01f, 0.3f, 0.215f, 0.7f, Pergami);
            bombolla.gameObject.AddComponent<Outline>().effectColor = Vora;
            TMP_Text text = Text("Text", bombolla.transform, 0.06f, 0.24f, 0.94f, 0.96f, "", 40, Color.black);
            Button seguent = BotoA("BotoSeguent", bombolla.transform, 0.15f, 0.04f, 0.85f, 0.2f, BotoVerd, "OK", LletraBoto, "ui.acceptar");

            Image fletxa = Caixa("Fletxa", canvas, 0.5f, 0.5f, 0.5f, 0.5f, Taronja);
            fletxa.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
            fletxa.preserveAspect = true;
            fletxa.rectTransform.sizeDelta = new Vector2(90, 90);
            fletxa.gameObject.AddComponent<Outline>().effectColor = Color.black;

            var g = canvas.gameObject.AddComponent<GuiaDeLaCuina>();
            Assignar(g, "arrel", bombolla.gameObject);
            Assignar(g, "text", text);
            Assignar(g, "botoSeguent", seguent);
            Assignar(g, "fletxa", fletxa.rectTransform);

            // Al món, la fletxa de la guia inicial (i el seu desplaçament i balanceig).
            var inicial = Object.FindFirstObjectByType<GuiaInicial>(FindObjectsInactive.Include);
            if (inicial != null)
            {
                var deLaInicial = new SerializedObject(inicial);
                var nostra = new SerializedObject(g);
                nostra.FindProperty("fletxaDelMon").objectReferenceValue = deLaInicial.FindProperty("fletxa").objectReferenceValue;
                nostra.FindProperty("desplacamentAlMon").vector3Value = deLaInicial.FindProperty("desplacamentDeLaFletxa").vector3Value;
                nostra.FindProperty("balanceigAlMon").floatValue = deLaInicial.FindProperty("balanceig").floatValue;
                nostra.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // La fila dels clients: 5 punts en corba des d'on apareixien els
        // clients del restaurant fins a la porta. Mou-los per fer-la teva.
        private static GameObject Fila(Tenda tenda)
        {
            var so = new SerializedObject(tenda);
            Transform aparicio = so.FindProperty("puntDAparicio").objectReferenceValue as Transform;
            Transform entrada = so.FindProperty("puntDEntrada").objectReferenceValue as Transform;
            Vector3 a = aparicio != null ? aparicio.position : tenda.transform.position + new Vector3(-7f, -3f, 0f);
            Vector3 e = entrada != null ? entrada.position : tenda.transform.position + new Vector3(-0.5f, -1.4f, 0f);

            var fila = new GameObject("TaulellDeComandes");
            Undo.RegisterCreatedObjectUndo(fila, "Fila de clients");
            fila.transform.position = e;
            Vector3 cap = e - a;
            Vector3 costat = new Vector3(-cap.y, cap.x, 0f).normalized * cap.magnitude * 0.18f;
            for (int i = 0; i < 5; i++)
            {
                float t = i / 4f;
                string nom = i == 0 ? "Punt 1 (aparició)" : i == 4 ? "Punt 5 (davant)" : $"Punt {i + 1}";
                var punt = new GameObject(nom);
                punt.transform.SetParent(fila.transform, true);
                punt.transform.position = Vector3.Lerp(a, e, t) + costat * Mathf.Sin(t * Mathf.PI);
            }
            fila.AddComponent<TaulellDeComandes>();
            return fila;
        }

        // ---------------------------------------------------------------
        // UIGlobal: l'inventari
        // ---------------------------------------------------------------

        private static void InventariAUIGlobal(List<string> informe)
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(UIGlobal);
            try
            {
                // Si ja hi és (i potser l'has retocat), no es toca.
                if (EinesDEscenes.TrobarFill(arrel.transform, "CanvasInventari") != null) { informe.Add("UIGlobal: CanvasInventari es conserva"); return; }
                Transform canvas = NouCanvas("CanvasInventari", 43, arrel.transform);
                var (ombra, c) = Finestra("PanellDInventari", canvas, 0.17f, 0.05f, 0.83f, 0.95f);
                TMP_Text titol = Text("TextTitol", c, 0.04f, 0.905f, 0.86f, 0.985f, "Inventory", LletraTitol, Color.black, TextAlignmentOptions.Left);
                Button tancar = CreuA(c, 0.89f, 0.91f, 0.98f, 0.99f);

                // Les pestanyes, en l'ordre de PanellDInventari.Pestanya.
                (string nom, string clau)[] noms =
                {
                    ("Flies", "inventari.mosques"), ("Food", "inventari.plats"),
                    ("Materials", "inventari.materials"), ("Items", "inventari.objectes"),
                };
                var pestanyes = new Object[noms.Length];
                for (int i = 0; i < noms.Length; i++)
                {
                    float x0 = 0.03f + i * 0.24f;
                    Image fons = Caixa($"Pestanya {noms[i].nom}", c, x0, 0.81f, x0 + 0.23f, 0.89f, Pergami);
                    Button b = fons.gameObject.AddComponent<Button>();
                    Localitzat(Text("Text", fons.transform, 0.04f, 0.06f, 0.96f, 0.94f, noms[i].nom, LletraSeccio, Color.black), noms[i].clau);
                    pestanyes[i] = b;
                }

                RectTransform llista = Llista("Llista", c, 0.03f, 0.12f, 0.97f, 0.8f, new Vector2(150, 150));
                AlInici(llista);
                CasellaDeCuina casella = Casella(llista, "CasellaDInventari", false, true, 40);
                TMP_Text buit = Text("TextBuit", c, 0.1f, 0.4f, 0.9f, 0.6f, "", LletraSeccio, Vora);

                // El peu del rebost: el botó d'ampliar i el total.
                RectTransform peu = Buit("PeuDelRebost", c, 0f, 0f, 1f, 0.115f);
                TMP_Text total = Text("TextTotal", peu, 0.3f, 0.13f, 0.96f, 0.92f, "0/100", LletraSeccio, Color.black, TextAlignmentOptions.Right);

                var p = ombra.gameObject.AddComponent<PanellDInventari>();
                Assignar(p, "arrel", ombra.gameObject);
                Assignar(p, "botoTancar", tancar);
                Assignar(p, "textTitol", titol);
                AssignarLlista(p, "pestanyes", pestanyes);
                Assignar(p, "contingut", llista);
                Assignar(p, "plantilla", casella);
                Assignar(p, "textBuit", buit);
                Assignar(p, "peuDelRebost", peu.gameObject);
                Assignar(p, "textTotal", total);
                TancarAmbElFons(ombra, p.Tancar);
                PrefabUtility.SaveAsPrefabAsset(arrel, UIGlobal);
                informe.Add("UIGlobal: inventari amb pestanyes (mosques, menjar, materials, objectes)");
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }

        // ---------------------------------------------------------------
        // UIGlobal: el compte (vincular amb Apple o Google, entrar en un altre mòbil)
        // ---------------------------------------------------------------

        private static void CompteAUIGlobal(List<string> informe)
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(UIGlobal);
            try
            {
                bool canvi = false;
                if (EinesDEscenes.TrobarFill(arrel.transform, "CanvasCompte") == null)
                {
                    Transform canvas = NouCanvas("CanvasCompte", 47, arrel.transform);
                    var (ombra, c) = Finestra("PanellDelCompte", canvas, 0.27f, 0.12f, 0.73f, 0.88f);
                    Localitzat(Text("TextTitol", c, 0.05f, 0.86f, 0.85f, 0.97f, "Account", LletraTitol, Color.black, TextAlignmentOptions.Left), "compte.titol");
                    Button tancar = CreuA(c, 0.86f, 0.87f, 0.97f, 0.985f);
                    TMP_Text estat = Text("TextEstat", c, 0.06f, 0.68f, 0.94f, 0.85f, "", LletraText, Color.black);
                    Button vApple = BotoA("BotoVincularApple", c, 0.1f, 0.55f, 0.9f, 0.66f, Color.black, "Link with Apple", LletraBoto);
                    vApple.image.color = Color.black;
                    TMP_Text tApple = vApple.GetComponentInChildren<TMP_Text>(true);
                    if (tApple != null) tApple.color = Color.white;
                    Button vGoogle = BotoA("BotoVincularGoogle", c, 0.1f, 0.42f, 0.9f, 0.53f, Color.white, "Link with Google", LletraBoto);
                    vGoogle.gameObject.AddComponent<Outline>().effectColor = Vora;
                    RectTransform entrar = Buit("SeccioDEntrar", c, 0.05f, 0.1f, 0.95f, 0.38f);
                    Localitzat(Text("TextEntrar", entrar, 0, 0.66f, 1, 1, "", LletraText, Vora), "compte.entrar_titol");
                    Button eApple = BotoA("BotoEntrarApple", entrar, 0.02f, 0.2f, 0.49f, 0.62f, Pergami, "Sign in with Apple", LletraPetita, "compte.entrar_apple");
                    Button eGoogle = BotoA("BotoEntrarGoogle", entrar, 0.51f, 0.2f, 0.98f, 0.62f, Pergami, "Sign in with Google", LletraPetita, "compte.entrar_google");
                    TMP_Text missatge = Text("TextMissatge", c, 0.05f, 0.01f, 0.95f, 0.1f, "", LletraPetita, Vermell);

                    var p = ombra.gameObject.AddComponent<PanellDelCompte>();
                    Assignar(p, "arrel", ombra.gameObject);
                    Assignar(p, "botoTancar", tancar);
                    Assignar(p, "textEstat", estat);
                    Assignar(p, "botoVincularApple", vApple);
                    Assignar(p, "textVincularApple", tApple);
                    Assignar(p, "botoVincularGoogle", vGoogle);
                    Assignar(p, "textVincularGoogle", vGoogle.GetComponentInChildren<TMP_Text>(true));
                    Assignar(p, "seccioDEntrar", entrar.gameObject);
                    Assignar(p, "botoEntrarApple", eApple);
                    Assignar(p, "botoEntrarGoogle", eGoogle);
                    Assignar(p, "textMissatge", missatge);
                    TancarAmbElFons(ombra, p.Tancar);
                    canvi = true;
                    informe.Add("UIGlobal: panell del compte (vincular amb Apple o Google)");
                }
                // Tancar la sessió i eliminar el compte (Apple exigeix poder-lo eliminar des del joc).
                var compte = arrel.GetComponentInChildren<PanellDelCompte>(true);
                if (compte != null)
                {
                    var so = new SerializedObject(compte);
                    Transform caixa = (so.FindProperty("textEstat").objectReferenceValue as TMP_Text)?.transform.parent;
                    if (caixa != null && so.FindProperty("botoTancarSessio").objectReferenceValue == null)
                    {
                        // Al lloc d'"Entrar", que només surt quan no està vinculat (mai alhora).
                        Button b = BotoA("BotoTancarSessio", caixa, 0.2f, 0.2f, 0.8f, 0.3f, Pergami, "Sign out", LletraPetita, "compte.tancar_sessio");
                        Assignar(compte, "botoTancarSessio", b);
                        canvi = true;
                        informe.Add("Compte: botó \"Tancar la sessió\"");
                    }
                    if (caixa != null && so.FindProperty("botoEliminarCompte").objectReferenceValue == null)
                    {
                        Button b = BotoA("BotoEliminarCompte", caixa, 0.3f, 0.105f, 0.7f, 0.155f, Pergami, "Delete account", LletraPetita - 8, "compte.eliminar");
                        TMP_Text t = b.GetComponentInChildren<TMP_Text>(true);
                        if (t != null) t.color = Vermell;
                        Assignar(compte, "botoEliminarCompte", b);
                        canvi = true;
                        informe.Add("Compte: botó \"Eliminar el compte\" (mou-los on vulguis)");
                    }
                }
                // El botó "Compte" als ajustos, a baix a l'esquerra (mou-lo on vulguis).
                var ajustos = arrel.GetComponentInChildren<PanellDeConfiguracio>(true);
                var arrelDAjustos = ajustos != null ? new SerializedObject(ajustos).FindProperty("arrel").objectReferenceValue as GameObject : null;
                if (arrelDAjustos != null && arrelDAjustos.GetComponentInChildren<BotoDelCompte>(true) == null)
                {
                    Button b = BotoA("BotoCompte", arrelDAjustos.transform, 0.03f, 0.03f, 0.3f, 0.12f, Taronja, "Account", LletraBoto, "compte.boto");
                    b.gameObject.AddComponent<BotoDelCompte>();
                    canvi = true;
                    informe.Add("Ajustos: botó \"Compte\" (a baix a l'esquerra)");
                }
                if (canvi) PrefabUtility.SaveAsPrefabAsset(arrel, UIGlobal);
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }

        // L'avís de privacitat (a sobre de tot, la primera vegada) i el panell de
        // comentaris amb el botó "Opinió" als ajustos. Només si no hi són.
        private static void PrivacitatIComentarisAUIGlobal(List<string> informe)
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(UIGlobal);
            try
            {
                bool canvi = false;
                if (EinesDEscenes.TrobarFill(arrel.transform, "CanvasPrivacitat") == null)
                {
                    Transform canvas = NouCanvas("CanvasPrivacitat", 120, arrel.transform);
                    // Fons opac: tapa el joc fins que s'accepta (sense tocar fora per tancar).
                    Image fons = Caixa("AvisDePrivacitat", canvas, 0, 0, 1, 1, new Color(0, 0, 0, 0.75f));
                    Image caixa = Caixa("Caixa", fons.transform, 0.2f, 0.12f, 0.8f, 0.88f, EinesDEscenes.Panell);
                    caixa.gameObject.AddComponent<Outline>().effectColor = Vora;
                    Localitzat(Text("TextTitol", caixa.transform, 0.05f, 0.84f, 0.95f, 0.97f, "Before you play", LletraTitol, Color.black), "privacitat.titol");
                    Localitzat(Text("Text", caixa.transform, 0.06f, 0.24f, 0.94f, 0.83f, "", LletraText, Color.black, TextAlignmentOptions.TopLeft), "privacitat.text");
                    Button llegir = BotoA("BotoLlegir", caixa.transform, 0.06f, 0.05f, 0.46f, 0.18f, Pergami, "Privacy policy", LletraPetita, "privacitat.llegir");
                    Button acceptar = BotoA("BotoAcceptar", caixa.transform, 0.52f, 0.05f, 0.94f, 0.18f, BotoVerd, "Accept", LletraBoto, "privacitat.acceptar");
                    var a = fons.gameObject.AddComponent<AvisDePrivacitat>();
                    Assignar(a, "arrel", fons.gameObject);
                    Assignar(a, "botoAcceptar", acceptar);
                    Assignar(a, "botoLlegir", llegir);
                    canvi = true;
                    informe.Add("UIGlobal: avís de privacitat (la primera vegada)");
                }
                if (EinesDEscenes.TrobarFill(arrel.transform, "CanvasComentaris") == null)
                {
                    Transform canvas = NouCanvas("CanvasComentaris", 48, arrel.transform);
                    var (ombra, c) = Finestra("PanellDeComentaris", canvas, 0.22f, 0.1f, 0.78f, 0.9f);
                    Localitzat(Text("TextTitol", c, 0.05f, 0.86f, 0.85f, 0.97f, "Tell us", LletraTitol, Color.black, TextAlignmentOptions.Left), "comentari.titol");
                    Button tancar = CreuA(c, 0.86f, 0.87f, 0.97f, 0.985f);
                    GameObject go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
                    go.name = "CampDelComentari";
                    var rt = (RectTransform)go.transform;
                    rt.SetParent(c, false);
                    rt.anchorMin = new Vector2(0.05f, 0.22f); rt.anchorMax = new Vector2(0.95f, 0.84f);
                    rt.offsetMin = rt.offsetMax = Vector2.zero;
                    var camp = go.GetComponent<TMP_InputField>();
                    camp.lineType = TMP_InputField.LineType.MultiLineNewline;
                    camp.pointSize = LletraText;
                    if (camp.textComponent != null) { camp.textComponent.alignment = TextAlignmentOptions.TopLeft; camp.textComponent.enableWordWrapping = true; }
                    if (camp.placeholder is TMP_Text pista)
                    {
                        Localitzat(pista, "comentari.pista");
                        pista.alignment = TextAlignmentOptions.TopLeft;
                        pista.enableWordWrapping = true;
                    }
                    Button enviar = BotoA("BotoEnviar", c, 0.55f, 0.05f, 0.95f, 0.18f, BotoVerd, "Send", LletraBoto, "comentari.enviar");
                    TMP_Text missatge = Text("TextMissatge", c, 0.05f, 0.05f, 0.53f, 0.18f, "", LletraPetita, Vora, TextAlignmentOptions.Left);

                    var p = ombra.gameObject.AddComponent<PanellDeComentaris>();
                    Assignar(p, "arrel", ombra.gameObject);
                    Assignar(p, "botoTancar", tancar);
                    Assignar(p, "camp", camp);
                    Assignar(p, "botoEnviar", enviar);
                    Assignar(p, "textMissatge", missatge);
                    TancarAmbElFons(ombra, p.Tancar);
                    canvi = true;
                    informe.Add("UIGlobal: panell de comentaris (Opinió)");
                }
                // El botó "Opinió" als ajustos, al costat del de Compte (mou-lo on vulguis).
                var ajustos = arrel.GetComponentInChildren<PanellDeConfiguracio>(true);
                var arrelDAjustos = ajustos != null ? new SerializedObject(ajustos).FindProperty("arrel").objectReferenceValue as GameObject : null;
                if (arrelDAjustos != null && arrelDAjustos.GetComponentInChildren<BotoDeComentaris>(true) == null)
                {
                    Button b = BotoA("BotoOpinio", arrelDAjustos.transform, 0.32f, 0.03f, 0.59f, 0.12f, Taronja, "Feedback", LletraBoto, "comentari.boto");
                    b.gameObject.AddComponent<BotoDeComentaris>();
                    canvi = true;
                    informe.Add("Ajustos: botó \"Opinió\"");
                }
                // "Privacitat dels anuncis": només es veu quan Google ho demana (UE).
                if (arrelDAjustos != null && arrelDAjustos.GetComponentInChildren<BotoDePrivacitatDAnuncis>(true) == null)
                {
                    Button b = BotoA("BotoPrivacitatAnuncis", arrelDAjustos.transform, 0.61f, 0.03f, 0.97f, 0.12f, Taronja, "Ad privacy", LletraPetita, "config.privacitat_anuncis");
                    b.gameObject.AddComponent<BotoDePrivacitatDAnuncis>();
                    canvi = true;
                    informe.Add("Ajustos: botó \"Privacitat dels anuncis\" (només surt a la UE)");
                }
                if (canvi) PrefabUtility.SaveAsPrefabAsset(arrel, UIGlobal);
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }

        // La configuració del servidor (Resources/Servidor) i l'esquema de tornada a iOS.
        [MenuItem("IdleFrogs/Servidor/Preparar la configuració")]
        public static void PrepararElServidor()
        {
            const string ruta = "Assets/_Project/Resources/Servidor.asset";
            var c = AssetDatabase.LoadAssetAtPath<ConfiguracioDelServidor>(ruta);
            if (c == null)
            {
                c = ScriptableObject.CreateInstance<ConfiguracioDelServidor>();
                AssetDatabase.CreateAsset(c, ruta);
            }
            var esquemes = new List<string>(PlayerSettings.iOS.iOSUrlSchemes ?? new string[0]);
            if (!esquemes.Contains(c.esquema)) { esquemes.Add(c.esquema); PlayerSettings.iOS.iOSUrlSchemes = esquemes.ToArray(); }
            AssetDatabase.SaveAssets();
            Selection.activeObject = c;
            EditorUtility.DisplayDialog("Servidor",
                "Posa la URL i la clau anon del projecte de Supabase a Resources/Servidor.\n\n" +
                $"iOS: l'esquema \"{c.esquema}\" ja és a Player Settings → Supported URL schemes.\n" +
                "Android: cal l'intent-filter al manifest (mira Servidor/CONFIGURAR.md).", "D'acord");
        }

        // ---------------------------------------------------------------
        // UIGlobal: el panell del "?" de l'ingrés idle (pantans i tren)
        // ---------------------------------------------------------------

        private static void CadenaAUIGlobal(List<string> informe)
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(UIGlobal);
            try
            {
                // Si ja hi és (i potser l'has retocat), no es toca.
                if (EinesDEscenes.TrobarFill(arrel.transform, "CanvasCadena") != null) { informe.Add("UIGlobal: CanvasCadena es conserva"); return; }
                Transform canvas = NouCanvas("CanvasCadena", 46, arrel.transform);
                var (ombra, c) = Finestra("PanellDeLaCadena", canvas, 0.28f, 0.22f, 0.72f, 0.78f);
                Localitzat(Text("TextTitol", c, 0.05f, 0.82f, 0.85f, 0.97f, "Production", LletraTitol, Color.black, TextAlignmentOptions.Left), "cadena.titol");
                Button tancar = CreuA(c, 0.86f, 0.84f, 0.97f, 0.98f);

                (TMP_Text valor, GameObject marca) Fila_(string nom, string clau, string icona, float y0, float y1)
                {
                    Image fons = Caixa(nom, c, 0.04f, y0, 0.96f, y1, Pergami);
                    fons.raycastTarget = false;
                    Image ic = Caixa("Icona", fons.transform, 0.02f, 0.1f, 0.17f, 0.9f, Color.white);
                    ic.preserveAspect = true;
                    ic.raycastTarget = false;
                    IconaDeBoto(ic, icona);
                    Localitzat(Text("TextNom", fons.transform, 0.2f, 0.1f, 0.5f, 0.9f, nom, LletraText, Color.black, TextAlignmentOptions.Left), clau);
                    TMP_Text v = Text("TextValor", fons.transform, 0.5f, 0.1f, 0.86f, 0.9f, "0/s", LletraSeccio, Color.black, TextAlignmentOptions.Right);
                    v.fontStyle = FontStyles.Bold;
                    TMP_Text m = Text("Marca", fons.transform, 0.87f, 0.05f, 0.98f, 0.95f, "!", 70, Vermell);
                    m.fontStyle = FontStyles.Bold;
                    return (v, m.gameObject);
                }
                var (pantans, marcaPantans) = Fila_("Pantans", "cadena.pantans", "icons/granotes.png", 0.56f, 0.78f);
                var (tren, marcaTren) = Fila_("Tren", "cadena.tren", "icons/IconaCarrega.png", 0.31f, 0.53f);
                Localitzat(Text("TextNota", c, 0.05f, 0.03f, 0.95f, 0.28f, "", LletraPetita, Vora), "cadena.nota");

                var p = ombra.gameObject.AddComponent<PanellDeLaCadena>();
                Assignar(p, "arrel", ombra.gameObject);
                Assignar(p, "botoTancar", tancar);
                Assignar(p, "textPantans", pantans);
                Assignar(p, "textTren", tren);
                Assignar(p, "marcaPantans", marcaPantans);
                Assignar(p, "marcaTren", marcaTren);
                TancarAmbElFons(ombra, p.Tancar);
                PrefabUtility.SaveAsPrefabAsset(arrel, UIGlobal);
                informe.Add("UIGlobal: panell de la producció (pantans i tren, el \"!\" al que frena)");
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }

        // El "?" a la dreta de l'ingrés idle. Només si encara no hi és (si l'has mogut, no es toca).
        private static bool BotoDeLaCadenaAlHUD()
        {
            if (Object.FindFirstObjectByType<BotoDeLaCadena>(FindObjectsInactive.Include) != null) return false;
            TextDeIngresIdle idle = Object.FindFirstObjectByType<TextDeIngresIdle>(FindObjectsInactive.Include);
            if (idle == null) return false;
            Image boto = Caixa("BotoDeLaCadena", idle.transform, 1f, 0.5f, 1f, 0.5f, Taronja);
            boto.sprite = Rodona;
            boto.rectTransform.pivot = new Vector2(0f, 0.5f);
            boto.rectTransform.sizeDelta = new Vector2(56, 56);
            boto.rectTransform.anchoredPosition = new Vector2(10, 0);
            boto.gameObject.AddComponent<Outline>().effectColor = Vora;
            boto.gameObject.AddComponent<Button>();
            TMP_Text t = Text("Text", boto.transform, 0, 0, 1, 1, "?", 40, Color.white);
            t.fontStyle = FontStyles.Bold;
            t.raycastTarget = false;
            boto.gameObject.AddComponent<BotoDeLaCadena>();
            Undo.RegisterCreatedObjectUndo(boto.gameObject, "Botó de la producció");
            return true;
        }

        // ---------------------------------------------------------------
        // UIGlobal: el calendari (l'obre el regal gratis de la botiga)
        // ---------------------------------------------------------------

        private static void CalendariAUIGlobal(List<string> informe)
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(UIGlobal);
            try
            {
                // Si ja hi és (i potser l'has retocat), no es toca.
                if (EinesDEscenes.TrobarFill(arrel.transform, "CanvasCalendari") != null) { informe.Add("UIGlobal: CanvasCalendari es conserva"); return; }
                // Per sobre de la botiga (40) i per sota de la informació (45).
                Transform canvas = NouCanvas("CanvasCalendari", 44, arrel.transform);
                var (ombra, c) = Finestra("PanellDelCalendari", canvas, 0.12f, 0.03f, 0.88f, 0.97f);
                TMP_Text titol = Text("TextTitol", c, 0.04f, 0.9f, 0.6f, 0.985f, "Daily reward", LletraTitol, Color.black, TextAlignmentOptions.Left);
                TMP_Text dia = Text("TextDia", c, 0.6f, 0.9f, 0.88f, 0.985f, "Day 1/31", LletraSeccio, Vora, TextAlignmentOptions.Right);
                Button tancar = CreuA(c, 0.9f, 0.91f, 0.985f, 0.99f);

                // Les 31 caselles, 7 per fila (la mida la calcula el panell en obrir-se).
                RectTransform graella = Buit("Graella", c, 0.02f, 0.165f, 0.98f, 0.895f);
                var g = graella.gameObject.AddComponent<GridLayoutGroup>();
                g.spacing = new Vector2(10, 10);
                g.padding = new RectOffset(8, 8, 8, 8);
                g.childAlignment = TextAnchor.UpperCenter;
                g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                g.constraintCount = 7;
                g.cellSize = new Vector2(150, 150);
                CasellaDelCalendari casella = CasellaDelCalendari(graella);

                Button recollir = BotoA("BotoRecollir", c, 0.25f, 0.025f, 0.49f, 0.145f, BotoVerd, "Claim", LletraBoto);
                Button x2 = BotoA("BotoX2Anunci", c, 0.51f, 0.025f, 0.75f, 0.145f, Taronja, "x2 Video", LletraBoto);

                var p = ombra.gameObject.AddComponent<PanellDelCalendari>();
                Assignar(p, "arrel", ombra.gameObject);
                Assignar(p, "titol", titol);
                Assignar(p, "textDia", dia);
                Assignar(p, "graella", graella);
                Assignar(p, "plantilla", casella);
                Assignar(p, "botoRecollir", recollir);
                Assignar(p, "textRecollir", recollir.GetComponentInChildren<TMP_Text>(true));
                Assignar(p, "botoX2Anunci", x2);
                Assignar(p, "textX2Anunci", x2.GetComponentInChildren<TMP_Text>(true));
                Assignar(p, "botoTancar", tancar);
                TancarAmbElFons(ombra, p.Tancar);
                PrefabUtility.SaveAsPrefabAsset(arrel, UIGlobal);
                informe.Add("UIGlobal: calendari de 31 caselles (l'obre el regal gratis)");
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }

        private static CasellaDelCalendari CasellaDelCalendari(Transform pare)
        {
            Image fons = Caixa("CasellaDelCalendari", pare, 0, 0, 1, 1, Pergami);
            fons.gameObject.AddComponent<Outline>().effectColor = Vora;
            Button b = fons.gameObject.AddComponent<Button>();
            ColorBlock colors = b.colors;
            colors.disabledColor = Color.white;
            b.colors = colors;
            TMP_Text dia = Text("TextDia", fons.transform, 0.04f, 0.7f, 0.96f, 0.98f, "Day 1", LletraPetita, Vora);
            dia.fontStyle = FontStyles.Bold;
            TMP_Text premi = Text("TextPremi", fons.transform, 0.04f, 0.04f, 0.96f, 0.7f, "", LletraPetita, Color.black);
            premi.raycastTarget = false;
            dia.raycastTarget = false;
            // El check de les recollides, per sobre de tot.
            Image marca = Caixa("Marca", fons.transform, 0.5f, 0.02f, 0.98f, 0.5f, VerdMarca);
            marca.sprite = Rodona;
            marca.preserveAspect = true;
            marca.raycastTarget = false;
            Check(marca.transform);
            var c = fons.gameObject.AddComponent<CasellaDelCalendari>();
            Assignar(c, "fons", fons);
            Assignar(c, "boto", b);
            Assignar(c, "textDia", dia);
            Assignar(c, "textPremi", premi);
            Assignar(c, "marca", marca.gameObject);
            return c;
        }

    }
}
