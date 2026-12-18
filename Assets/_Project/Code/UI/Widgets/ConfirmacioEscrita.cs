using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una confirmació on cal escriure una frase ("confirmo borrar el juego") abans
    // de poder acceptar: per a les coses que no es poden desfer (reiniciar la partida).
    // No importen les majúscules, els accents ni els espais de més.
    // Es crea sola el primer cop, per sobre de la finestra de confirmació.
    public class ConfirmacioEscrita : MonoBehaviour
    {
        private static ConfirmacioEscrita _instancia;

        private TMP_Text _titol, _text, _frase;
        private TMP_InputField _camp;
        private Button _acceptar;
        private Image _fonsAcceptar;
        private string _esperada;
        private Action _siAccepta;

        private static readonly Color Vermell = new Color(0.85f, 0.2f, 0.2f);
        private static readonly Color Apagat = new Color(0.6f, 0.55f, 0.5f);
        private static readonly Color Fosc = new Color(0.33f, 0.05f, 0.05f);

        public static void Preguntar(string titol, string explicacio, string frase, Action siAccepta, string textAcceptar = null)
        {
            if (_instancia == null) Crear();
            ConfirmacioEscrita c = _instancia;
            c._titol.text = titol ?? string.Empty;
            c._text.text = explicacio ?? string.Empty;
            c._frase.text = "\"" + frase + "\"";
            c._esperada = Normalitzar(frase);
            c._siAccepta = siAccepta;
            c._camp.text = string.Empty;
            c._acceptar.GetComponentInChildren<TMP_Text>(true).text =
                string.IsNullOrEmpty(textAcceptar) ? Textos.T("ui.acceptar") : textAcceptar;
            c.Comprovar(string.Empty);
            c.gameObject.SetActive(true);
            GestorDAudio.Sonar(So.Obrir);
        }

        private void Comprovar(string escrit)
        {
            bool be = Normalitzar(escrit) == _esperada;
            _acceptar.interactable = be;
            _fonsAcceptar.color = be ? Vermell : Apagat;
        }

        private void Acceptar()
        {
            if (Normalitzar(_camp.text) != _esperada) return;
            GestorDAudio.Sonar(So.Acceptar);
            Action accio = _siAccepta;
            Tancar();
            accio?.Invoke();
        }

        private void Cancellar()
        {
            GestorDAudio.Sonar(So.Cancellar);
            Tancar();
        }

        private void Tancar()
        {
            _siAccepta = null;
            _camp.text = string.Empty;
            gameObject.SetActive(false);
        }

        // "  Confirmó  BORRAR el juego " → "confirmo borrar el juego"
        private static string Normalitzar(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            string d = s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var b = new StringBuilder();
            bool espai = false;
            foreach (char ch in d)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsWhiteSpace(ch)) { if (!espai) b.Append(' '); espai = true; continue; }
                if (ch == '"' || ch == '.' || ch == '\'') continue;
                espai = false;
                b.Append(ch);
            }
            return b.ToString().Trim();
        }

        private static void Crear()
        {
            var go = new GameObject("ConfirmacioEscrita", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = OrdresDeCanvas.ConfirmacioEscrita;
            MidesDeLaUI.Configurar(go.AddComponent<CanvasScaler>());
            go.AddComponent<GraphicRaycaster>();
            TMP_Text qualsevol = FindFirstObjectByType<TMP_Text>(FindObjectsInactive.Include);
            TMP_FontAsset lletra = qualsevol != null ? qualsevol.font : null;

            var c = go.AddComponent<ConfirmacioEscrita>();

            Image fons = Imatge("Fons", go.transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.75f));
            fons.raycastTarget = true;

            Image caixa = Imatge("Caixa", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.93f, 0.81f, 0.6f));
            caixa.raycastTarget = true;
            var rc = caixa.rectTransform;
            rc.sizeDelta = new Vector2(1100f, 760f);
            // A dalt de la pantalla: el teclat del mòbil tapa la meitat de baix.
            rc.anchorMin = rc.anchorMax = new Vector2(0.5f, 0.62f);

            c._titol = Text("Titol", caixa.transform, 0.06f, 0.84f, 0.94f, 0.96f, 64, lletra, Vermell);
            c._text = Text("Text", caixa.transform, 0.07f, 0.58f, 0.93f, 0.83f, 40, lletra, Fosc);
            c._frase = Text("Frase", caixa.transform, 0.07f, 0.47f, 0.93f, 0.58f, 44, lletra, Fosc);
            c._frase.fontStyle = FontStyles.Bold;

            c._camp = Camp(caixa.transform, lletra);
            c._camp.onValueChanged.AddListener(c.Comprovar);

            (Button cancel, _) = Boto("BotoCancellar", caixa.transform, 0.08f, 0.06f, 0.46f, 0.2f, new Color(0.45f, 0.35f, 0.28f), Textos.T("ui.cancellar"), lletra);
            cancel.onClick.AddListener(c.Cancellar);
            (c._acceptar, c._fonsAcceptar) = Boto("BotoAcceptar", caixa.transform, 0.54f, 0.06f, 0.92f, 0.2f, Vermell, Textos.T("ui.acceptar"), lletra);
            c._acceptar.onClick.AddListener(c.Acceptar);
            var colors = c._acceptar.colors;
            colors.disabledColor = Color.white; // el color el posa Comprovar
            c._acceptar.colors = colors;

            _instancia = c;
            go.SetActive(false);
        }

        private static TMP_InputField Camp(Transform pare, TMP_FontAsset lletra)
        {
            Image fons = Imatge("Camp", pare, new Vector2(0.08f, 0.27f), new Vector2(0.92f, 0.44f), Color.white);
            fons.raycastTarget = true;
            RectTransform area = Buit("Area", fons.transform);
            area.offsetMin = new Vector2(20f, 8f);
            area.offsetMax = new Vector2(-20f, -8f);
            area.gameObject.AddComponent<RectMask2D>();

            TMP_Text pista = Text("Pista", area, 0f, 0f, 1f, 1f, 40, lletra, new Color(0.5f, 0.45f, 0.4f));
            pista.text = Textos.T("conf.escriu_aqui");
            pista.fontStyle = FontStyles.Italic;
            TMP_Text text = Text("Text", area, 0f, 0f, 1f, 1f, 40, lletra, Fosc);
            text.enableAutoSizing = false;
            text.fontSize = 40;

            var camp = fons.gameObject.AddComponent<TMP_InputField>();
            camp.textViewport = area;
            camp.textComponent = text;
            camp.placeholder = pista;
            camp.targetGraphic = fons;
            camp.lineType = TMP_InputField.LineType.SingleLine;
            camp.characterLimit = 60;
            if (lletra != null) camp.fontAsset = lletra;
            return camp;
        }

        private static (Button, Image) Boto(string nom, Transform pare, float x0, float y0, float x1, float y1, Color color, string text, TMP_FontAsset lletra)
        {
            Image i = Imatge(nom, pare, new Vector2(x0, y0), new Vector2(x1, y1), color);
            i.raycastTarget = true;
            var b = i.gameObject.AddComponent<Button>();
            Text("Text", i.transform, 0.05f, 0.05f, 0.95f, 0.95f, 44, lletra, Color.white).text = text;
            return (b, i);
        }

        private static RectTransform Buit(string nom, Transform pare)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(pare, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return r;
        }

        private static Image Imatge(string nom, Transform pare, Vector2 min, Vector2 max, Color color)
        {
            RectTransform r = Buit(nom, pare);
            r.anchorMin = min;
            r.anchorMax = max;
            var i = r.gameObject.AddComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        private static TMP_Text Text(string nom, Transform pare, float x0, float y0, float x1, float y1, float mida, TMP_FontAsset lletra, Color color)
        {
            RectTransform r = Buit(nom, pare);
            r.anchorMin = new Vector2(x0, y0);
            r.anchorMax = new Vector2(x1, y1);
            var t = r.gameObject.AddComponent<TextMeshProUGUI>();
            if (lletra != null) t.font = lletra;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 18;
            t.fontSizeMax = mida;
            t.raycastTarget = false;
            return t;
        }

        private void OnDestroy()
        {
            if (_instancia == this) _instancia = null;
        }
    }
}
