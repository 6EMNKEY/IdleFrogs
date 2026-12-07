using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // El "?" del costat de l'ingrés idle: obre el PanellDeLaCadena (que és a
    // UIGlobal i no es pot enllaçar des de l'escena).
    [RequireComponent(typeof(Button))]
    public class BotoDeLaCadena : MonoBehaviour
    {
        private void Awake() => GetComponent<Button>().onClick.AddListener(() =>
        {
            if (PanellDeLaCadena.Instancia != null) PanellDeLaCadena.Instancia.Obrir();
        });
    }
}
