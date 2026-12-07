using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // "Opinió" (als ajustos): el tester escriu què li ha passat o què pensa i
    // s'envia al servidor amb el context de la partida (on era, què tenia).
    public class PanellDeComentaris : MonoBehaviour
    {
        public static PanellDeComentaris Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoTancar;
        [SerializeField] private TMP_InputField camp;
        [SerializeField] private Button botoEnviar;
        [SerializeField] private TMP_Text textMissatge;

        private bool _enviant;

        public bool EstaObert => arrel != null && arrel.activeSelf;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            if (botoEnviar != null) botoEnviar.onClick.AddListener(Enviar);
            if (camp != null) camp.characterLimit = ClientDelServidor.LlargadaMaximaDelComentari;
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        public void Obrir()
        {
            if (arrel == null) return;
            if (!arrel.activeSelf) GestorDAudio.Sonar(So.Obrir);
            arrel.SetActive(true);
            arrel.transform.SetAsLastSibling();
            Missatge(string.Empty);
            Analitica.Panell("Comentaris", true);
        }

        public void Tancar()
        {
            Analitica.Panell("Comentaris", false);
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
        }

        private void Enviar()
        {
            if (_enviant || camp == null) return;
            if (string.IsNullOrWhiteSpace(camp.text)) { Missatge(Textos.T("comentari.buit")); return; }
            ClientDelServidor c = ClientDelServidor.Instancia;
            if (c == null || !c.TeSessio) { Missatge(Textos.T("compte.sense_servidor")); return; }
            _enviant = true;
            if (botoEnviar != null) botoEnviar.interactable = false;
            c.EnviarComentari(camp.text, ok =>
            {
                _enviant = false;
                if (botoEnviar != null) botoEnviar.interactable = true;
                if (ok) { camp.text = string.Empty; GestorDAudio.Sonar(So.Recompensa); }
                else GestorDAudio.Sonar(So.Error);
                Missatge(Textos.T(ok ? "comentari.enviat" : "comentari.error"));
            });
        }

        private void Missatge(string text)
        {
            if (textMissatge != null) textMissatge.text = text;
        }
    }
}
