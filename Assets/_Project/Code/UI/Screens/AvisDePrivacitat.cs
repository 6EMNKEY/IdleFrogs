using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // L'avís de privacitat de la primera vegada (i quan canvia la versió del
    // text): què es recull i per què, l'enllaç a la política i "Acceptar".
    // Tapa el joc fins que s'accepta; abans no s'envia res (Privacitat).
    public class AvisDePrivacitat : MonoBehaviour
    {
        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoAcceptar;
        [SerializeField] private Button botoLlegir;

        private void Awake()
        {
            if (botoAcceptar != null) botoAcceptar.onClick.AddListener(Acceptar);
            if (botoLlegir != null) botoLlegir.onClick.AddListener(Llegir);
            ConfiguracioDelServidor c = ConfiguracioDelServidor.Actual;
            // Sense servidor no es recull res: no cal preguntar.
            bool cal = c != null && c.EstaConfigurat && !Privacitat.Acceptada;
            if (arrel != null) arrel.SetActive(cal);
            if (botoLlegir != null) botoLlegir.gameObject.SetActive(c != null && !string.IsNullOrEmpty(c.urlDePrivacitat));
        }

        private void Acceptar()
        {
            GestorDAudio.Sonar(So.Acceptar);
            Privacitat.Acceptar();
            if (arrel != null) arrel.SetActive(false);
        }

        private void Llegir()
        {
            ConfiguracioDelServidor c = ConfiguracioDelServidor.Actual;
            if (c != null && !string.IsNullOrEmpty(c.urlDePrivacitat)) Application.OpenURL(c.urlDePrivacitat);
        }
    }
}
