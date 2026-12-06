using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una cosa d'una comanda al ventall: la icona i, a la cantonada,
    // "tens/cal". Arrossegar-ne una les porta totes (el ventall fa que les
    // altres la segueixin); qui les mou és el VentallDeComanda.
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

        public Vector2 Lloc { get; private set; }     // el seu lloc a l'arc
        public bool NHiHa { get; private set; }
        public RectTransform Rect => _rt;

        public void Inicialitzar(VentallDeComanda ventall)
        {
            _ventall = ventall;
            _rt = (RectTransform)transform;
        }

        public void Preparar(Vector2 lloc)
        {
            Lloc = lloc;
            _rt.anchoredPosition = lloc;
            _rt.localScale = Vector3.one;
            gameObject.SetActive(true);
        }

        public void Omplir(LiniaDeComanda l, int tinc)
        {
            IconesDeCuina.Posar(icona, l.id);
            InfoDObjecte.Posar(gameObject, l.id);
            NHiHa = tinc >= l.quantitat;
            if (textQuantitat != null)
            {
                textQuantitat.text = $"{Mathf.Min(tinc, l.quantitat)}/{l.quantitat}";
                textQuantitat.color = NHiHa ? colorSiNHiHa : colorSiFalta;
            }
            if (plat != null) plat.color = NHiHa ? Color.white : new Color(0.85f, 0.85f, 0.85f);
            if (icona != null && !NHiHa) icona.color = new Color(icona.color.r, icona.color.g, icona.color.b, 0.6f);
        }

        public void OnBeginDrag(PointerEventData e) { if (_ventall != null) _ventall.ComencarArrossegar(this, e.position); }
        public void OnDrag(PointerEventData e) { if (_ventall != null) _ventall.Arrossegar(this, e.position); }
        public void OnEndDrag(PointerEventData e) { if (_ventall != null) _ventall.Deixar(this, e.position); }
    }
}
