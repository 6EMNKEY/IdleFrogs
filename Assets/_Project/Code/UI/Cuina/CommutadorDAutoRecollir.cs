using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La casella de sota els diners: les mosques caçades van soles al rebost
    // (sense bombolla), si hi caben. No surt fins al sisè pantà (Cuina →
    // Pantans Per Al Auto Recollir); llavors la guia l'ensenya, i ja no s'amaga.
    [RequireComponent(typeof(Toggle))]
    public class CommutadorDAutoRecollir : MonoBehaviour
    {
        private Toggle _toggle;
        private CanvasGroup _grup;
        private float _rellotge;

        private void Awake()
        {
            _toggle = GetComponent<Toggle>();
            _grup = GetComponent<CanvasGroup>();
            if (_grup == null) _grup = gameObject.AddComponent<CanvasGroup>();
            _toggle.onValueChanged.AddListener(v =>
            {
                if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.AutoRecollir = v;
                GestorDAudio.Sonar(So.Toc);
            });
        }

        private void Update()
        {
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            GameManager gm = GameManager.Instancia;
            int calen = CuinaConfigSO.Actual != null ? CuinaConfigSO.Actual.pantansPerAlAutoRecollir : 6;
            if (gm != null && !gm.EsVeu(GameManager.BotoDelHUD.AutoRecollir) && gm.PantansComprats >= calen)
                gm.Ensenyar(GameManager.BotoDelHUD.AutoRecollir);
            bool veure = g != null && g.Desbloquejada && gm != null && gm.EsVeu(GameManager.BotoDelHUD.AutoRecollir);
            _grup.alpha = veure ? 1f : 0f;
            _grup.interactable = veure;
            _grup.blocksRaycasts = veure;
            if (g != null && _toggle.isOn != g.AutoRecollir) _toggle.SetIsOnWithoutNotify(g.AutoRecollir);
        }
    }
}
