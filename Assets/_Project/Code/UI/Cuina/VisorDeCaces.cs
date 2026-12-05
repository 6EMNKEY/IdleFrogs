using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // A l'escena del país: posa a cada pantà el que es veu de les caces
    // (barres i bombolles) i atén el toc a una granota que caça (acabar-la).
    public class VisorDeCaces : MonoBehaviour
    {
        private void Start()
        {
            foreach (Panta p in FindObjectsByType<Panta>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.GetComponent<CacesDelPanta>() == null) p.gameObject.AddComponent<CacesDelPanta>().Inicialitzar(p);
            ControladorGranota.EnTocarUnaQueCaca += OfertaDeCaca.Oferir;
        }

        private void OnDestroy() => ControladorGranota.EnTocarUnaQueCaca -= OfertaDeCaca.Oferir;
    }
}
