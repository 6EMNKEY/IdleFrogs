using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Tocar una bombolla: recollir les del pantà.
    public class TocDeLaBombolla : MonoBehaviour, IEsPotTocar
    {
        private Panta _panta;
        public void Inicialitzar(Panta panta) => _panta = panta;

        public void EnTocar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || _panta == null) return;
            if (g.Recollir(_panta.Index, transform.position)) GestorDAudio.Sonar(So.Moneda);
            else GestorDAudio.Sonar(So.Error);
        }
    }
}
