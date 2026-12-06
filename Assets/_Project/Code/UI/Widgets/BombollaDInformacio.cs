using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // La bombolla temporal del nom i la descripció d'una cosa (InfoDObjecte).
    // Es fa sola la primera vegada, en un canvas per sobre de tot, i se'n va
    // en tocar qualsevol lloc (el toc també fa el que hagi de fer).
    public class BombollaDInformacio : MonoBehaviour
    {
        private static BombollaDInformacio _instancia;

        private RectTransform _canvas, _caixa;
        private TMP_Text _titol, _text;
        private RectTransform _sobre;
        private int _frameDObrir;

        public static void Mostrar(string titol, string descripcio, RectTransform sobre)
        {
            if (_instancia == null) _instancia = Crear();
            _instancia.Obrir(titol, descripcio, sobre);
        }

        public static void Amagar()
        {
            if (_instancia != null) _instancia._caixa.gameObject.SetActive(false);
        }

        private static BombollaDInformacio Crear()
        {
            var go = new GameObject("BombollaDInformacio", typeof(RectTransform));
            DontDestroyOnLoad(go);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 500;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 0.5f;
            var b = go.AddComponent<BombollaDInformacio>();
            b._canvas = (RectTransform)go.transform;

            var caixa = new GameObject("Caixa", typeof(RectTransform));
            b._caixa = (RectTransform)caixa.transform;
            b._caixa.SetParent(go.transform, false);
            b._caixa.anchorMin = b._caixa.anchorMax = new Vector2(0.5f, 0.5f);
            b._caixa.pivot = new Vector2(0.5f, 0f);
            Image fons = caixa.AddComponent<Image>();
            fons.sprite = Arrodonit();
            fons.type = Image.Type.Sliced;
            fons.color = new Color(0.16f, 0.11f, 0.07f, 0.94f);
            fons.raycastTarget = false;
            var v = caixa.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(28, 28, 20, 22);
            v.spacing = 6;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = v.childForceExpandHeight = false;
            var ajust = caixa.AddComponent<ContentSizeFitter>();
            ajust.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            ajust.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            b._titol = Text(b._caixa, 44, FontStyles.Bold, new Color(1f, 0.86f, 0.45f));
            b._text = Text(b._caixa, 34, FontStyles.Normal, Color.white);
            caixa.SetActive(false);
            return b;
        }

        private static TMP_Text Text(Transform pare, float mida, FontStyles estil, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(pare, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = mida;
            t.fontStyle = estil;
            t.color = color;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            go.AddComponent<LayoutElement>();
            return t;
        }

        // Un rectangle arrodonit blanc, en 9 trossos.
        private static Sprite Arrodonit()
        {
            const int m = 64; const float r = 22f;
            var tx = new Texture2D(m, m, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[m * m];
            for (int y = 0; y < m; y++)
                for (int x = 0; x < m; x++)
                {
                    float cx = Mathf.Clamp(x, r, m - 1 - r), cy = Mathf.Clamp(y, r, m - 1 - r);
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    px[y * m + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d + 0.5f) * 255));
                }
            tx.SetPixels32(px);
            tx.Apply();
            return Sprite.Create(tx, new Rect(0, 0, m, m), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect,
                                 new Vector4(r + 2, r + 2, r + 2, r + 2));
        }

        private void Obrir(string titol, string descripcio, RectTransform sobre)
        {
            // La lletra, la del joc: la de qualsevol text de la cosa premuda.
            TMP_Text model = sobre != null ? sobre.GetComponentInChildren<TMP_Text>(true) : null;
            if (model == null) model = FindFirstObjectByType<TextMeshProUGUI>();
            if (model != null && model.font != null) { _titol.font = model.font; _text.font = model.font; }

            _titol.text = titol ?? string.Empty;
            _text.text = descripcio ?? string.Empty;
            _text.gameObject.SetActive(!string.IsNullOrEmpty(descripcio));
            // Amplada: la del text, amb un màxim (després fa salts de línia).
            float max = 620f;
            float ample = Mathf.Min(max, Mathf.Max(_titol.GetPreferredValues(_titol.text).x, _text.GetPreferredValues(_text.text).x));
            _titol.GetComponent<LayoutElement>().preferredWidth = ample;
            _text.GetComponent<LayoutElement>().preferredWidth = ample;

            _sobre = sobre;
            _caixa.gameObject.SetActive(true);
            _caixa.SetAsLastSibling();
            _frameDObrir = Time.frameCount;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_caixa);
            Colocar();
        }

        // A sobre de la cosa i dins la pantalla (si no hi cap a dalt, a sota).
        private void Colocar()
        {
            if (_sobre == null) return;
            var cantons = new Vector3[4];
            _sobre.GetWorldCorners(cantons);
            Canvas origen = _sobre.GetComponentInParent<Canvas>();
            Camera cam = origen != null && origen.renderMode != RenderMode.ScreenSpaceOverlay ? origen.worldCamera : null;
            Vector2 dalt = RectTransformUtility.WorldToScreenPoint(cam, (cantons[1] + cantons[2]) / 2f);
            Vector2 baix = RectTransformUtility.WorldToScreenPoint(cam, (cantons[0] + cantons[3]) / 2f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, dalt, null, out Vector2 pDalt);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, baix, null, out Vector2 pBaix);

            Vector2 mida = _caixa.rect.size;
            Rect r = _canvas.rect;
            const float marge = 16f;
            bool aDalt = pDalt.y + 12f + mida.y <= r.yMax - marge;
            _caixa.pivot = new Vector2(0.5f, aDalt ? 0f : 1f);
            Vector2 p = aDalt ? pDalt + Vector2.up * 12f : pBaix - Vector2.up * 12f;
            p.x = Mathf.Clamp(p.x, r.xMin + marge + mida.x / 2f, r.xMax - marge - mida.x / 2f);
            _caixa.anchoredPosition = p;
        }

        private void Update()
        {
            if (!_caixa.gameObject.activeSelf || Time.frameCount == _frameDObrir) return;
            Pointer p = Pointer.current;
            if (p != null && p.press.wasPressedThisFrame) _caixa.gameObject.SetActive(false);
        }
    }
}
