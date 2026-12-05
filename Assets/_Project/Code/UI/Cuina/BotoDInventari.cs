using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // El botó del HUD que obre l'inventari (el panell és a Resources/UIGlobal).
    [RequireComponent(typeof(Button))]
    public class BotoDInventari : MonoBehaviour
    {
        private void Awake() =>
            GetComponent<Button>().onClick.AddListener(() => { if (PanellDInventari.Instancia != null) PanellDInventari.Instancia.Obrir(); });
    }
}
