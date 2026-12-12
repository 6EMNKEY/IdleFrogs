using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // El puntet vermell d'avís a la cantonada de dalt a la dreta d'un botó:
    // "aquí hi ha alguna cosa per fer". Qui sap si cal (el botó) crida Mostrar.
    //
    // Si no li poses cap objecte, en fa un ell mateix: una Image si el botó és
    // de la UI, o un SpriteRenderer si és del món (els botons de millora).
    // Amb el teu sprite (Sprite), surt aquell en lloc del cercle de mostra.
    public class PuntDAvis : MonoBehaviour
    {
        [Tooltip("Opcional: el teu punt. Buit: se'n crea un")]
        [SerializeField] private GameObject punt;
        [Tooltip("Opcional: el dibuix del punt que es crea. Buit: un cercle vermell")]
        [SerializeField] private Sprite sprite;
        [Tooltip("Mida: a la UI, en unitats del Canvas; al món, en fracció de l'alçada del botó")]
        [SerializeField] private float mida = 30f;
        [Tooltip("Per moure'l una mica des de la cantonada (unitats del Canvas o del món)")]
        [SerializeField] private Vector2 desplacament;

        private bool _visible;

        public void Mostrar(bool visible)
        {
            if (punt == null)
            {
                if (!visible) return;
                punt = Crear();
                if (punt == null) return;
            }
            if (punt.activeSelf != visible) punt.SetActive(visible);
            _visible = visible;
        }

        public bool Visible => _visible;

        // La mida del que es crearà (abans del primer Mostrar; després ja no canvia).
        public void PosarMida(float m)
        {
            if (punt == null) mida = m;
        }

        private GameObject Crear()
        {
            Sprite s = sprite != null ? sprite : PuntVermell.Sprite;
            var go = new GameObject("PuntDAvis");

            if (transform is RectTransform)
            {
                var r = go.AddComponent<RectTransform>();
                r.SetParent(transform, false);
                r.anchorMin = r.anchorMax = new Vector2(1f, 1f);
                r.pivot = new Vector2(0.5f, 0.5f);
                float m = mida > 0 ? mida : 30f;
                r.sizeDelta = new Vector2(m, m);
                r.anchoredPosition = new Vector2(-m * 0.25f, -m * 0.25f) + desplacament;
                Image img = go.AddComponent<Image>();
                img.sprite = s;
                img.raycastTarget = false;
                img.preserveAspect = true;
                return go;
            }

            // Al món: a la cantonada del dibuix del botó, per sobre d'ell.
            SpriteRenderer boto = GetComponent<SpriteRenderer>();
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            Vector3 cantonada = Vector3.zero;
            float alcada = 1f;
            if (boto != null && boto.sprite != null)
            {
                Bounds b = boto.sprite.bounds;
                cantonada = new Vector3(b.max.x, b.max.y, 0f);
                alcada = b.size.y;
                sr.sortingLayerID = boto.sortingLayerID;
                sr.sortingOrder = boto.sortingOrder + 5;
            }
            float fraccio = mida > 0 && mida < 2f ? mida : 0.3f;
            float escala = alcada * fraccio / Mathf.Max(0.0001f, s.bounds.size.y);
            go.transform.localScale = new Vector3(escala, escala, 1f);
            go.transform.localPosition = cantonada - new Vector3(alcada * fraccio * 0.25f, alcada * fraccio * 0.25f, 0f) + (Vector3)desplacament;
            return go;
        }
    }

    // Un cercle vermell amb vora blanca, fet al vol (no cal cap imatge).
    public static class PuntVermell
    {
        private static Sprite _sprite;

        public static Sprite Sprite
        {
            get
            {
                if (_sprite != null) return _sprite;
                const int n = 64;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                float c = (n - 1) / 2f;
                var pixels = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                        float a = Mathf.Clamp01(c - d + 0.5f);              // vora suau
                        bool vora = d > c - 7f;
                        Color32 col = vora ? new Color32(255, 255, 255, 255) : new Color32(230, 40, 40, 255);
                        col.a = (byte)(a * 255);
                        pixels[y * n + x] = col;
                    }
                t.SetPixels32(pixels);
                t.Apply();
                _sprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                _sprite.name = "PuntVermell";
                return _sprite;
            }
        }
    }
}
