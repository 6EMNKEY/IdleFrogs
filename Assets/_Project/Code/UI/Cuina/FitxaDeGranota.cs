using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una granota del pantà, a la columna de la dreta del panell: el seu
    // dibuix, el número i a què es dedica. S'arrossega fins a una fila (o es
    // toca i després es toca la fila). Les que encara no té el pantà surten
    // grises amb el nivell on arriben; la primera fa sempre diners i no es mou.
    public class FitxaDeGranota : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        [SerializeField] private Image fons;
        [SerializeField] private Image icona;
        [SerializeField] private TMP_Text textNumero;
        [Tooltip("\"Mosca blava\", \"Diners\" o \"Nivell 10\"")]
        [SerializeField] private TMP_Text textEstat;
        [SerializeField] private Color colorNormal = new Color(0.95f, 0.9f, 0.78f);
        [SerializeField] private Color colorTriada = new Color(1f, 0.85f, 0.4f);
        [SerializeField] private Color colorBloquejada = new Color(0.55f, 0.55f, 0.55f);
        [Tooltip("El color dels textos (número i estat) quan la granota es pot fer servir. " +
                 "Bloquejada, es queda el color que tenen a la plantilla")]
        [SerializeField] private Color colorDelTextDesbloquejada = new Color(0.37f, 0.26f, 0.19f);

        private PanellDelPanta _panell;
        private Color? _numeroBloquejada, _estatBloquejada;

        public int Index { get; private set; }
        public bool Bloquejada { get; private set; }
        // Fa sempre diners: no es mou (però no és grisa).
        public bool Fixa { get; private set; }

        public void Inicialitzar(PanellDelPanta panell, int index)
        {
            _panell = panell;
            Index = index;
        }

        public void Omplir(Sprite dibuix, string estat, bool bloquejada, bool triada, bool fixa = false)
        {
            Bloquejada = bloquejada;
            Fixa = fixa;
            if (icona != null)
            {
                icona.sprite = dibuix;
                icona.preserveAspect = true;
                icona.color = bloquejada ? new Color(0.2f, 0.2f, 0.2f, 0.5f) : Color.white;
            }
            if (textNumero != null)
            {
                textNumero.text = (Index + 1).ToString();
                _numeroBloquejada ??= textNumero.color;
                textNumero.color = bloquejada ? _numeroBloquejada.Value : colorDelTextDesbloquejada;
            }
            if (textEstat != null)
            {
                textEstat.text = estat;
                _estatBloquejada ??= textEstat.color;
                textEstat.color = bloquejada ? _estatBloquejada.Value : colorDelTextDesbloquejada;
            }
            if (fons != null) fons.color = bloquejada ? colorBloquejada : triada ? colorTriada : colorNormal;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (Bloquejada || Fixa || _panell == null) { e.pointerDrag = null; return; }
            _panell.ComencarArrossegar(this, e.position);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!Bloquejada && !Fixa && _panell != null) _panell.MoureArrossegament(e.position);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_panell != null) _panell.AcabarArrossegament();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (_panell == null) return;
            if (Bloquejada || Fixa) { GestorDAudio.Sonar(So.Error); return; }
            _panell.Triar(Index);
        }
    }
}
