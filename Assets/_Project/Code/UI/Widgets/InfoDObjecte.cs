using UnityEngine;
using UnityEngine.EventSystems;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Mantenir premuda una cosa (una mosca, un plat, un objecte) obre la
    // bombolla amb el nom i una descripció curta; es tanca tocant on sigui.
    // Necessita un Graphic amb Raycast Target al mateix objecte. Si s'arrossega
    // (una llista, el ventall) no surt; si surt, el clic de deixar anar no compta.
    public class InfoDObjecte : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private const float Segons = 0.45f;
        private const float Moviment = 25f;   // píxels de pantalla

        private string _id, _titol, _descripcio;
        private PointerEventData _dades;
        private Vector2 _inici;
        private float _fins = -1f;

        // Una cosa de la cuina (ingredient o plat): el nom i la descripció surten del config.
        public static InfoDObjecte Posar(GameObject go, string id)
        {
            InfoDObjecte i = Obtenir(go);
            if (i != null) { i._id = id; i._titol = i._descripcio = null; }
            return i;
        }

        // Qualsevol altra cosa (un objecte de la botiga).
        public static InfoDObjecte Posar(GameObject go, string titol, string descripcio)
        {
            InfoDObjecte i = Obtenir(go);
            if (i != null) { i._id = null; i._titol = titol; i._descripcio = descripcio; }
            return i;
        }

        private static InfoDObjecte Obtenir(GameObject go)
        {
            if (go == null) return null;
            InfoDObjecte i = go.GetComponent<InfoDObjecte>();
            return i != null ? i : go.AddComponent<InfoDObjecte>();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (string.IsNullOrEmpty(_id) && string.IsNullOrEmpty(_titol)) return;
            _dades = e;
            _inici = e.position;
            _fins = Time.unscaledTime + Segons;
        }

        public void OnPointerUp(PointerEventData e) => _fins = -1f;
        public void OnPointerExit(PointerEventData e) => _fins = -1f;
        private void OnDisable() => _fins = -1f;

        private void Update()
        {
            if (_fins < 0f || _dades == null) return;
            if (_dades.dragging || (_dades.position - _inici).sqrMagnitude > Moviment * Moviment) { _fins = -1f; return; }
            if (Time.unscaledTime < _fins) return;
            _fins = -1f;
            _dades.eligibleForClick = false;
            string titol = _id != null ? IconesDeCuina.Nom(_id) : _titol;
            string descripcio = _id != null ? IconesDeCuina.Descripcio(_id) : _descripcio;
            BombollaDInformacio.Mostrar(titol, descripcio, (RectTransform)transform);
        }
    }
}
