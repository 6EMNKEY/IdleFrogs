using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Tocar la barra d'una granota que caça: oferir d'acabar-la.
    public class TocDeLaBarra : MonoBehaviour, IEsPotTocar
    {
        private Panta _panta;
        private int _k;
        public void Inicialitzar(Panta panta, int k) { _panta = panta; _k = k; }
        public void EnTocar() => OfertaDeCaca.Oferir(_panta, _k);
    }
}
