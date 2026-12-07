using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // El botó "Compte" dels ajustos: obre el PanellDelCompte.
    [RequireComponent(typeof(Button))]
    public class BotoDelCompte : MonoBehaviour
    {
        private void Awake() => GetComponent<Button>().onClick.AddListener(() =>
        {
            if (PanellDelCompte.Instancia != null) PanellDelCompte.Instancia.Obrir();
        });
    }
}
