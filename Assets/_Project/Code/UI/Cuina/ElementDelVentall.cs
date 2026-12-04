using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una cosa d'una comanda al ventall: el plat amb la icona i el globus
    // "tens/cal". S'arrossega fins al client; si no en tens prou, no es mou.
    public class ElementDelVentall : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Image plat;
        [SerializeField] private Image icona;
        [Tooltip("\"3/2\": verd si en tens prou")]
        [SerializeField] private TMP_Text textQuantitat;
        [SerializeField] private Color colorSiNHiHa = new Color(0.18f, 0.49f, 0.2f);
        [SerializeField] private Color colorSiFalta = new Color(0.78f, 0.16f, 0.16f);

        private VentallDeComanda _ventall;
        private RectTransform _rt;
        private Vector2 _lloc;
        private bool _nHiHa, _arrossegant;
        private Canvas _canvas;

        public bool Lliurat { get; private set; }

        public void Inicialitzar(VentallDeComanda ventall)
        {
            _ventall = ventall;
            _rt = (RectTransform)transform;
            _canvas = GetComponentInParent<Canvas>();
        }

        public void Preparar(int index, Vector2 lloc)
        {
            _lloc = lloc;
            Lliurat = false;
            _arrossegant = false;
            _rt.anchoredPosition = lloc;
            _rt.localScale = Vector3.one;
            gameObject.SetActive(true);
        }

        public void Omplir(LiniaDeComanda l, int tinc)
        {
            if (Lliurat) return;
            IconesDeCuina.Posar(icona, l.id);
            _nHiHa = tinc >= l.quantitat;
            if (textQuantitat != null)
            {
                textQuantitat.text = $"{tinc}/{l.quantitat}";
                textQuantitat.color = _nHiHa ? colorSiNHiHa : colorSiFalta;
            }
            if (plat != null) plat.color = _nHiHa ? Color.white : new Color(0.8f, 0.8f, 0.8f);
            if (icona != null && !_nHiHa) icona.color = new Color(icona.color.r, icona.color.g, icona.color.b, 0.55f);
        }

        // Torna al seu lloc de l'arc (i ja no compta com a portat).
        public void Tornar()
        {
            Lliurat = false;
            _arrossegant = false;
            gameObject.SetActive(true);
            _rt.anchoredPosition = _lloc;
            _rt.localScale = Vector3.one;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (Lliurat) return;
            if (!_nHiHa)
            {
                GestorDAudio.Sonar(So.Error);
                return;
            }
            _arrossegant = true;
            transform.SetAsLastSibling();
            _rt.localScale = Vector3.one * 1.15f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_arrossegant) return;
            var pare = (RectTransform)_rt.parent;
            Camera ui = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(pare, e.position, ui, out Vector2 local))
                _rt.anchoredPosition = local;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_arrossegant) return;
            _arrossegant = false;
            if (_ventall != null && _ventall.SobreElClient(e.position))
            {
                Lliurat = true;
                GestorDAudio.Sonar(So.Toc);
                gameObject.SetActive(false);
                _ventall.Lliurat();
                return;
            }
            Tornar();
        }
    }
}
