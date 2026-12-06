using UnityEngine;
using UnityEngine.EventSystems;

namespace IdleFrogs.UI
{
    // Una granota petita dins d'una fila del panell del pantà: s'arrossega
    // fins a una altra fila (FilaDeMosca.OnDrop la hi posa). Tocar-la la tria,
    // com abans (el botó de la mini).
    public class MiniDeGranota : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private PanellDelPanta _panell;

        public int Index { get; private set; } = -1;

        public void Inicialitzar(PanellDelPanta panell, int k)
        {
            _panell = panell;
            Index = k;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (_panell == null || Index < 0) { e.pointerDrag = null; return; }
            _panell.ComencarArrossegar(Index, e.position);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_panell != null) _panell.MoureArrossegament(e.position);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_panell != null) _panell.AcabarArrossegament();
        }
    }
}
