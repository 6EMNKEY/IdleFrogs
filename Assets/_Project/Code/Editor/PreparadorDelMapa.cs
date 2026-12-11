using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IdleFrogs.Game;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // Muntatge del mapa com a escena pròpia. Dos menús, en ordre:
    //
    // 1. Amb l'escena del país oberta: hi afegeix EscenaDelPais, treu els
    //    sistemes globals de l'escena i en fa Resources/Sistemes i
    //    Resources/UIGlobal (els instancia Arrencada en arrencar), posa
    //    BotoDePanellGlobal als botons del HUD i treu el panell de mapa vell.
    // 2. Crea Assets/Scenes/Mapa.unity amb la càmera, els països, els llocs,
    //    el HUD i el GestorDelMapa, i el posa a la llista d'escenes del build.
    //
    // Fes un commit abans: el pas 1 mou objectes de l'escena.
    public static class PreparadorDelMapa
    {
        private const string Recursos = "Assets/_Project/Resources";
        private const string RutaDelMapa = "Assets/Scenes/Mapa.unity";

        // ---------------------------------------------------------------
        // 1. L'escena del país
        // ---------------------------------------------------------------

        [MenuItem("IdleFrogs/Mapa/1. Preparar l'escena del país")]
        public static void PrepararElPais()
        {
            Scene escena = SceneManager.GetActiveScene();
            if (!EditorUtility.DisplayDialog("Preparar l'escena del país",
                    $"Es modificarà {escena.name}: es treuen els sistemes globals cap a Resources/Sistemes i " +
                    "la confirmació i la botiga cap a Resources/UIGlobal. Has fet un commit abans?", "Endavant", "Cancel·lar"))
                return;

            System.IO.Directory.CreateDirectory(Recursos);
            var informe = new List<string>();

            // EscenaDelPais amb les seves peces.
            var pais = Object.FindFirstObjectByType<EscenaDelPais>(FindObjectsInactive.Include);
            if (pais == null)
            {
                var go = new GameObject("EscenaDelPais");
                Undo.RegisterCreatedObjectUndo(go, "EscenaDelPais");
                pais = go.AddComponent<EscenaDelPais>();
            }
            var so = new SerializedObject(pais);
            so.FindProperty("llistaDePantans").objectReferenceValue = Object.FindFirstObjectByType<LlistaDePantans>(FindObjectsInactive.Include);
            so.FindProperty("tren").objectReferenceValue = Object.FindFirstObjectByType<ControladorTren>(FindObjectsInactive.Include);
            so.FindProperty("estacio").objectReferenceValue = Object.FindFirstObjectByType<Estacio>(FindObjectsInactive.Include);
            so.FindProperty("tenda").objectReferenceValue = Object.FindFirstObjectByType<Tenda>(FindObjectsInactive.Include);
            so.ApplyModifiedPropertiesWithoutUndo();
            informe.Add("EscenaDelPais connectat");

            // Els botons del HUD que obrien panells que ara són globals.
            BotoGlobal(Object.FindFirstObjectByType<PanellDeBotiga>(FindObjectsInactive.Include), "botoObrir", AccioDeBoto.Botiga, informe);
            BotoGlobal(Object.FindFirstObjectByType<PanellDeConfiguracio>(FindObjectsInactive.Include), "botoObrir", AccioDeBoto.Configuracio, informe);
            GameObject botoMapa = BuscarPerNom("BotoMapa");
            if (botoMapa != null && botoMapa.GetComponent<Button>() != null && botoMapa.GetComponent<BotoDePanellGlobal>() == null)
            {
                var b = Undo.AddComponent<BotoDePanellGlobal>(botoMapa);
                var sb = new SerializedObject(b);
                sb.FindProperty("accio").enumValueIndex = (int)AccioDeBoto.Mapa;
                sb.ApplyModifiedPropertiesWithoutUndo();
                informe.Add("BotoMapa → obre l'escena del mapa");
            }

            // El panell de mapa vell (el seu script ja no existeix).
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (go != null && go.name == "PanellDeMapa" && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0)
                {
                    Undo.DestroyObjectImmediate(go);
                    informe.Add("Panell de mapa vell esborrat");
                    break;
                }

            // Sistemes: els gestors globals, cadascun amb el seu objecte.
            var sistemes = new GameObject("Sistemes");
            foreach (Component c in new Component[]
            {
                Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include),
                Object.FindFirstObjectByType<CurrencyManager>(FindObjectsInactive.Include),
                Object.FindFirstObjectByType<GestorDeBotiga>(FindObjectsInactive.Include),
                Object.FindFirstObjectByType<GestorDePaisos>(FindObjectsInactive.Include),
                Object.FindFirstObjectByType<GestorDAudio>(FindObjectsInactive.Include),
            })
            {
                if (c == null) continue;
                c.transform.SetParent(sistemes.transform, false);
                informe.Add($"{c.GetType().Name} → Sistemes");
            }
            GuardarPrefab(sistemes, "Sistemes", informe);

            // UIGlobal: la confirmació (amb el seu Canvas) i la botiga (en un
            // Canvas nou com el de les finestres, per sota de la confirmació).
            var ui = new GameObject("UIGlobal");
            var confirmacio = Object.FindFirstObjectByType<FinestraDeConfirmacio>(FindObjectsInactive.Include);
            Canvas canvasDeConfirmacio = confirmacio != null ? confirmacio.GetComponentInParent<Canvas>(true) : null;
            if (canvasDeConfirmacio != null)
            {
                canvasDeConfirmacio.rootCanvas.transform.SetParent(ui.transform, false);
                informe.Add("Canvas de la confirmació → UIGlobal");
            }
            MoureAUnCanvasNou<PanellDeBotiga>(ui, "CanvasBotiga", 40, informe);
            MoureAUnCanvasNou<PanellDInformacioDeProducte>(ui, "CanvasInformacio", 45, informe);
            MoureAUnCanvasNou<PanellDeConfiguracio>(ui, "CanvasConfiguracio", 42, informe);
            MoureAUnCanvasNou<EfecteDeToc>(ui, "CanvasEspurnes", 110, informe);
            GuardarPrefab(ui, "UIGlobal", informe);

            AfegirAlBuild(escena.path, 0);
            EditorSceneManager.MarkSceneDirty(escena);
            Debug.Log("PreparadorDelMapa:\n- " + string.Join("\n- ", informe));
            EditorUtility.DisplayDialog("Fet", string.Join("\n", informe) + "\n\nDesa l'escena.", "D'acord");
        }

        private static void BotoGlobal(MonoBehaviour panell, string camp, AccioDeBoto accio, List<string> informe)
        {
            if (panell == null) return;
            var so = new SerializedObject(panell);
            SerializedProperty p = so.FindProperty(camp);
            var boto = p != null ? p.objectReferenceValue as Button : null;
            if (boto == null) return;
            if (boto.GetComponent<BotoDePanellGlobal>() == null)
            {
                var b = Undo.AddComponent<BotoDePanellGlobal>(boto.gameObject);
                var sb = new SerializedObject(b);
                sb.FindProperty("accio").enumValueIndex = (int)accio;
                sb.ApplyModifiedPropertiesWithoutUndo();
            }
            // El panell serà al prefab i no pot apuntar a l'escena.
            p.objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            informe.Add($"{boto.name} → {accio} (BotoDePanellGlobal)");
        }

        // Treu el panell del seu Canvas i el posa en un de nou amb la mateixa
        // configuració (escalat, raycaster) i l'ordre que li toca.
        private static void MoureAUnCanvasNou<T>(GameObject ui, string nom, int ordre, List<string> informe) where T : MonoBehaviour
        {
            T panell = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
            if (panell == null) return;
            Canvas original = panell.GetComponentInParent<Canvas>(true);
            if (original == null) return;
            original = original.rootCanvas;
            if (original.transform.IsChildOf(ui.transform)) return;

            var go = new GameObject(nom, typeof(RectTransform));
            go.transform.SetParent(ui.transform, false);
            Canvas c = go.AddComponent<Canvas>();
            EditorUtility.CopySerialized(original, c);
            c.overrideSorting = false;
            c.sortingOrder = ordre;
            CanvasScaler escalat = original.GetComponent<CanvasScaler>();
            CanvasScaler nou = go.AddComponent<CanvasScaler>();
            if (escalat != null) EditorUtility.CopySerialized(escalat, nou);
            // Tots els canvas del joc a la mateixa mida (IgualadorDeCanvas).
            nou.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            nou.referenceResolution = IgualadorDeCanvas.Referencia;
            nou.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            nou.matchWidthOrHeight = IgualadorDeCanvas.Match;
            go.AddComponent<GraphicRaycaster>();

            panell.transform.SetParent(go.transform, false);
            informe.Add($"{typeof(T).Name} → UIGlobal/{nom} (ordre {ordre})");
        }

        private static void GuardarPrefab(GameObject arrel, string nom, List<string> informe)
        {
            string ruta = $"{Recursos}/{nom}.prefab";
            if (arrel.transform.childCount == 0)
            {
                Object.DestroyImmediate(arrel);
                informe.Add($"{nom}: no hi havia res per moure");
                return;
            }
            AvisarDeReferenciesALEscena(arrel, nom, informe);
            PrefabUtility.SaveAsPrefabAsset(arrel, ruta, out bool fet);
            if (!fet) { informe.Add($"{nom}: NO s'ha pogut desar {ruta}"); return; }
            // A l'escena no hi han de ser: els crea Arrencada en arrencar.
            Object.DestroyImmediate(arrel);
            informe.Add($"{ruta} creat");
        }

        // Un prefab no pot apuntar a objectes de l'escena: aquestes referències
        // es perdran i s'hauran de refer (o buscar-les per codi).
        private static void AvisarDeReferenciesALEscena(GameObject arrel, string nom, List<string> informe)
        {
            foreach (Component c in arrel.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                SerializedProperty p = new SerializedObject(c).GetIterator();
                while (p.Next(true))
                {
                    if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue == null) continue;
                    GameObject desti = p.objectReferenceValue is Component d ? d.gameObject : p.objectReferenceValue as GameObject;
                    if (desti == null || !desti.scene.IsValid() || desti.transform.IsChildOf(arrel.transform)) continue;
                    informe.Add($"ATENCIÓ {nom}: {c.gameObject.name}.{c.GetType().Name}.{p.propertyPath} apuntava a {desti.name} (de l'escena) i es perd");
                }
            }
        }

        private static GameObject BuscarPerNom(string nom) =>
            Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(g => g.name == nom);

        // ---------------------------------------------------------------
        // 2. L'escena del mapa
        // ---------------------------------------------------------------

        [MenuItem("IdleFrogs/Mapa/2. Crear l'escena del mapa")]
        public static void CrearElMapa()
        {
            if (System.IO.File.Exists(RutaDelMapa) &&
                !EditorUtility.DisplayDialog("Crear l'escena del mapa", $"{RutaDelMapa} ja existeix. La vols substituir?", "Substituir", "Cancel·lar"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Scene escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Fons del mapa: el dibuix que ja hi havia, si hi és.
            var fons = new GameObject("FonsDelMapa");
            var srFons = fons.AddComponent<SpriteRenderer>();
            srFons.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Sprites/Mapa/mapa.png");
            srFons.sortingOrder = -100;

            // Càmera amb arrossegament, zoom i tocs.
            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            Camera camera = cam.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.36f, 0.27f, 0.2f);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.AddComponent<AudioListener>();
            var control = cam.AddComponent<ControladorDeCameraDelMapa>();
            Assignar(control, "fonsDelMapa", srFons);
            var detector = cam.AddComponent<DetectorDeTocs>();
            Assignar(detector, "cameraDelMon", camera);
            Assignar(detector, "controladorDeCamera", control);

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            // Els països, en fila: col·loca'ls sobre el dibuix.
            var arrelDePaisos = new GameObject("Paisos");
            List<PaisSO> paisos = Paisos();
            for (int i = 0; i < paisos.Count; i++)
                CrearPais(paisos[i], i, arrelDePaisos.transform, paisos.Count);

            // Els llocs especials.
            var llocs = new GameObject("Llocs");
            CrearLloc(AccioDelMapa.Botiga, new Vector3(-6, -5, 0), llocs.transform);
            CrearLloc(AccioDelMapa.Esdeveniments, new Vector3(2, -5, 0), llocs.transform);

            // HUD: tornar, gemes i missatge.
            var canvasGo = new GameObject("CanvasHUD", typeof(RectTransform));
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var escalat = canvasGo.AddComponent<CanvasScaler>();
            escalat.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalat.referenceResolution = new Vector2(1920, 1080);
            escalat.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Button tornar = BotoUI("BotoTornar", canvasGo.transform, new Vector2(0, 1), new Vector2(140, -70), new Vector2(220, 90), "mapa.tornar");
            TMP_Text gemes = TextUI("TextGemes", canvasGo.transform, new Vector2(1, 1), new Vector2(-180, -60), new Vector2(300, 70), "0");
            gemes.gameObject.AddComponent<TextDeGemes>();
            TMP_Text missatge = TextUI("TextMissatge", canvasGo.transform, new Vector2(0.5f, 0), new Vector2(0, 120), new Vector2(1200, 90), string.Empty);
            CrearBotonsFixos(canvasGo.transform);

            var gestor = new GameObject("GestorDelMapa").AddComponent<GestorDelMapa>();
            Assignar(gestor, "cameraDelMapa", control);
            Assignar(gestor, "botoTornar", tornar);
            Assignar(gestor, "textMissatge", missatge);

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(RutaDelMapa));
            EditorSceneManager.SaveScene(escena, RutaDelMapa);
            AfegirAlBuild(RutaDelMapa, -1);
            Debug.Log($"PreparadorDelMapa: {RutaDelMapa} creada amb {paisos.Count} països i 4 llocs. Posa'ls sobre el dibuix.");
        }

        private static List<PaisSO> Paisos()
        {
            // L'ordre del GestorDePaisos (dins de Resources/Sistemes, si ja hi és).
            var sistemes = Resources.Load<GameObject>("Sistemes");
            var gestor = sistemes != null ? sistemes.GetComponentInChildren<GestorDePaisos>(true) : null;
            if (gestor != null && gestor.Paisos != null) return gestor.Paisos.Where(p => p != null).ToList();
            return AssetDatabase.FindAssets("t:PaisSO")
                .Select(g => AssetDatabase.LoadAssetAtPath<PaisSO>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null).OrderBy(p => p.name).ToList();
        }

        private static void CrearPais(PaisSO pais, int i, Transform pare, int total)
        {
            var go = new GameObject(pais.name);
            go.transform.SetParent(pare, false);
            go.transform.position = new Vector3((i - (total - 1) / 2f) * 4f, 2f, 0);

            var sr = go.AddComponent<SpriteRenderer>();
            // Els dibuixos pais1, pais2... del mapa, si n'hi ha per a aquest.
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Project/Art/Sprites/Mapa/pais{i + 1}.png");
            sr.sortingOrder = 0;
            if (sr.sprite != null) go.AddComponent<PolygonCollider2D>();
            else go.AddComponent<CircleCollider2D>().radius = 1.2f;

            var p = go.AddComponent<PaisDelMapa>();
            Assignar(p, "pais", pais);
            Assignar(p, "dibuix", sr);
            Assignar(p, "textNom", TextMon("Nom", go.transform, new Vector3(0, 1.6f, 0), 4f, pais.name));
            Assignar(p, "textPreu", TextMon("Preu", go.transform, new Vector3(0, -0.2f, 0), 3.2f, "1M"));

            // El cartellet de guanys, amb el seu botó de recollir.
            var guanys = new GameObject("Guanys");
            guanys.transform.SetParent(go.transform, false);
            guanys.transform.localPosition = new Vector3(0, -1.5f, 0);
            var srG = guanys.AddComponent<SpriteRenderer>();
            srG.sortingOrder = 20;
            guanys.AddComponent<BoxCollider2D>().size = new Vector2(2.4f, 0.8f);
            guanys.AddComponent<BotoRecollirDelMapa>();
            Assignar(p, "arrelDeGuanys", guanys);
            Assignar(p, "textGuanys", TextMon("TextGuanys", guanys.transform, Vector3.zero, 3f, "+0"));
        }

        // A l'escena del mapa oberta: inventari i missions a baix a l'esquerra i
        // prestigi a baix a la dreta, fixos al HUD. Els llocs de missions i
        // prestigi que hi hagués al món s'esborren (ara són aquests botons).
        [MenuItem("IdleFrogs/Mapa/4. Botons fixos (inventari, missions, prestigi)")]
        public static void BotonsFixos()
        {
            GestorDelMapa gestor = Object.FindFirstObjectByType<GestorDelMapa>(FindObjectsInactive.Include);
            Canvas hud = gestor != null ? HudDe(gestor) : null;
            if (hud == null)
            {
                EditorUtility.DisplayDialog("Mapa", "Obre l'escena Mapa primer (cal el GestorDelMapa i el CanvasHUD).", "D'acord");
                return;
            }
            var informe = new List<string>();
            foreach (PuntDelMapa p in Object.FindObjectsByType<PuntDelMapa>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.Accio == AccioDelMapa.Missions || p.Accio == AccioDelMapa.Prestigi)
                {
                    informe.Add($"Lloc {p.Accio} esborrat del món");
                    Undo.DestroyObjectImmediate(p.gameObject);
                }
            foreach (string b in CrearBotonsFixos(hud.transform)) informe.Add($"Botó {b} afegit");
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Mapa", informe.Count > 0 ? string.Join("\n", informe) + "\n\nDesa l'escena." : "Ja hi eren.", "D'acord");
        }

        // El canvas del HUD: el del text de missatges del gestor, o el CanvasHUD.
        private static Canvas HudDe(GestorDelMapa gestor)
        {
            var missatge = new SerializedObject(gestor).FindProperty("textMissatge").objectReferenceValue as Component;
            Canvas c = missatge != null ? missatge.GetComponentInParent<Canvas>(true) : null;
            if (c != null) return c.rootCanvas;
            GameObject hud = BuscarPerNom("CanvasHUD");
            return hud != null ? hud.GetComponent<Canvas>() : null;
        }

        // Els que encara no hi siguin. Torna els noms dels que ha creat.
        private static List<string> CrearBotonsFixos(Transform hud)
        {
            var fets = new List<string>();
            var existents = hud.GetComponentsInChildren<BotoDelMapa>(true)
                .Select(b => (AccioDelMapa)new SerializedObject(b).FindProperty("accio").enumValueIndex).ToList();
            (AccioDelMapa accio, Vector2 ancora, Vector2 pos, Vector2 mida, Color color)[] botons =
            {
                (AccioDelMapa.Inventari, new Vector2(0, 0), new Vector2(110, 120), new Vector2(170, 190), new Color(0.55f, 0.36f, 0.2f)),
                (AccioDelMapa.Missions, new Vector2(0, 0), new Vector2(300, 120), new Vector2(170, 190), new Color(0.55f, 0.36f, 0.2f)),
                (AccioDelMapa.Prestigi, new Vector2(1, 0), new Vector2(-130, 130), new Vector2(200, 210), new Color(1f, 0.8f, 0.15f)),
            };
            foreach (var b in botons)
            {
                if (existents.Contains(b.accio)) continue;
                var go = new GameObject($"Boto{b.accio}", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(go, "Botó del mapa");
                go.transform.SetParent(hud, false);
                var r = (RectTransform)go.transform;
                r.anchorMin = r.anchorMax = b.ancora;
                r.anchoredPosition = b.pos;
                r.sizeDelta = b.mida;
                // El quadrat de mostra: hi poses la icona (la maleta, el cartell, l'estrella).
                go.AddComponent<Image>().color = b.color;
                go.AddComponent<Button>();
                TMP_Text nom = TextUI("TextNom", go.transform, new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(b.mida.x + 40, 44), b.accio.ToString());
                nom.fontSize = 32;
                var boto = go.AddComponent<BotoDelMapa>();
                var so = new SerializedObject(boto);
                so.FindProperty("accio").enumValueIndex = (int)b.accio;
                so.FindProperty("textNom").objectReferenceValue = nom;
                so.ApplyModifiedPropertiesWithoutUndo();
                fets.Add(b.accio.ToString());
            }
            return fets;
        }

        // A l'escena del mapa oberta: el botó del compte i els ajustos (la cara de
        // la granota) a dalt a l'esquerra, i les monedes a dalt a la dreta: les
        // gemes i la moneda del país on ets. El text de gemes vell s'esborra.
        [MenuItem("IdleFrogs/Mapa/5. Compte i monedes (dalt)")]
        public static void CompteIMonedes()
        {
            GestorDelMapa gestor = Object.FindFirstObjectByType<GestorDelMapa>(FindObjectsInactive.Include);
            Canvas hud = gestor != null ? HudDe(gestor) : null;
            if (hud == null)
            {
                EditorUtility.DisplayDialog("Mapa", "Obre l'escena Mapa primer (cal el GestorDelMapa i el CanvasHUD).", "D'acord");
                return;
            }
            var informe = new List<string>();
            Transform t = hud.transform;

            if (t.Find("BotoCompte") == null)
            {
                RectTransform r = Rect("BotoCompte", t, new Vector2(0, 1), new Vector2(85, -85), new Vector2(130, 130));
                r.gameObject.AddComponent<Image>().color = new Color(0.45f, 0.65f, 0.25f);
                r.gameObject.AddComponent<Button>();
                var b = r.gameObject.AddComponent<BotoDePanellGlobal>();
                var so = new SerializedObject(b);
                so.FindProperty("accio").enumValueIndex = (int)AccioDeBoto.Configuracio;
                so.ApplyModifiedPropertiesWithoutUndo();
                informe.Add("Botó del compte (obre els ajustos)");
                // Al costat de la cara, si hi era: el botó de tornar es mou a la dreta.
                GameObject tornar = BuscarPerNom("BotoTornar");
                if (tornar != null && tornar.transform is RectTransform rt && rt.anchorMin == new Vector2(0, 1))
                {
                    Undo.RecordObject(rt, "Moure el botó de tornar");
                    rt.anchoredPosition = new Vector2(280, rt.anchoredPosition.y);
                }
            }

            if (t.Find("Gemes") == null)
            {
                TMP_Text text = Moneda("Gemes", t, new Vector2(-180, -55), new Color(0.3f, 0.85f, 0.5f), false);
                text.gameObject.AddComponent<TextDeGemes>();
                informe.Add("Gemes");
            }
            if (t.Find("MonedaDelPais") == null)
            {
                TMP_Text text = Moneda("MonedaDelPais", t, new Vector2(-180, -135), new Color(1f, 0.8f, 0.2f), true);
                text.gameObject.AddComponent<TextDeDoblers>();
                informe.Add("Moneda del país");
            }

            // El text de gemes que hi havia (ara és la píndola de dalt).
            GameObject vell = BuscarPerNom("TextGemes");
            if (vell != null && vell.transform.parent == t)
            {
                Undo.DestroyObjectImmediate(vell);
                informe.Add("TextGemes vell esborrat");
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Mapa", informe.Count > 0 ? string.Join("\n", informe) + "\n\nPosa-hi les icones i desa l'escena." : "Ja hi eren.", "D'acord");
        }

        private static RectTransform Rect(string nom, Transform pare, Vector2 ancora, Vector2 pos, Vector2 mida)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, nom);
            go.transform.SetParent(pare, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = ancora;
            r.anchoredPosition = pos;
            r.sizeDelta = mida;
            return r;
        }

        // Una píndola de moneda a dalt a la dreta: fons, icona a l'esquerra i el número.
        private static TMP_Text Moneda(string nom, Transform hud, Vector2 pos, Color colorDeLaIcona, bool delPais)
        {
            RectTransform r = Rect(nom, hud, new Vector2(1, 1), pos, new Vector2(300, 70));
            Image fons = r.gameObject.AddComponent<Image>();
            fons.color = new Color(0.45f, 0.3f, 0.18f, 0.9f);
            fons.raycastTarget = false;

            var icona = new GameObject("Icona", typeof(RectTransform));
            icona.transform.SetParent(r, false);
            var ri = (RectTransform)icona.transform;
            ri.anchorMin = ri.anchorMax = new Vector2(0, 0.5f);
            ri.anchoredPosition = new Vector2(10, 0);
            ri.sizeDelta = new Vector2(80, 80);
            Image img = icona.AddComponent<Image>();
            img.color = colorDeLaIcona;
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (delPais) icona.AddComponent<IconaDeLaMonedaDelPais>();

            TMP_Text text = TextUI("Text", r, new Vector2(0.5f, 0.5f), new Vector2(30, 0), new Vector2(220, 60), "0");
            text.fontSize = 40;
            return text;
        }

        // A l'escena del mapa oberta: per a cada país, els territoris que li
        // falten (copiant el primer: dibuix, collider, textos i cartell de
        // guanys), una mica desplaçats perquè els posis al seu lloc.
        [MenuItem("IdleFrogs/Mapa/6. Territoris dels països")]
        public static void TerritorisDelsPaisos()
        {
            var tots = Object.FindObjectsByType<PaisDelMapa>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (tots.Length == 0)
            {
                EditorUtility.DisplayDialog("Mapa", "Obre l'escena Mapa primer (no hi ha cap país).", "D'acord");
                return;
            }
            var informe = new List<string>();
            foreach (var perPais in tots.Where(p => p.Pais != null && !p.Pais.esCiutatComercial).GroupBy(p => p.Pais))
            {
                PaisSO pais = perPais.Key;
                PaisDelMapa primer = perPais.FirstOrDefault(p => p.Territori == 0) ?? perPais.First();
                var fets = new HashSet<int>(perPais.Select(p => p.Territori));
                int nous = 0;
                for (int t = 0; t < pais.territoris; t++)
                {
                    if (fets.Contains(t)) continue;
                    GameObject copia = Object.Instantiate(primer.gameObject, primer.transform.parent);
                    Undo.RegisterCreatedObjectUndo(copia, "Territori");
                    copia.name = $"{pais.name} T{t + 1}";
                    copia.transform.position = primer.transform.position + new Vector3(1.2f * t, -1.2f * t, 0);
                    var so = new SerializedObject(copia.GetComponent<PaisDelMapa>());
                    so.FindProperty("territori").intValue = t;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    nous++;
                }
                if (nous > 0) informe.Add($"{pais.NomVisible}: {nous} territoris nous");
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Mapa", informe.Count > 0
                ? string.Join("\n", informe) + "\n\nPosa a cada un el dibuix del seu territori, refés el PolygonCollider2D (treu-lo i torna'l a posar) i col·loca'ls. Desa l'escena."
                : "Ja hi eren tots.", "D'acord");
        }

        // A l'escena del mapa oberta: les illes de la recerca i de l'arena, si no hi són.
        // ---------------------------------------------------------------
        // La bombolla de guanys de cada territori (substitueix el cartellet)
        // ---------------------------------------------------------------

        private const string RutaDeLaBombolla = "Assets/_Project/Prefabs/Mapa/BombollaDeGuanys.prefab";
        private const string RutaDelPanta = "Assets/_Project/Prefabs/Game/Panta/Panta_Base.prefab";

        // A l'escena del mapa oberta: el prefab de la bombolla (si no hi és, amb el
        // dibuix de la de la cistella dels pantans) i una a cada territori que encara
        // no en té, al lloc del cartellet antic, que s'esborra.
        [MenuItem("IdleFrogs/Mapa/7. Bombolles de guanys")]
        public static void BombollesDeGuanys()
        {
            PaisDelMapa[] tots = Object.FindObjectsByType<PaisDelMapa>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.Pais != null && !p.Pais.esCiutatComercial).ToArray();
            if (tots.Length == 0)
            {
                EditorUtility.DisplayDialog("Mapa", "Obre l'escena Mapa primer (no hi ha cap país).", "D'acord");
                return;
            }
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaDeLaBombolla);
            bool prefabNou = prefab == null;
            if (prefabNou) prefab = CrearLaBombollaDeGuanys();

            int posades = 0;
            foreach (PaisDelMapa p in tots)
            {
                var so = new SerializedObject(p);
                if (so.FindProperty("bombollaDeGuanys").objectReferenceValue != null) continue;
                var vell = so.FindProperty("arrelDeGuanys").objectReferenceValue as GameObject;

                var bombolla = (GameObject)PrefabUtility.InstantiatePrefab(prefab, p.transform);
                Undo.RegisterCreatedObjectUndo(bombolla, "Bombolla de guanys");
                bombolla.transform.localPosition = vell != null ? vell.transform.localPosition : new Vector3(0, -1.5f, 0);
                // La mida del prefab al món, encara que el territori estigui escalat.
                float escala = Mathf.Abs(p.transform.lossyScale.x);
                bombolla.transform.localScale = Vector3.one / Mathf.Max(0.0001f, escala);
                so.FindProperty("bombollaDeGuanys").objectReferenceValue = bombolla.GetComponent<BombollaDeGuanys>();
                if (vell != null)
                {
                    so.FindProperty("arrelDeGuanys").objectReferenceValue = null;
                    so.FindProperty("textGuanys").objectReferenceValue = null;
                    so.ApplyModifiedProperties();
                    Undo.DestroyObjectImmediate(vell);
                }
                else so.ApplyModifiedProperties();
                posades++;
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Mapa",
                (prefabNou ? $"Prefab nou: {RutaDeLaBombolla}\n" : "") +
                (posades > 0 ? $"Bombolles posades: {posades} (al lloc dels cartellets, que s'han esborrat)." : "Tots els territoris ja en tenien.") +
                "\n\nEl dibuix, la mida, el bot i l'efecte es canvien al prefab. Desa l'escena.", "D'acord");
        }

        private static GameObject CrearLaBombollaDeGuanys()
        {
            // El dibuix de la bombolla de la cistella dels pantans, i la moneda per defecte.
            Sprite dibuix = null;
            var panta = AssetDatabase.LoadAssetAtPath<GameObject>(RutaDelPanta);
            BombollaDeCaca caca = panta != null ? panta.GetComponentInChildren<BombollaDeCaca>(true) : null;
            if (caca != null) dibuix = (new SerializedObject(caca).FindProperty("fons").objectReferenceValue as SpriteRenderer)?.sprite;
            Sprite moneda = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Panels/icons/moneda.png");

            var arrel = new GameObject("BombollaDeGuanys");
            var cos = new GameObject("Cos");
            cos.transform.SetParent(arrel.transform, false);
            var fons = new GameObject("Fons");
            fons.transform.SetParent(cos.transform, false);
            var srFons = fons.AddComponent<SpriteRenderer>();
            srFons.sprite = dibuix;
            srFons.sortingOrder = 20;
            // Amb el dibuix posat, el collider agafa la seva mida.
            fons.AddComponent<CircleCollider2D>();
            // El punxo del dibuix (a l'esquerra, cap a la cistella) cap avall; la moneda, dreta.
            fons.transform.localRotation = Quaternion.Euler(0, 0, 90);
            var icona = new GameObject("Icona");
            icona.transform.SetParent(fons.transform, false);
            icona.transform.localRotation = Quaternion.Euler(0, 0, -90);
            var srIcona = icona.AddComponent<SpriteRenderer>();
            srIcona.sprite = moneda;
            srIcona.sortingOrder = 21;
            // Una bombolla d'1,2 unitats d'alt, sigui quin sigui el dibuix.
            float alcada = dibuix != null ? dibuix.bounds.size.y : 1f;
            cos.transform.localScale = Vector3.one * (1.2f / Mathf.Max(0.01f, alcada));

            TMP_Text text = TextMon("TextFlotant", arrel.transform, new Vector3(0, 0.9f, 0), 4f, "+0");
            text.fontStyle = FontStyles.Bold;
            text.gameObject.SetActive(false);

            var b = arrel.AddComponent<BombollaDeGuanys>();
            Assignar(b, "cos", cos.transform);
            Assignar(b, "fons", srFons);
            Assignar(b, "icona", srIcona);
            Assignar(b, "textFlotant", text);

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Prefabs/Mapa")) AssetDatabase.CreateFolder("Assets/_Project/Prefabs", "Mapa");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(arrel, RutaDeLaBombolla);
            Object.DestroyImmediate(arrel);
            return prefab;
        }

        // ---------------------------------------------------------------
        // Territoris bloquejats: el cadenat a sobre del nom i el preu en una bombolla fosca
        // ---------------------------------------------------------------

        private const string RutaDelCadenat = "Assets/_Project/Art/Sprites/Mapa/lock.png";
        private const string RutaDelFonsDelPreu = "Assets/_Project/Art/Panels/Inventory/Rectangulo Oscuro.png";

        // A l'escena del mapa oberta, a cada territori que encara no en té: el
        // cadenat (surt mentre és bloquejat) a sobre del nom, i darrere del preu
        // la bombolla fosca, que s'ajusta sola a la mida del text.
        [MenuItem("IdleFrogs/Mapa/8. Cadenat i preu dels territoris bloquejats")]
        public static void CadenatIPreu()
        {
            PaisDelMapa[] tots = Object.FindObjectsByType<PaisDelMapa>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(p => p.Pais != null && !p.Pais.esCiutatComercial).ToArray();
            if (tots.Length == 0)
            {
                EditorUtility.DisplayDialog("Mapa", "Obre l'escena Mapa primer (no hi ha cap país).", "D'acord");
                return;
            }
            Sprite cadenat = AssetDatabase.LoadAssetAtPath<Sprite>(RutaDelCadenat);
            Sprite fons = AssetDatabase.LoadAssetAtPath<Sprite>(RutaDelFonsDelPreu);
            int cadenats = 0, fonsos = 0;
            foreach (PaisDelMapa p in tots)
            {
                var so = new SerializedObject(p);
                var nom = so.FindProperty("textNom").objectReferenceValue as TMP_Text;
                var preu = so.FindProperty("textPreu").objectReferenceValue as TMP_Text;

                if (so.FindProperty("cadenat").objectReferenceValue == null && cadenat != null)
                {
                    var go = new GameObject("Cadenat");
                    Undo.RegisterCreatedObjectUndo(go, "Cadenat");
                    go.transform.SetParent(p.transform, false);
                    // A sobre del nom (o al mig del territori), d'uns 0,9 d'alt al món.
                    Vector3 sobre = (nom != null ? nom.transform.position : p.transform.position) + Vector3.up * 0.85f;
                    go.transform.position = sobre;
                    float escala = Mathf.Max(0.0001f, Mathf.Abs(p.transform.lossyScale.x));
                    float mida = Mathf.Max(cadenat.bounds.size.x, cadenat.bounds.size.y);
                    go.transform.localScale = Vector3.one * (0.9f / mida / escala);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = cadenat;
                    sr.sortingOrder = 25;
                    so.FindProperty("cadenat").objectReferenceValue = go;
                    cadenats++;
                }

                if (so.FindProperty("fonsDelPreu").objectReferenceValue == null && preu != null && fons != null)
                {
                    var go = new GameObject("FonsDelPreu");
                    Undo.RegisterCreatedObjectUndo(go, "Fons del preu");
                    go.transform.SetParent(preu.transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = fons;
                    sr.drawMode = SpriteDrawMode.Sliced;
                    sr.color = new Color(1f, 1f, 1f, 0.85f);
                    // Just per sota del text del preu.
                    sr.sortingOrder = preu is TextMeshPro mon ? mon.sortingOrder - 1 : 29;
                    so.FindProperty("fonsDelPreu").objectReferenceValue = sr;
                    fonsos++;
                }
                so.ApplyModifiedProperties();
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Mapa",
                (cadenats + fonsos > 0 ? $"Cadenats nous: {cadenats}\nBombolles del preu noves: {fonsos}" : "Tots els territoris ja en tenien.") +
                (cadenat == null ? $"\n\nNo he trobat {RutaDelCadenat}." : "") +
                "\n\nEl cadenat surt mentre el territori és bloquejat; el preu (amb la bombolla) només al següent que es pot comprar. " +
                "Mou-los on vulguis i desa l'escena.", "D'acord");
        }

        // ---------------------------------------------------------------
        // Les ones del mar (una DecoracioDeGespa amb el seu perfil, com la gespa del país)
        // ---------------------------------------------------------------

        private const string RutaDeLesOnes = "Assets/_Project/Data/Decoracio/Decoracio_OnesDelMapa.asset";
        private const string RutaDeLaOna = "Assets/_Project/Art/Sprites/Mapa/Ona.png";
        private const string RutaDeLaOnaClara = "Assets/_Project/Art/Sprites/Mapa/Ona_clara.png";
        private const string NomDelFonsDelMar = "FonsDelMapa";

        // A l'escena del mapa oberta: les ones escampades pel mar, de mides
        // diferents i alguna més clara, sense tocar cap país ni illa (la seva
        // forma exacta). Les llavors es canvien a l'inspector de l'objecte Ones,
        // com la gespa del país.
        [MenuItem("IdleFrogs/Mapa/9. Ones al mar")]
        public static void OnesAlMar()
        {
            if (Object.FindObjectsByType<PaisDelMapa>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0)
            {
                EditorUtility.DisplayDialog("Mapa", "Obre l'escena Mapa primer (no hi ha cap país).", "D'acord");
                return;
            }
            Sprite ona = AssetDatabase.LoadAssetAtPath<Sprite>(RutaDeLaOna);
            Sprite clara = AssetDatabase.LoadAssetAtPath<Sprite>(RutaDeLaOnaClara);
            if (ona == null)
            {
                EditorUtility.DisplayDialog("Mapa", $"No trobo {RutaDeLaOna} (o no és un Sprite).", "D'acord");
                return;
            }

            // El mar: el fons del mapa (tot el que hi ha per sobre s'evita).
            SpriteRenderer mar = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(r => r.gameObject.name == NomDelFonsDelMar);
            int ordre = mar != null ? Mathf.Min(mar.sortingOrder + 1, -11) : -50;

            var perfil = AssetDatabase.LoadAssetAtPath<PerfilDeDecoracio>(RutaDeLesOnes);
            if (perfil == null)
            {
                perfil = ScriptableObject.CreateInstance<PerfilDeDecoracio>();
                var variants = new List<VariantDeDecoracio>
                {
                    new VariantDeDecoracio { sprite = ona, pes = 3, escalaMinima = 0.35f, escalaMaxima = 0.9f, girarALAtzar = true },
                };
                if (clara != null)
                    variants.Add(new VariantDeDecoracio { sprite = clara, pes = 1, escalaMinima = 0.35f, escalaMaxima = 0.9f, girarALAtzar = true });
                perfil.capes.Add(new CapaDeDecoracio
                {
                    nom = "Ones",
                    variants = variants.ToArray(),
                    llavor = Random.Range(1, 1000000),
                    densitat = 0.08f,
                    distanciaMinima = 1.2f,
                    nomsAEvitar = new string[0],
                    marge = 0.15f,
                    ordreDeDibuix = ordre,
                });
                AssetDatabase.CreateAsset(perfil, RutaDeLesOnes);
                AssetDatabase.SaveAssets();
            }

            DecoracioDeGespa ones = Object.FindObjectsByType<DecoracioDeGespa>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(d => d.perfil == perfil);
            bool nou = ones == null;
            if (nou)
            {
                var go = new GameObject("Ones");
                Undo.RegisterCreatedObjectUndo(go, "Ones");
                ones = go.AddComponent<DecoracioDeGespa>();
            }

            // La zona: el mar sencer (o els límits de la càmera); a evitar, tot el que es dibuixa a sobre.
            Rect zona = mar != null && mar.sprite != null
                ? new Rect(mar.bounds.min, mar.bounds.size)
                : LimitsDeLaCamera();
            var so = new SerializedObject(ones);
            so.FindProperty("perfil").objectReferenceValue = perfil;
            so.FindProperty("centreDeLaZona").vector2Value = zona.center - (Vector2)ones.transform.position;
            so.FindProperty("midaDeLaZona").vector2Value = zona.size;
            so.FindProperty("sempreAquestPerfil").boolValue = true;
            so.FindProperty("formaExacta").boolValue = true;
            GameObject[] aEvitar = TotElQueNoEsElMar(mar, ones.transform);
            SerializedProperty llista = so.FindProperty("aEvitar");
            llista.arraySize = aEvitar.Length;
            for (int i = 0; i < aEvitar.Length; i++) llista.GetArrayElementAtIndex(i).objectReferenceValue = aEvitar[i];
            so.ApplyModifiedProperties();

            int quantes = ones.Generar(perfil);
            Selection.activeGameObject = ones.gameObject;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Mapa",
                $"Ones: {quantes}\n\nA l'inspector de l'objecte Ones (seleccionat) pots provar llavors i desar les que t'agradin, " +
                "com amb la gespa del país. La quantitat, la mida i la distància, a la capa del perfil " +
                $"({RutaDeLesOnes}). Si afegeixes països o illes, torna a passar aquest menú. Desa l'escena.", "D'acord");
        }

        // Els objectes de més amunt de l'escena que tenen dibuixos, menys el del mar
        // (si el mar és dins d'un objecte amb més coses, els seus fills un per un).
        private static GameObject[] TotElQueNoEsElMar(SpriteRenderer mar, Transform ones)
        {
            var resultat = new List<GameObject>();
            foreach (GameObject arrel in SceneManager.GetActiveScene().GetRootGameObjects())
                Afegir(arrel.transform);
            return resultat.ToArray();

            void Afegir(Transform t)
            {
                if (t == ones || t.IsChildOf(ones)) return;
                if (mar != null && t == mar.transform) return;
                if (t.GetComponentsInChildren<SpriteRenderer>(true).Length == 0) return;
                if (mar != null && mar.transform.IsChildOf(t))
                {
                    foreach (Transform fill in t) Afegir(fill);
                    // El dibuix d'aquest mateix objecte (si en té i no és el mar), també.
                    if (t.TryGetComponent(out SpriteRenderer propi) && propi != mar) resultat.Add(t.gameObject);
                    return;
                }
                resultat.Add(t.gameObject);
            }
        }

        private static Rect LimitsDeLaCamera()
        {
            var camera = Object.FindFirstObjectByType<ControladorDeCameraDelMapa>(FindObjectsInactive.Include);
            if (camera != null)
            {
                SerializedProperty limits = new SerializedObject(camera).FindProperty("limits");
                if (limits != null) return limits.rectValue;
            }
            return new Rect(-20, -12, 40, 24);
        }

        [MenuItem("IdleFrogs/Mapa/3. Afegir les illes de recerca i arena")]
        public static void AfegirIlles()
        {
            if (Object.FindFirstObjectByType<GestorDelMapa>(FindObjectsInactive.Include) == null)
            {
                EditorUtility.DisplayDialog("Mapa", "Obre l'escena Mapa primer.", "D'acord");
                return;
            }
            GameObject llocs = BuscarPerNom("Llocs") ?? new GameObject("Llocs");
            var fets = new List<string>();
            foreach ((AccioDelMapa accio, Vector3 on) in new[] { (AccioDelMapa.Recerca, new Vector3(-4, -8, 0)), (AccioDelMapa.Arena, new Vector3(4, -8, 0)) })
            {
                bool hiEs = Object.FindObjectsByType<PuntDelMapa>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Any(p => p.Accio == accio);
                if (hiEs) continue;
                CrearLloc(accio, on, llocs.transform);
                fets.Add(accio.ToString());
            }
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Mapa", fets.Count > 0 ? $"Afegides: {string.Join(", ", fets)}. Posa-les al seu lloc i desa." : "Ja hi eren.", "D'acord");
        }

        private static void CrearLloc(AccioDelMapa accio, Vector3 posicio, Transform pare)
        {
            var go = new GameObject(accio.ToString());
            go.transform.SetParent(pare, false);
            go.transform.position = posicio;
            go.AddComponent<SpriteRenderer>().sortingOrder = 5;
            go.AddComponent<BoxCollider2D>().size = new Vector2(2.5f, 2f);
            var punt = go.AddComponent<PuntDelMapa>();
            var so = new SerializedObject(punt);
            so.FindProperty("accio").enumValueIndex = (int)accio;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assignar(punt, "textNom", TextMon("Nom", go.transform, new Vector3(0, -1.3f, 0), 3.2f, accio.ToString()));
        }

        // Un text del món (TextMeshPro, no UGUI), per sobre del dibuix.
        private static TMP_Text TextMon(string nom, Transform pare, Vector3 local, float mida, string text)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(pare, false);
            go.transform.localPosition = local;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = mida;
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = new Vector2(6, 1.5f);
            t.sortingOrder = 30;
            return t;
        }

        private static TMP_Text TextUI(string nom, Transform pare, Vector2 ancora, Vector2 pos, Vector2 mida, string text)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            go.transform.SetParent(pare, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = ancora;
            r.anchoredPosition = pos;
            r.sizeDelta = mida;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = 48;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        private static Button BotoUI(string nom, Transform pare, Vector2 ancora, Vector2 pos, Vector2 mida, string clau)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            go.transform.SetParent(pare, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = ancora;
            r.anchoredPosition = pos;
            r.sizeDelta = mida;
            go.AddComponent<Image>().color = new Color(0.55f, 0.35f, 0.2f);
            Button b = go.AddComponent<Button>();
            TMP_Text t = TextUI("Text", go.transform, new Vector2(0.5f, 0.5f), Vector2.zero, mida, clau);
            var loc = t.gameObject.AddComponent<TextLocalitzat>();
            Assignar(loc, "clau", clau);
            return b;
        }

        private static void Assignar(Object desti, string camp, Object valor)
        {
            var so = new SerializedObject(desti);
            SerializedProperty p = so.FindProperty(camp);
            if (p == null) { Debug.LogWarning($"PreparadorDelMapa: {desti.GetType().Name} no té {camp}"); return; }
            p.objectReferenceValue = valor;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assignar(Object desti, string camp, string valor)
        {
            var so = new SerializedObject(desti);
            SerializedProperty p = so.FindProperty(camp);
            if (p == null) { Debug.LogWarning($"PreparadorDelMapa: {desti.GetType().Name} no té {camp}"); return; }
            p.stringValue = valor;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // posicio -1 = al final; 0 = la primera (la que s'obre en arrencar).
        private static void AfegirAlBuild(string ruta, int posicio)
        {
            var escenes = EditorBuildSettings.scenes.ToList();
            escenes.RemoveAll(e => e.path == ruta);
            var nova = new EditorBuildSettingsScene(ruta, true);
            if (posicio < 0 || posicio > escenes.Count) escenes.Add(nova);
            else escenes.Insert(posicio, nova);
            EditorBuildSettings.scenes = escenes.ToArray();
        }
    }
}
