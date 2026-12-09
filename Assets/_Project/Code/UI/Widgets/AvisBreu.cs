using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Un missatge curt a baix de la pantalla que s'esvaeix sol ("Vídeo no
    // disponible..."). No tapa res ni es pot tocar. Es crea sol el primer
    // cop que cal (no és a cap prefab), per sobre de tota la UI.
    public class AvisBreu : MonoBehaviour
    {
        private const float Segons = 2.5f;

        private static AvisBreu _instancia;
        private TMP_Text _text;
        private CanvasGroup _grup;
        private float _fins;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Escoltar()
        {
            GestorDeBotiga.EnAnunciNoDisponible -= AnunciNoDisponible;
            GestorDeBotiga.EnAnunciNoDisponible += AnunciNoDisponible;
        }

        private static void AnunciNoDisponible() => Mostrar(Textos.T("anunci.no_disponible"));

        public static void Mostrar(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_instancia == null) Crear();
            _instancia._text.text = text;
            _instancia._fins = Time.unscaledTime + Segons;
            _instancia._grup.alpha = 1f;
            _instancia.gameObject.SetActive(true);
        }

        private void Update()
        {
            if (Time.unscaledTime < _fins) return;
            _grup.alpha -= Time.unscaledDeltaTime * 2f;
            if (_grup.alpha <= 0f) gameObject.SetActive(false);
        }

        private static void Crear()
        {
            var go = new GameObject("AvisBreu", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 130;
            var escalat = go.AddComponent<CanvasScaler>();
            escalat.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escalat.referenceResolution = new Vector2(1920, 1080);
            escalat.matchWidthOrHeight = 0.5f;
            var grup = go.AddComponent<CanvasGroup>();
            grup.blocksRaycasts = false;
            grup.interactable = false;

            var caixa = new GameObject("Caixa", typeof(RectTransform), typeof(Image));
            var rc = (RectTransform)caixa.transform;
            rc.SetParent(go.transform, false);
            rc.anchorMin = new Vector2(0.25f, 0.06f);
            rc.anchorMax = new Vector2(0.75f, 0.15f);
            rc.offsetMin = rc.offsetMax = Vector2.zero;
            var fons = caixa.GetComponent<Image>();
            fons.color = new Color(0f, 0f, 0f, 0.75f);
            fons.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform));
            var rt = (RectTransform)textGo.transform;
            rt.SetParent(caixa.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(20f, 6f);
            rt.offsetMax = new Vector2(-20f, -6f);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            // La lletra del joc, si n'hi ha cap text a l'escena; si no, la de TMP.
            TMP_Text qualsevol = FindFirstObjectByType<TMP_Text>(FindObjectsInactive.Include);
            if (qualsevol != null && qualsevol.font != null) text.font = qualsevol.font;
            text.fontSize = 38;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            text.raycastTarget = false;

            _instancia = go.AddComponent<AvisBreu>();
            _instancia._text = text;
            _instancia._grup = grup;
        }

        private void OnDestroy()
        {
            if (_instancia == this) _instancia = null;
        }
    }
}
