using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El compte: la partida és anònima (només en aquest mòbil) fins que es
    // vincula amb Apple o Google; i, en un mòbil nou, entrar amb el compte
    // per recuperar-la. Amb el compte vinculat es pot tancar la sessió, i
    // sempre es pot eliminar el compte. L'obre el botó "Compte" dels ajustos.
    public class PanellDelCompte : MonoBehaviour
    {
        public static PanellDelCompte Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoTancar;
        [Tooltip("\"Partida només en aquest mòbil\" o \"Vinculada amb Google\"")]
        [SerializeField] private TMP_Text textEstat;
        [SerializeField] private Button botoVincularApple, botoVincularGoogle;
        [SerializeField] private TMP_Text textVincularApple, textVincularGoogle;
        [Tooltip("\"Ja tens partida en un altre mòbil?\" i els dos botons d'entrar")]
        [SerializeField] private GameObject seccioDEntrar;
        [SerializeField] private Button botoEntrarApple, botoEntrarGoogle;
        [Tooltip("Només amb el compte vinculat")]
        [SerializeField] private Button botoTancarSessio;
        [SerializeField] private Button botoEliminarCompte;
        [SerializeField] private TMP_Text textMissatge;

        public bool EstaObert => arrel != null && arrel.activeSelf;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            Lligar(botoVincularApple, c => c.Vincular(ClientDelServidor.Proveidor.Apple));
            Lligar(botoVincularGoogle, c => c.Vincular(ClientDelServidor.Proveidor.Google));
            Lligar(botoEntrarApple, c => c.Entrar(ClientDelServidor.Proveidor.Apple));
            Lligar(botoEntrarGoogle, c => c.Entrar(ClientDelServidor.Proveidor.Google));
            Lligar(botoTancarSessio, c => FinestraDeConfirmacio.Preguntar(
                Textos.T("compte.tancar_titol"), Textos.T("compte.tancar_text"), c.TancarSessio,
                textAcceptar: Textos.T("compte.tancar_sessio"), perillosa: true));
            Lligar(botoEliminarCompte, c => FinestraDeConfirmacio.Preguntar(
                Textos.T("compte.eliminar_titol"), Textos.T("compte.eliminar_text"), c.EliminarCompte,
                textAcceptar: Textos.T("compte.eliminar"), perillosa: true));
            ClientDelServidor.EnCanvi += Refrescar;
            ClientDelServidor.EnMissatge += Missatge;
            ClientDelServidor.EnPartidaAlNuvol += OferirLaPartida;
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            ClientDelServidor.EnCanvi -= Refrescar;
            ClientDelServidor.EnMissatge -= Missatge;
            ClientDelServidor.EnPartidaAlNuvol -= OferirLaPartida;
            if (Instancia == this) Instancia = null;
        }

        private static void Lligar(Button b, System.Action<ClientDelServidor> accio)
        {
            if (b == null) return;
            b.onClick.AddListener(() =>
            {
                GestorDAudio.Sonar(So.Toc);
                if (ClientDelServidor.Instancia != null) accio(ClientDelServidor.Instancia);
            });
        }

        public void Obrir()
        {
            if (arrel == null) return;
            if (!arrel.activeSelf) GestorDAudio.Sonar(So.Obrir);
            arrel.SetActive(true);
            arrel.transform.SetAsLastSibling();
            if (textMissatge != null) textMissatge.text = string.Empty;
            Refrescar();
            Analitica.Panell("Compte", true);
        }

        public void Tancar()
        {
            Analitica.Panell("Compte", false);
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
        }

        private void Refrescar()
        {
            if (!EstaObert) return;
            ClientDelServidor c = ClientDelServidor.Instancia;
            bool hiHa = c != null && c.TeSessio;
            bool apple = hiHa && c.EstaVinculatAmb(ClientDelServidor.Proveidor.Apple);
            bool google = hiHa && c.EstaVinculatAmb(ClientDelServidor.Proveidor.Google);

            if (textEstat != null)
                textEstat.text = !hiHa ? Textos.T("compte.sense_servidor")
                    : apple || google ? Textos.F("compte.vinculat_amb", apple && google ? "Apple · Google" : apple ? "Apple" : "Google")
                    : Textos.T("compte.anonim");
            Boto(botoVincularApple, textVincularApple, hiHa && !apple && !c.Ocupat, apple ? "compte.vinculat_apple" : "compte.vincular_apple");
            Boto(botoVincularGoogle, textVincularGoogle, hiHa && !google && !c.Ocupat, google ? "compte.vinculat_google" : "compte.vincular_google");
            // Entrar amb un altre compte, només mentre aquesta partida no està vinculada.
            if (seccioDEntrar != null) seccioDEntrar.SetActive(hiHa && !apple && !google);
            if (botoEntrarApple != null) botoEntrarApple.interactable = hiHa && !c.Ocupat;
            if (botoEntrarGoogle != null) botoEntrarGoogle.interactable = hiHa && !c.Ocupat;
            if (botoTancarSessio != null)
            {
                botoTancarSessio.gameObject.SetActive(hiHa && (apple || google));
                botoTancarSessio.interactable = hiHa && !c.Ocupat;
            }
            if (botoEliminarCompte != null)
            {
                botoEliminarCompte.gameObject.SetActive(hiHa);
                botoEliminarCompte.interactable = hiHa && !c.Ocupat;
            }
        }

        private static void Boto(Button b, TMP_Text t, bool actiu, string clau)
        {
            if (b != null) b.interactable = actiu;
            if (t != null) t.text = Textos.T(clau);
        }

        private void Missatge(string text)
        {
            if (textMissatge != null) textMissatge.text = text;
            // Amb el panell tancat (p. ex. després d'eliminar el compte), a baix de la pantalla.
            if (!EstaObert) AvisBreu.Mostrar(text);
            Refrescar();
        }

        // Has entrat amb un compte que té partida: carregar-la substitueix la d'aquí;
        // si no, es continua amb la d'aquí (sense vincular) i la del compte no es toca.
        private void OferirLaPartida(string json)
        {
            FinestraDeConfirmacio.Preguntar(
                Textos.T("compte.nuvol_titol"),
                Textos.T("compte.nuvol_text"),
                () =>
                {
                    Tancar();
                    if (ClientDelServidor.Instancia != null) ClientDelServidor.Instancia.CarregarLaPartidaDelNuvol(json);
                },
                siCancella: () =>
                {
                    if (ClientDelServidor.Instancia != null) ClientDelServidor.Instancia.QuedarseLaDAqui();
                },
                perillosa: true);
        }
    }
}
