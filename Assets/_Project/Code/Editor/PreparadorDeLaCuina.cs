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

            CrearElsDades(informe);
            AfegirASistemes<GestorDeLaCuina>();
            QuatreTerritoris(informe);
            TocsAlsPantans(informe);
            InventariAUIGlobal(informe);
            Escena(tenda, informe);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("PreparadorDeLaCuina:\n- " + string.Join("\n- ", informe));
            EditorUtility.DisplayDialog("Cuina", string.Join("\n", informe) +
                "\n\nCol·loca els clients del taulell davant del restaurant i desa l'escena.", "D'acord");
        }

        // ---------------------------------------------------------------
        // Ingredients, plats i config
        // ---------------------------------------------------------------

        private static void CrearElsDades(List<string> informe)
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

            (string id, string en, string es, string ca, Color c, int t, int p)[] ings =
            {
                ("ing_blava", "Blue fly", "Mosca azul", "Mosca blava", new Color(0.24f, 0.47f, 0.9f), 0, 0),
                ("ing_vermella", "Red fly", "Mosca roja", "Mosca vermella", new Color(0.86f, 0.24f, 0.2f), 0, 2),
                ("ing_verda", "Green fly", "Mosca verde", "Mosca verda", new Color(0.27f, 0.7f, 0.27f), 0, 5),
                ("ing_mosquit", "Mosquito", "Mosquito", "Mosquit", new Color(0.6f, 0.6f, 0.63f), 0, 9),
                ("ing_libellula", "Dragonfly", "Libélula", "Libèl·lula", new Color(0.16f, 0.78f, 0.82f), 0, 14),
                ("ing_escarabat", "Beetle", "Escarabajo", "Escarabat", new Color(0.47f, 0.31f, 0.16f), 1, 0),
                ("ing_cuc_llum", "Firefly", "Luciérnaga", "Cuc de llum", new Color(0.94f, 0.86f, 0.24f), 1, 4),
                ("ing_papallona", "Butterfly", "Mariposa", "Papallona", new Color(0.94f, 0.51f, 0.78f), 1, 8),
                ("ing_abella", "Bee", "Abeja", "Abella", new Color(0.96f, 0.63f, 0.16f), 1, 12),
                ("ing_grill", "Cricket", "Grillo", "Grill", new Color(0.16f, 0.43f, 0.2f), 1, 17),
            };
            var ingredients = new Dictionary<string, IngredientSO>();
            foreach (var x in ings)
            {
                IngredientSO so = Asset<IngredientSO>($"{Dades}/Ingredients/{x.id}.asset");
                so.id = x.id;
                so.nom = new TextTraduit { angles = x.en, castella = x.es, catala = x.ca };
                so.color = x.c;
                so.territori = x.t;
                so.pantaMinim = x.p;
                if (so.icona == null) so.icona = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{x.id}.png");
                EditorUtility.SetDirty(so);
                ingredients[x.id] = so;
            }

            (string id, string en, string es, string ca, (string, int)[] recepta)[] plats =
            {
                ("plat_broqueta", "Fly skewer", "Brocheta de moscas", "Broqueta de mosques", new[] { ("ing_blava", 2), ("ing_vermella", 1) }),
                ("plat_amanida", "Mosquito salad", "Ensalada de mosquitos", "Amanida de mosquits", new[] { ("ing_mosquit", 2), ("ing_verda", 2) }),
                ("plat_sopa", "Dragonfly soup", "Sopa de libélula", "Sopa de libèl·lula", new[] { ("ing_libellula", 1), ("ing_verda", 1), ("ing_blava", 1) }),
                ("plat_taco", "Beetle taco", "Taco de escarabajo", "Taco d'escarabat", new[] { ("ing_escarabat", 2), ("ing_vermella", 1) }),
                ("plat_pastis", "Firefly pie", "Pastel de luciérnaga", "Pastís de cuc de llum", new[] { ("ing_cuc_llum", 2), ("ing_abella", 1) }),
                ("plat_hamburguesa", "Cricket burger", "Hamburguesa de grillo", "Hamburguesa de grill", new[] { ("ing_grill", 2), ("ing_papallona", 1), ("ing_verda", 1) }),
            };
            var llistaDePlats = new List<PlatSO>();
            foreach (var x in plats)
            {
                PlatSO so = Asset<PlatSO>($"{Dades}/Plats/{x.id}.asset");
                so.id = x.id;
                so.nom = new TextTraduit { angles = x.en, castella = x.es, catala = x.ca };
                so.segonsDeCuina = 6f;
                so.ingredients = x.recepta.Select(r => new QuantitatDIngredient { ingredient = ingredients[r.Item1], quantitat = r.Item2 }).ToList();
                so.color = ingredients[x.recepta[0].Item1].color;
                if (so.icona == null) so.icona = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{x.id}.png");
                EditorUtility.SetDirty(so);
                llistaDePlats.Add(so);
            }

            CuinaConfigSO config = Asset<CuinaConfigSO>(Config);
            config.ingredients = ings.Select(x => ingredients[x.id]).ToList();
            config.plats = llistaDePlats;
            EditorUtility.SetDirty(config);
            informe.Add($"Resources/Cuina: {config.ingredients.Count} ingredients i {config.plats.Count} plats");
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

        private static void Escena(Tenda tenda, List<string> informe)
        {
            foreach (string nom in new[] { "CanvasCuina", "TaulellDeComandes", "EfecteDIngredient" })
            {
                GameObject vell = GameObject.Find(nom);
                if (vell != null) Undo.DestroyObjectImmediate(vell);
            }

            Transform canvas = NouCanvas("CanvasCuina", 10, null);
            Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Cuina");
            PanellDelPanta(canvas);
            PanellDeCuina(canvas);
            PanellDeComandes(canvas);
            informe.Add("CanvasCuina: panell del pantà, cuina i comandes");

            // El botó de comandes, al costat del de la botiga.
            var botiga = Object.FindObjectsByType<BotoDePanellGlobal>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(b => new SerializedObject(b).FindProperty("accio").enumValueIndex == (int)AccioDeBoto.Botiga);
            if (botiga != null && botiga.transform.parent.Find("BotoComandes") == null)
            {
                var ref_ = (RectTransform)botiga.transform;
                Image img = Caixa("BotoComandes", ref_.parent, 0, 0, 0, 0, Taronja);
                var r = img.rectTransform;
                r.anchorMin = ref_.anchorMin; r.anchorMax = ref_.anchorMax; r.pivot = ref_.pivot;
                r.sizeDelta = ref_.sizeDelta;
                r.anchoredPosition = ref_.anchoredPosition - new Vector2(ref_.sizeDelta.x * 1.15f, 0);
                img.gameObject.AddComponent<Button>();
                Localitzat(Text("Text", r, 0, -0.35f, 1, 0, "Orders", 22, Color.black), "comandes.titol");
                TMP_Text nombre = Text("Nombre", r, 0.1f, 0.1f, 0.9f, 0.9f, "0", 40, Color.white);
                var b = img.gameObject.AddComponent<BotoDeComandes>();
                Assignar(b, "textNombre", nombre);
                Undo.RegisterCreatedObjectUndo(img.gameObject, "Botó de comandes");
                informe.Add("HUD: botó de comandes al costat de la botiga");
            }

            // El taulell: 6 llocs en fila davant del restaurant.
            var taulell = new GameObject("TaulellDeComandes");
            Undo.RegisterCreatedObjectUndo(taulell, "Taulell");
            taulell.transform.position = tenda.transform.position + new Vector3(-3f, -1.6f, 0);
            for (int i = 0; i < 6; i++)
            {
                var lloc = new GameObject($"Lloc {i + 1}");
                lloc.transform.SetParent(taulell.transform, false);
                lloc.transform.localPosition = new Vector3(i * 1.2f, 0, 0);
            }
            taulell.AddComponent<TaulellDeComandes>();
            new GameObject("EfecteDIngredient").AddComponent<EfecteDIngredient>();
            informe.Add("TaulellDeComandes (6 llocs) i EfecteDIngredient");
        }

        private static Transform NouCanvas(string nom, int ordre, Transform pare)
        {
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

        private static void TancarAmbElFons(Image ombra, UnityEngine.Events.UnityAction tancar)
        {
            Button b = ombra.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, tancar);
        }

        private static void PanellDelPanta(Transform canvas)
        {
            var (ombra, c) = Finestra("PanellDelPanta", canvas, 0.27f, 0.12f, 0.73f, 0.88f);
            TMP_Text titol = Text("TextTitol", c, 0.05f, 0.88f, 0.85f, 0.98f, "Pantà", 52, Color.black);
            Button tancar = Creu(c, 0.88f, 0.89f, 0.98f, 0.99f);

            Localitzat(Text("MesDiners", c, 0.05f, 0.78f, 0.45f, 0.86f, "More money", 32, Vora, TextAlignmentOptions.Left), "panta.mes_diners");
            Localitzat(Text("MesIngredients", c, 0.55f, 0.78f, 0.95f, 0.86f, "More ingredients", 32, Vora, TextAlignmentOptions.Right), "panta.mes_ingredients");
            Slider slider = Barra("Control", c, 0.05f, 0.7f, 0.95f, 0.78f);
            TMP_Text diners = Text("TextDiners", c, 0.05f, 0.62f, 0.5f, 0.7f, "", 32, Color.black, TextAlignmentOptions.Left);
            TMP_Text ingr = Text("TextIngredients", c, 0.5f, 0.62f, 0.95f, 0.7f, "", 30, Color.black, TextAlignmentOptions.Right);

            Localitzat(Text("Mosques", c, 0.05f, 0.53f, 0.95f, 0.6f, "Flies to catch", 36, Color.black), "panta.mosques");
            RectTransform llista = Llista("Llista", c, 0.04f, 0.04f, 0.96f, 0.52f, new Vector2(190, 210));
            BotoDIngredient plantilla = BotoDeMosca(llista);

            var p = ombra.gameObject.AddComponent<PanellDelPanta>();
            Assignar(p, "arrel", ombra.gameObject);
            Assignar(p, "textTitol", titol);
            Assignar(p, "botoTancar", tancar);
            Assignar(p, "control", slider);
            Assignar(p, "textDiners", diners);
            Assignar(p, "textIngredients", ingr);
            Assignar(p, "contingut", llista);
            Assignar(p, "plantilla", plantilla);
            TancarAmbElFons(ombra, p.Tancar);
        }

        private static BotoDIngredient BotoDeMosca(Transform pare)
        {
            Image fons = Caixa("BotoDIngredient", pare, 0, 0, 1, 1, Pergami);
            Button b = fons.gameObject.AddComponent<Button>();
            Image icona = Caixa("Icona", fons.transform, 0.15f, 0.35f, 0.85f, 0.95f, Color.white);
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            Image marca = Caixa("Marca", fons.transform, 0.72f, 0.78f, 0.98f, 0.98f, new Color(0.2f, 0.7f, 0.25f));
            marca.raycastTarget = false;
            Text("V", marca.transform, 0, 0, 1, 1, "✓", 30, Color.white);
            TMP_Text nom = Text("TextNom", fons.transform, 0.03f, 0.14f, 0.97f, 0.34f, "", 24, Color.black);
            TMP_Text bloqueig = Text("TextBloqueig", fons.transform, 0.03f, 0.01f, 0.97f, 0.15f, "", 20, Vermell);
            var c = fons.gameObject.AddComponent<BotoDIngredient>();
            Assignar(c, "boto", b);
            Assignar(c, "icona", icona);
            Assignar(c, "marca", marca.gameObject);
            Assignar(c, "textNom", nom);
            Assignar(c, "textBloqueig", bloqueig);
            Assignar(c, "fons", fons);
            return c;
        }

        private static void PanellDeCuina(Transform canvas)
        {
            var (ombra, c) = Finestra("PanellDeCuina", canvas, 0.04f, 0.05f, 0.96f, 0.95f);
            Localitzat(Text("TextTitol", c, 0.03f, 0.92f, 0.5f, 0.99f, "Kitchen", 52, Color.black, TextAlignmentOptions.Left), "cuina.titol");
            Button tancar = Creu(c, 0.93f, 0.92f, 0.99f, 0.995f);
            TMP_Text missatge = Text("TextMissatge", c, 0.3f, 0.92f, 0.9f, 0.99f, "", 32, Vermell);

            // Catàleg (esquerra).
            Localitzat(Text("Receptes", c, 0.02f, 0.86f, 0.48f, 0.92f, "Recipes", 36, Vora, TextAlignmentOptions.Left), "cuina.receptes");
            RectTransform cataleg = Llista("Cataleg", c, 0.02f, 0.24f, 0.48f, 0.86f);
            TargetaDeRecepta recepta = Recepta(cataleg);

            // Cua (dreta).
            Localitzat(Text("Cuinant", c, 0.52f, 0.86f, 0.8f, 0.92f, "Cooking", 36, Vora, TextAlignmentOptions.Left), "cuina.cua_titol");
            TMP_Text textCua = Text("TextCua", c, 0.8f, 0.86f, 0.98f, 0.92f, "0/100", 32, Color.black, TextAlignmentOptions.Right);
            RectTransform cua = Llista("Cua", c, 0.52f, 0.36f, 0.98f, 0.86f, new Vector2(110, 110));
            Localitzat(Text("Pista", cua.parent.parent, 0.05f, 0.4f, 0.95f, 0.6f, "", 28, new Color(0, 0, 0, 0.35f)), "cuina.arrossega")
                .transform.SetAsFirstSibling();
            CasellaDeCuina casellaCua = Casella(cua, "CasellaCua", true, false);
            Button perComandes = Boto("BotoPerALesComandes", c, 0.52f, 0.25f, 0.98f, 0.34f, BotoVerd, "Cook for orders", 34, "cuina.per_comandes");

            // Rebost (a baix).
            Localitzat(Text("Rebost", c, 0.02f, 0.18f, 0.3f, 0.23f, "Pantry", 32, Vora, TextAlignmentOptions.Left), "cuina.rebost");
            TMP_Text textInventari = Text("TextInventari", c, 0.3f, 0.18f, 0.98f, 0.23f, "0/300", 30, Color.black, TextAlignmentOptions.Right);
            RectTransform rebost = Llista("RebostLlista", c, 0.02f, 0.02f, 0.98f, 0.18f, new Vector2(110, 130));
            CasellaDeCuina casellaRebost = Casella(rebost, "CasellaRebost", false, true);

            Image fantasma = Caixa("Fantasma", c, 0.5f, 0.5f, 0.5f, 0.5f, Color.white);
            fantasma.rectTransform.sizeDelta = new Vector2(110, 110);
            fantasma.raycastTarget = false;
            fantasma.preserveAspect = true;

            var p = ombra.gameObject.AddComponent<PanellDeCuina>();
            Assignar(p, "arrel", ombra.gameObject);
            Assignar(p, "botoTancar", tancar);
            Assignar(p, "contingutDelCataleg", cataleg);
            Assignar(p, "plantillaDeRecepta", recepta);
            Assignar(p, "zonaDeLaCua", (RectTransform)cua.parent.parent);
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

        private static TargetaDeRecepta Recepta(Transform pare)
        {
            Image fons = Caixa("TargetaDeRecepta", pare, 0, 0, 1, 1, Pergami);
            fons.gameObject.AddComponent<LayoutElement>().preferredHeight = 150;
            Button b = fons.gameObject.AddComponent<Button>();
            Image icona = Caixa("Icona", fons.transform, 0.01f, 0.08f, 0.2f, 0.92f, Color.white);
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            TMP_Text nom = Text("TextNom", fons.transform, 0.22f, 0.55f, 0.82f, 0.95f, "", 34, Color.black, TextAlignmentOptions.Left);
            TMP_Text temps = Text("TextTemps", fons.transform, 0.82f, 0.55f, 0.98f, 0.95f, "6s", 30, Vora, TextAlignmentOptions.Right);
            TMP_Text ingr = Text("TextIngredients", fons.transform, 0.22f, 0.08f, 0.98f, 0.55f, "", 26, Color.black, TextAlignmentOptions.Left);
            TMP_Text bloqueig = Text("TextBloqueig", fons.transform, 0.22f, 0.08f, 0.98f, 0.55f, "", 26, Vermell, TextAlignmentOptions.Left);
            var t = fons.gameObject.AddComponent<TargetaDeRecepta>();
            Assignar(t, "boto", b);
            Assignar(t, "icona", icona);
            Assignar(t, "textNom", nom);
            Assignar(t, "textIngredients", ingr);
            Assignar(t, "textTemps", temps);
            Assignar(t, "textBloqueig", bloqueig);
            Assignar(t, "fons", fons);
            return t;
        }

        // Una casella: icona i número (i la barra de progrés, a la cua).
        private static CasellaDeCuina Casella(Transform pare, string nom, bool ambProgres, bool numeroABaix)
        {
            Image fons = Caixa(nom, pare, 0, 0, 1, 1, Pergami);
            Button b = fons.gameObject.AddComponent<Button>();
            if (!ambProgres) b.interactable = false;
            Image icona = Caixa("Icona", fons.transform, 0.1f, numeroABaix ? 0.3f : 0.12f, 0.9f, 0.95f, Color.white);
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            TMP_Text text = Text("Text", fons.transform, 0.02f, 0.02f, 0.98f, 0.3f, "", 26, Color.black);
            RectTransform progres = null;
            if (ambProgres)
            {
                Image barra = Caixa("Progres", fons.transform, 0, 0, 1, 0.1f, BotoVerd);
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

        private static void PanellDeComandes(Transform canvas)
        {
            var (ombra, c) = Finestra("PanellDeComandes", canvas, 0.14f, 0.05f, 0.86f, 0.95f);
            Localitzat(Text("TextTitol", c, 0.03f, 0.92f, 0.6f, 0.99f, "Orders", 52, Color.black, TextAlignmentOptions.Left), "comandes.titol");
            Button tancar = Creu(c, 0.92f, 0.92f, 0.99f, 0.995f);
            RectTransform llista = Llista("Llista", c, 0.02f, 0.12f, 0.98f, 0.91f);
            TargetaDeComanda plantilla = Comanda(llista);
            Button cuina = Boto("BotoCuina", c, 0.03f, 0.02f, 0.33f, 0.1f, Taronja, "Kitchen", 34, "comandes.cuina");
            Localitzat(Text("Rebost", c, 0.5f, 0.02f, 0.75f, 0.1f, "Pantry", 30, Vora, TextAlignmentOptions.Right), "cuina.rebost");
            TMP_Text inventari = Text("TextInventari", c, 0.76f, 0.02f, 0.97f, 0.1f, "0/300", 30, Color.black, TextAlignmentOptions.Right);

            var p = ombra.gameObject.AddComponent<PanellDeComandes>();
            Assignar(p, "arrel", ombra.gameObject);
            Assignar(p, "botoTancar", tancar);
            Assignar(p, "contingut", llista);
            Assignar(p, "plantilla", plantilla);
            Assignar(p, "botoCuina", cuina);
            Assignar(p, "textInventari", inventari);
            TancarAmbElFons(ombra, p.Tancar);
        }

        private static TargetaDeComanda Comanda(Transform pare)
        {
            Image fons = Caixa("TargetaDeComanda", pare, 0, 0, 1, 1, Pergami);
            fons.gameObject.AddComponent<LayoutElement>().preferredHeight = 170;
            Image insignia = Caixa("Insignia", fons.transform, 0.01f, 0.15f, 0.1f, 0.85f, Color.gray);
            TMP_Text rang = Text("TextRang", insignia.transform, 0, 0, 1, 1, "F", 60, Color.white);

            RectTransform linies = Buit("Linies", fons.transform, 0.12f, 0.08f, 0.58f, 0.92f);
            var h = linies.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 10;
            h.childControlWidth = false; h.childControlHeight = false;
            h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            h.childAlignment = TextAnchor.MiddleLeft;
            CasellaDeCuina linia = Casella(linies, "Linia", false, true);
            ((RectTransform)linia.transform).sizeDelta = new Vector2(120, 140);

            TMP_Text recompensa = Text("TextRecompensa", fons.transform, 0.58f, 0.52f, 0.8f, 0.92f, "", 34, Color.black);
            Button servir = Boto("BotoServir", fons.transform, 0.58f, 0.1f, 0.86f, 0.48f, BotoVerd, "Serve", 32, "comandes.servir");
            Button rebutjar = Boto("BotoRebutjar", fons.transform, 0.88f, 0.25f, 0.98f, 0.75f, Vermell, "X", 40);
            TMP_Text espera = Text("TextEspera", fons.transform, 0.12f, 0.2f, 0.98f, 0.8f, "", 34, Vora);

            var t = fons.gameObject.AddComponent<TargetaDeComanda>();
            Assignar(t, "fons", fons);
            Assignar(t, "insignia", insignia);
            Assignar(t, "textRang", rang);
            Assignar(t, "linies", linies);
            Assignar(t, "plantillaDeLinia", linia);
            Assignar(t, "textRecompensa", recompensa);
            Assignar(t, "botoServir", servir);
            Assignar(t, "botoRebutjar", rebutjar);
            Assignar(t, "textEspera", espera);
            return t;
        }

        // ---------------------------------------------------------------
        // UIGlobal: l'inventari
        // ---------------------------------------------------------------

        private static void InventariAUIGlobal(List<string> informe)
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(UIGlobal);
            try
            {
                Transform vell = arrel.transform.Find("CanvasInventari");
                if (vell != null) Object.DestroyImmediate(vell.gameObject);
                Transform canvas = NouCanvas("CanvasInventari", 43, arrel.transform);
                var (ombra, c) = Finestra("PanellDInventari", canvas, 0.25f, 0.1f, 0.75f, 0.9f);
                TMP_Text titol = Text("TextTitol", c, 0.04f, 0.9f, 0.86f, 0.98f, "Inventory", 46, Color.black, TextAlignmentOptions.Left);
                Button tancar = Creu(c, 0.88f, 0.9f, 0.98f, 0.99f);
                RectTransform llista = Llista("Llista", c, 0.03f, 0.1f, 0.97f, 0.88f, new Vector2(400, 110));
                CasellaDeCuina casella = CasellaHoritzontal(llista);
                TMP_Text total = Text("TextTotal", c, 0.5f, 0.02f, 0.96f, 0.09f, "0/300", 34, Color.black, TextAlignmentOptions.Right);
                TMP_Text buit = Text("TextBuit", c, 0.1f, 0.4f, 0.9f, 0.6f, "", 34, Vora);
                Localitzat(buit, "inventari.buit");

                var p = ombra.gameObject.AddComponent<PanellDInventari>();
                Assignar(p, "arrel", ombra.gameObject);
                Assignar(p, "botoTancar", tancar);
                Assignar(p, "textTitol", titol);
                Assignar(p, "contingut", llista);
                Assignar(p, "plantilla", casella);
                Assignar(p, "textTotal", total);
                Assignar(p, "textBuit", buit);
                TancarAmbElFons(ombra, p.Tancar);
                PrefabUtility.SaveAsPrefabAsset(arrel, UIGlobal);
                informe.Add("UIGlobal: panell d'inventari (el botó del mapa l'obre)");
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }

        private static CasellaDeCuina CasellaHoritzontal(Transform pare)
        {
            Image fons = Caixa("CasellaDInventari", pare, 0, 0, 1, 1, Pergami);
            Image icona = Caixa("Icona", fons.transform, 0.02f, 0.08f, 0.24f, 0.92f, Color.white);
            icona.preserveAspect = true;
            icona.raycastTarget = false;
            TMP_Text text = Text("Text", fons.transform, 0.27f, 0.05f, 0.98f, 0.95f, "", 30, Color.black, TextAlignmentOptions.Left);
            var c = fons.gameObject.AddComponent<CasellaDeCuina>();
            Assignar(c, "icona", icona);
            Assignar(c, "text", text);
            return c;
        }

        private static Slider Barra(string nom, Transform pare, float x0, float y0, float x1, float y1)
        {
            GameObject go = DefaultControls.CreateSlider(new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            });
            go.name = nom;
            go.transform.SetParent(pare, false);
            Ancorar((RectTransform)go.transform, x0, y0, x1, y1);
            Slider s = go.GetComponent<Slider>();
            s.minValue = 0; s.maxValue = 1; s.value = 0.5f;
            if (s.handleRect != null) s.handleRect.sizeDelta = new Vector2(50, 0);
            return s;
        }
    }
}
