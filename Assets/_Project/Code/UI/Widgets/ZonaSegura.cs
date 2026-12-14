using UnityEngine;

namespace IdleFrogs.UI
{
    // L'àrea segura de la pantalla (Screen.safeArea): a l'iPhone, sense la
    // muntanya de la càmera ni les cantonades arrodonides. El HUD va a dins i
    // s'enganxa a les seves vores. Es torna a calcular si canvia la pantalla.
    [RequireComponent(typeof(RectTransform))]
    public class ZonaSegura : MonoBehaviour
    {
        private Rect _area;
        private Vector2Int _pantalla;

        private void OnEnable() => Aplicar(true);

        private void Update() => Aplicar(false);

        private void Aplicar(bool sempre)
        {
            Rect area = Screen.safeArea;
            var pantalla = new Vector2Int(Screen.width, Screen.height);
            if (!sempre && area == _area && pantalla == _pantalla) return;
            _area = area;
            _pantalla = pantalla;
            if (pantalla.x <= 0 || pantalla.y <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(area.xMin / pantalla.x, area.yMin / pantalla.y);
            rt.anchorMax = new Vector2(area.xMax / pantalla.x, area.yMax / pantalla.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
