using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Un client d'una comanda al món.
    public class ClientDeComanda : MonoBehaviour, IEsPotTocar
    {
        private int _index;
        private SpriteRenderer _cos, _bombolla, _icona, _llest;
        private TMP_Text _rang;
        private Collider2D _collider;
        private bool _visible = true;

        public static ClientDeComanda Crear(Transform lloc, int index, Sprite dibuix, float mida, int ordre)
        {
            var go = new GameObject($"ClientDeComanda {index + 1}");
            go.transform.SetParent(lloc, false);
            var c = go.AddComponent<ClientDeComanda>();
            c._index = index;

            c._cos = go.AddComponent<SpriteRenderer>();
            c._cos.sprite = dibuix != null ? dibuix : FormesDeMostra.Cercle;
            c._cos.sortingOrder = ordre;
            float alcada = c._cos.sprite.bounds.size.y;
            float escala = alcada > 0 ? mida / alcada : 1f;
            go.transform.localScale = new Vector3(escala, escala, 1f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = c._cos.sprite.bounds.size;
            box.offset = c._cos.sprite.bounds.center;
            c._collider = box;

            // La bombolla, a sobre del cap.
            var b = new GameObject("Bombolla");
            b.transform.SetParent(go.transform, false);
            b.transform.localPosition = new Vector3(0, c._cos.sprite.bounds.max.y + 0.35f / escala, 0);
            b.transform.localScale = Vector3.one / escala;
            c._bombolla = b.AddComponent<SpriteRenderer>();
            c._bombolla.sprite = FormesDeMostra.Bombolla;
            c._bombolla.sortingOrder = ordre + 1;

            var icona = new GameObject("Icona");
            icona.transform.SetParent(b.transform, false);
            icona.transform.localPosition = new Vector3(0.22f, 0.18f, 0);
            c._icona = icona.AddComponent<SpriteRenderer>();
            c._icona.sortingOrder = ordre + 2;

            var rang = new GameObject("Rang");
            rang.transform.SetParent(b.transform, false);
            rang.transform.localPosition = new Vector3(-0.32f, 0.18f, 0);
            var t = rang.AddComponent<TextMeshPro>();
            t.fontSize = 5;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = new Vector2(0.8f, 0.8f);
            t.sortingOrder = ordre + 3;
            c._rang = t;

            var llest = new GameObject("Llest");
            llest.transform.SetParent(b.transform, false);
            llest.transform.localPosition = new Vector3(0.62f, 0.55f, 0);
            llest.transform.localScale = Vector3.one * 0.35f;
            c._llest = llest.AddComponent<SpriteRenderer>();
            c._llest.sprite = FormesDeMostra.Cercle;
            c._llest.color = new Color(0.25f, 0.8f, 0.3f);
            c._llest.sortingOrder = ordre + 4;
            return c;
        }

        public void Mostrar(ComandaGuardada c, bool potServir)
        {
            bool hi = c != null && c.activa;
            if (hi != _visible)
            {
                _visible = hi;
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = hi;
                if (_collider != null) _collider.enabled = hi;
            }
            if (!hi) return;
            _rang.text = IconesDeCuina.NomDelRang(c.rang);
            _rang.color = IconesDeCuina.ColorDelRang(c.rang);
            string primer = c.linies.Count > 0 ? c.linies[0].id : null;
            if (primer != null) IconesDeCuina.Posar(_icona, primer);
            float mida = _icona.sprite != null ? 0.45f / Mathf.Max(0.01f, _icona.sprite.bounds.size.y) : 1f;
            _icona.transform.localScale = new Vector3(mida, mida, 1f);
            _llest.enabled = potServir;
        }

        public void EnTocar()
        {
            if (PanellDeComandes.Instancia != null) PanellDeComandes.Instancia.Obrir(_index);
        }
    }
}
