using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Tocar l'aigua d'un pantà obre el seu panell (diners o ingredients, i
    // quines mosques caça). Va al fons del pantà, amb un collider; les
    // granotes i els botons queden per sobre i es toquen abans.
    public class TocDelPanta : MonoBehaviour, IEsPotTocar
    {
        private Panta _panta;

        private void Awake() => _panta = GetComponentInParent<Panta>();

        public void EnTocar()
        {
            if (!Funcionalitats.Comandes || _panta == null || !_panta.EstaComprat || !_panta.PotCacarIngredients) return;
            if (PanellDelPanta.Instancia != null) PanellDelPanta.Instancia.Obrir(_panta);
        }
    }
}
