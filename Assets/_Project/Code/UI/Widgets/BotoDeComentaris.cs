using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // El botó "Opinió" dels ajustos: obre el PanellDeComentaris.
    [RequireComponent(typeof(Button))]
    public class BotoDeComentaris : MonoBehaviour
    {
        private void Awake() => GetComponent<Button>().onClick.AddListener(() =>
        {
            if (PanellDeComentaris.Instancia != null) PanellDeComentaris.Instancia.Obrir();
        });
    }
}
