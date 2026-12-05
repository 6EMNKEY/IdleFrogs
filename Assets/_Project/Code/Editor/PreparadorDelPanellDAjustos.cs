using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.UI;
using static IdleFrogs.EditorTools.EinesDEscenes;

namespace IdleFrogs.EditorTools
{
    // Un panell d'ajustos temporal dins de Resources/UIGlobal (el botó de la
    // cara de la granota l'obre a totes les escenes): idioma, música i
    // efectes, restaurar compres, política de privacitat, crèdits, reiniciar
    // la partida i la versió. Quadrats de colors per vestir després.
    public static class PreparadorDelPanellDAjustos
    {
        private const string UIGlobal = "Assets/_Project/Resources/UIGlobal.prefab";

        [MenuItem("IdleFrogs/UI/Crear el panell d'ajustos (temporal)")]
        public static void Crear()
        {
            GameObject arrel = PrefabUtility.LoadPrefabContents(UIGlobal);
            try
            {
                PanellDeConfiguracio vell = arrel.GetComponentInChildren<PanellDeConfiguracio>(true);
                if (vell != null)
                {
                    if (!EditorUtility.DisplayDialog("Panell d'ajustos", "UIGlobal ja té un panell d'ajustos. El substitueixo?", "Substituir", "Cancel·lar"))
                        return;
                    Canvas c = vell.GetComponentInParent<Canvas>(true);
                    Object.DestroyImmediate(c != null && c.transform != arrel.transform ? c.rootCanvas.gameObject : vell.gameObject);
                }

                // El seu Canvas: per sobre de la botiga (40) i per sota de la confirmació (50).
                var canvasGo = new GameObject("CanvasAjustos", typeof(RectTransform));
                canvasGo.transform.SetParent(arrel.transform, false);
                Canvas canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 42;
                var escalat = canvasGo.AddComponent<CanvasScaler>();
                escalat.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                escalat.referenceResolution = IgualadorDeCanvas.Referencia;
                escalat.matchWidthOrHeight = IgualadorDeCanvas.Match;
                canvasGo.AddComponent<GraphicRaycaster>();

                // Fons fosc (tocar-lo tanca) i la caixa. El botó, en un germà de
                // darrere de la caixa: a l'ombra, que és el pare de tot, rebria els
                // clics de dins (deixar anar una barra) i tancaria el panell.
                Image ombra = Caixa("PanellAjustos", canvasGo.transform, 0, 0, 1, 1, Ombra);
                ombra.gameObject.AddComponent<SensePulsacio>();
                Image fora = Caixa("TocarFora", ombra.transform, 0, 0, 1, 1, new Color(0, 0, 0, 0));
                Button fons = fora.gameObject.AddComponent<Button>();
                fons.transition = Selectable.Transition.None;
                Image caixa = Caixa("Caixa", ombra.transform, 0.3f, 0.08f, 0.7f, 0.92f, Panell);
                caixa.gameObject.AddComponent<Outline>().effectColor = Vora;
                Transform c2 = caixa.transform;

                Localitzat(Text("TextTitol", c2, 0.05f, 0.88f, 0.85f, 0.98f, "Settings", 56, Color.black), "config.titol");
                Button tancar = Creu(c2, 0.88f, 0.89f, 0.98f, 0.99f);

                // Idioma.
                Localitzat(Text("EtiquetaIdioma", c2, 0.06f, 0.77f, 0.45f, 0.86f, "Language", 36, Color.black, TextAlignmentOptions.Left), "config.idioma");
                TMP_Dropdown idioma = Desplegable(c2, 0.47f, 0.77f, 0.94f, 0.86f);

                // So.
                Localitzat(Text("EtiquetaMusica", c2, 0.06f, 0.66f, 0.45f, 0.75f, "Music", 36, Color.black, TextAlignmentOptions.Left), "config.musica");
                Slider musica = Barra("Musica", c2, 0.47f, 0.66f, 0.94f, 0.75f);
                Localitzat(Text("EtiquetaEfectes", c2, 0.06f, 0.56f, 0.45f, 0.65f, "Sound effects", 36, Color.black, TextAlignmentOptions.Left), "config.efectes");
                Slider efectes = Barra("Efectes", c2, 0.47f, 0.56f, 0.94f, 0.65f);

                // Compres, privacitat, crèdits i reiniciar.
                Button restaurar = Boto("BotoRestaurar", c2, 0.1f, 0.44f, 0.9f, 0.53f, BotoBlau, "Restore purchases", 36, "config.restaurar");
                TMP_Text textRestaurar = Text("TextRestaurar", c2, 0.1f, 0.39f, 0.9f, 0.44f, "", 28, Vora);
                Button privacitat = Boto("BotoPrivacitat", c2, 0.1f, 0.28f, 0.48f, 0.37f, Fosc, "Privacy policy", 30, "config.privacitat");
                Button credits = Boto("BotoCredits", c2, 0.52f, 0.28f, 0.9f, 0.37f, Fosc, "Credits", 30, "config.credits");
                Button reiniciar = Boto("BotoReiniciar", c2, 0.1f, 0.15f, 0.9f, 0.24f, Vermell, "Restart game", 34, "ui.reiniciar");
                reiniciar.gameObject.AddComponent<BotoDeReiniciar>();
                TMP_Text versio = Text("TextVersio", c2, 0.1f, 0.03f, 0.9f, 0.1f, "", 26, Vora);

                // Els crèdits: un panell a sobre de la caixa.
                Image panellCredits = Caixa("PanellCredits", c2, 0.03f, 0.03f, 0.97f, 0.86f, Pergami);
                Localitzat(Text("TextCredits", panellCredits.transform, 0.06f, 0.2f, 0.94f, 0.95f, "", 38, Color.black), "config.credits_text");
                Button tancarCredits = Boto("BotoTancarCredits", panellCredits.transform, 0.3f, 0.04f, 0.7f, 0.15f, BotoVerd, "OK", 36, "ui.acceptar");

                var panell = ombra.gameObject.AddComponent<PanellDeConfiguracio>();
                Assignar(panell, "arrel", ombra.gameObject);
                Assignar(panell, "botoTancar", tancar);
                Assignar(panell, "desplegableDIdioma", idioma);
                Assignar(panell, "volumMusica", musica);
                Assignar(panell, "volumEfectes", efectes);
                Assignar(panell, "botoRestaurar", restaurar);
                Assignar(panell, "textRestaurar", textRestaurar);
                Assignar(panell, "botoPrivacitat", privacitat);
                Assignar(panell, "botoCredits", credits);
                Assignar(panell, "panellDeCredits", panellCredits.gameObject);
                Assignar(panell, "botoTancarCredits", tancarCredits);
                Assignar(panell, "textVersio", versio);
                UnityEditor.Events.UnityEventTools.AddPersistentListener(fons.onClick, panell.Tancar);

                PrefabUtility.SaveAsPrefabAsset(arrel, UIGlobal);
                Debug.Log("PreparadorDelPanellDAjustos: panell d'ajustos afegit a Resources/UIGlobal (CanvasAjustos)");
                EditorUtility.DisplayDialog("Panell d'ajustos",
                    "Fet: Resources/UIGlobal → CanvasAjustos.\n\nPosa la URL de la política de privacitat al component PanellDeConfiguracio " +
                    "i el text dels crèdits a Textos (config.credits_text).", "D'acord");
            }
            finally { PrefabUtility.UnloadPrefabContents(arrel); }
        }

