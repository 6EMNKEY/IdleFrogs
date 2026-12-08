using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El botó "Privacitat dels anuncis" dels ajustos: torna a obrir el formulari
    // de consentiment de Google (a la UE és obligatori poder canviar-lo). Només
    // es veu quan Google diu que cal; si no, és invisible i no es pot tocar
    // (sense desactivar-lo, perquè cada cop que s'obren els ajustos es torni a mirar).
    [RequireComponent(typeof(Button))]
    public class BotoDePrivacitatDAnuncis : MonoBehaviour
    {
        private Button _boto;
        private CanvasGroup _grup;

        private static IServeiDAnuncis Anuncis => GestorDeBotiga.Instancia != null ? GestorDeBotiga.Instancia.Anuncis : null;

        private void Awake()
        {
            _boto = GetComponent<Button>();
            _grup = GetComponent<CanvasGroup>();
            if (_grup == null) _grup = gameObject.AddComponent<CanvasGroup>();
            _boto.onClick.AddListener(Obrir);
        }

        private void OnEnable() => Refrescar();

        private void Refrescar()
        {
            bool cal = Anuncis != null && Anuncis.CalOpcionsDePrivacitat;
            _grup.alpha = cal ? 1f : 0f;
            _grup.interactable = cal;
            _grup.blocksRaycasts = cal;
        }

        private void Obrir()
        {
            IServeiDAnuncis a = Anuncis;
            if (a == null) return;
            _boto.interactable = false;
            a.ObrirOpcionsDePrivacitat(() =>
            {
                if (this == null) return;
                _boto.interactable = true;
                Refrescar();
            });
        }
    }
}
