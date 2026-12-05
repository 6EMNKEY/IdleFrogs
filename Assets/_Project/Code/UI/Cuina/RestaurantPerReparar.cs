using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El restaurant espatllat: gris i, quan ja hi ha clients, un cartell amb
    // el preu de reparar-lo (tocar el restaurant ho ofereix). Reparat, torna
    // al seu color. Va a l'objecte de la Tenda.
    public class RestaurantPerReparar : MonoBehaviour
    {
        [SerializeField] private Color colorEspatllat = new Color(0.55f, 0.55f, 0.55f);
        [SerializeField] private Vector3 llocDelCartell = new Vector3(0f, 3.2f, 0f);

        private SpriteRenderer[] _dibuixos;
        private Color[] _colors;
        private TextMeshPro _cartell;
        private float _rellotge;
        private bool? _espatllat;

        private void Start()
        {
            // Només el de l'edifici (no els botons ni l'encarregat, que tenen components propis).
            var llista = new System.Collections.Generic.List<SpriteRenderer>();
            foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.GetComponent<MonoBehaviour>() == null) llista.Add(sr);
            _dibuixos = llista.ToArray();
            _colors = new Color[_dibuixos.Length];
            for (int i = 0; i < _dibuixos.Length; i++) _colors[i] = _dibuixos[i].color;

            var go = new GameObject("CartellDeReparar");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = llocDelCartell;
            _cartell = go.AddComponent<TextMeshPro>();
            _cartell.fontSize = 6;
            _cartell.fontStyle = FontStyles.Bold;
            _cartell.alignment = TextAlignmentOptions.Center;
            _cartell.color = new Color(1f, 0.85f, 0.3f);
            _cartell.outlineWidth = 0.2f;
            _cartell.outlineColor = Color.black;
            _cartell.rectTransform.sizeDelta = new Vector2(5f, 2f);
            _cartell.sortingOrder = 80;
        }

        private void Update()
        {
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool espatllat = g != null && g.Activa && !g.RestaurantReparat;
            if (_espatllat != espatllat)
            {
                _espatllat = espatllat;
                for (int i = 0; i < _dibuixos.Length; i++)
                    if (_dibuixos[i] != null) _dibuixos[i].color = espatllat ? _colors[i] * colorEspatllat : _colors[i];
            }
            bool cartell = espatllat && g.ComandesObertes;
            if (_cartell.gameObject.activeSelf != cartell) _cartell.gameObject.SetActive(cartell);
            if (cartell) _cartell.text = Textos.F("restaurant.cartell", FormatadorDeNombres.Doblers(g.PreuDelRestaurant) + Icones.Moneda);
        }
    }
}
