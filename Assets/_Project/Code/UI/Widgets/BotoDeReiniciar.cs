using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Botó de reiniciar la partida. Esborra-ho tot, així que primer avisa (la
    // finestra de confirmació) i després cal escriure "confirmo borrar el juego"
    // (ConfirmacioEscrita) per poder acceptar.
    //
    // Va en un Button de la UI (Canvas), no al món: no necessita collider.
    // El seu text, amb TextLocalitzat i la clau ui.reiniciar.
    [RequireComponent(typeof(Button))]
    public class BotoDeReiniciar : MonoBehaviour
    {
        private void Awake() => GetComponent<Button>().onClick.AddListener(EnPremer);

        private void EnPremer()
        {
            FinestraDeConfirmacio.Preguntar(
                Textos.T("conf.reiniciar.titol"),
                Textos.T("conf.reiniciar.text"),
                () => ConfirmacioEscrita.Preguntar(
                    Textos.T("conf.reiniciar.segur_titol"),
                    Textos.T("conf.reiniciar.segur_text"),
                    Textos.T("conf.reiniciar.frase"),
                    Reiniciar,
                    Textos.T("conf.reiniciar.esborrar")),
                textAcceptar: Textos.T("conf.reiniciar.continuar"),
                perillosa: true);
        }

        private static void Reiniciar()
        {
            if (GameManager.Instancia != null) GameManager.Instancia.ReiniciarPartida();
        }
    }
}
