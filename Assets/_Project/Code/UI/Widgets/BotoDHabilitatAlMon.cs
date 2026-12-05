using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El botonet de sobre l'encarregat: tocar-lo activa l'habilitat.
    public class BotoDHabilitatAlMon : MonoBehaviour, IEsPotTocar
    {
        private SiluetaDEncarregat _silueta;
        public void Inicialitzar(SiluetaDEncarregat silueta) => _silueta = silueta;

        public void EnTocar()
        {
            if (_silueta == null) _silueta = GetComponentInParent<SiluetaDEncarregat>();
            if (_silueta != null) _silueta.ActivarHabilitat();
        }
    }
}