        private static DefaultControls.Resources RecursosUI() => new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
        };

        private static TMP_Dropdown Desplegable(Transform pare, float x0, float y0, float x1, float y1)
        {
            DefaultControls.Resources r = RecursosUI();
            GameObject go = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources
            {
                standard = r.standard, background = r.background, inputField = r.inputField,
                knob = r.knob, checkmark = r.checkmark, dropdown = r.dropdown, mask = r.mask,
            });
            go.name = "DesplegableIdioma";
            go.transform.SetParent(pare, false);
            Ancorar((RectTransform)go.transform, x0, y0, x1, y1);
            // Lletra més gran que la de per defecte (14).
            foreach (TMP_Text t in go.GetComponentsInChildren<TMP_Text>(true)) t.fontSize = 32;
            RectTransform plantilla = go.GetComponent<TMP_Dropdown>().template;
            if (plantilla != null) plantilla.sizeDelta = new Vector2(plantilla.sizeDelta.x, 220);
            foreach (Toggle item in go.GetComponentsInChildren<Toggle>(true))
                ((RectTransform)item.transform).sizeDelta = new Vector2(((RectTransform)item.transform).sizeDelta.x, 60);
            return go.GetComponent<TMP_Dropdown>();
        }

        private static Slider Barra(string nom, Transform pare, float x0, float y0, float x1, float y1)
        {
            GameObject go = DefaultControls.CreateSlider(RecursosUI());
            go.name = nom;
            go.transform.SetParent(pare, false);
            Ancorar((RectTransform)go.transform, x0, y0, x1, y1);
            Slider s = go.GetComponent<Slider>();
            s.minValue = 0; s.maxValue = 1; s.value = 1;
            // La bola, més gran per al dit.
            if (s.handleRect != null) s.handleRect.sizeDelta = new Vector2(40, 0);
            return s;
        }
    }
}
