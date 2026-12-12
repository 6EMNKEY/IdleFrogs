using UnityEngine;

namespace IdleFrogs.UI
{
    // Un text del mapa (o qualsevol cosa) que es veu sempre igual de gran a la
    // pantalla, com amb la càmera al zoom màxim: quan t'allunyes, creix al món
    // en la mateixa proporció. El posen sols els PaisDelMapa i PuntDelMapa als
    // seus textos; també es pot afegir a mà.
    public class MidaConstantAlMapa : MonoBehaviour
    {
        private Vector3 _escala;
        private bool _llesta;

        private void OnEnable()
        {
            if (!_llesta) { _escala = transform.localScale; _llesta = true; }
            Ajustar();
        }

        private void LateUpdate() => Ajustar();

        private void Ajustar()
        {
            ControladorDeCameraDelMapa camera = ControladorDeCameraDelMapa.Actual;
            if (camera == null || camera.MidaMinima <= 0f) return;
            transform.localScale = _escala * (camera.MidaActual / camera.MidaMinima);
        }

        // Al text (i al que porti a dins, com la bombolla del preu).
        public static void Posar(Component c)
        {
            if (c != null && c.GetComponent<MidaConstantAlMapa>() == null) c.gameObject.AddComponent<MidaConstantAlMapa>();
        }
    }
}
