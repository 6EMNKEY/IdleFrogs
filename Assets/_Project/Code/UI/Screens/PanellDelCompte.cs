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
            // Un sol botó per proveïdor: sense compte, entra (i si el compte ja té partida,
            // es pregunta); amb el compte d'un altre proveïdor, hi vincula aquest.
            Lligar(botoVincularApple, c => EntrarOVincular(c, ClientDelServidor.Proveidor.Apple));
            Lligar(botoVincularGoogle, c => EntrarOVincular(c, ClientDelServidor.Proveidor.Google));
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

        private static void EntrarOVincular(ClientDelServidor c, ClientDelServidor.Proveidor p)
        {
            bool vinculat = c.EstaVinculatAmb(ClientDelServidor.Proveidor.Apple) || c.EstaVinculatAmb(ClientDelServidor.Proveidor.Google);
            if (vinculat) c.Vincular(p);
            else c.Entrar(p);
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
            bool cap = !apple && !google;
            Boto(botoVincularApple, textVincularApple, hiHa && !apple && !c.Ocupat,
                 apple ? "compte.vinculat_apple" : cap ? "compte.entrar_apple" : "compte.vincular_apple");
            Boto(botoVincularGoogle, textVincularGoogle, hiHa && !google && !c.Ocupat,
                 google ? "compte.vinculat_google" : cap ? "compte.entrar_google" : "compte.vincular_google");
            // Ja no cal: els botons de dalt fan d'entrar i de vincular alhora.
            if (seccioDEntrar != null) seccioDEntrar.SetActive(false);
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

        // Has entrat amb un compte que ja té partida al núvol:
        //  · Acceptar → "Tot el d'aquest mòbil es perdrà" → es carrega la del núvol.
        //  · No → es queda la d'aquí, que passa a desar-se en aquest compte.
        //  · La creu → cancel·lar: no canvia res ni es vincula res.
        private void OferirLaPartida(string json)
        {
            FinestraDeConfirmacio.Preguntar(
                Textos.T("compte.nuvol_titol"),
                Textos.T("compte.nuvol_text"),
                () => Assegurar(json),
                siCancella: () =>
                {
                    if (ClientDelServidor.Instancia != null) ClientDelServidor.Instancia.QuedarseLaDAqui();
                },
                textAcceptar: Textos.T("compte.nuvol_si"),
                textCancellar: Textos.T("compte.nuvol_no"),
                siTanca: () =>
                {
                    if (ClientDelServidor.Instancia != null) ClientDelServidor.Instancia.CancellarLEntrada();
                });
        }

        private void Assegurar(string json)
        {
            FinestraDeConfirmacio.Preguntar(
                Textos.T("compte.segur_titol"),
                Textos.T("compte.segur_text"),
                () =>
                {
                    Tancar();
                    if (ClientDelServidor.Instancia != null) ClientDelServidor.Instancia.CarregarLaPartidaDelNuvol(json);
                },
                // S'ho ha repensat: torna a la primera pregunta.
                siCancella: () => OferirLaPartida(json),
                textAcceptar: Textos.T("compte.nuvol_si"),
                perillosa: true,
                siTanca: () => OferirLaPartida(json));
        }
    }
}
