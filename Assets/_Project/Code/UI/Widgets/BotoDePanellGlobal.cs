using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    public enum AccioDeBoto { Botiga, Configuracio, Mapa, TornarAlPais, Prestigi, Recerca, Arena }

    // Un botó del HUD que obre una cosa que no és de l'escena: la botiga i
    // els ajustos viuen a UIGlobal (fora de les escenes), així que el panell
    // no pot tenir una referència al botó. El botó els crida a ells.
    [RequireComponent(typeof(Button))]
    public class BotoDePanellGlobal : MonoBehaviour
    {
        [SerializeField] private AccioDeBoto accio;
        public AccioDeBoto Accio => accio;

        [Header("Punt vermell (botiga i mapa)")]
        [Tooltip("Mapa: avisa quan un territori ha guanyat almenys aquesta fracció del que té el seu país " +
                 "(0,1 = un 10 %). La botiga avisa quan hi ha alguna cosa gratis per recollir")]
        [Range(0.01f, 2f)] [SerializeField] private float fraccioPerAvisar = 0.1f;

        private PuntDAvis _avis;
        private float _rellotge;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Fer);
            // Amb l'arena apagada, els seus botons (i el de la recerca) no hi són.
            if ((accio == AccioDeBoto.Recerca || accio == AccioDeBoto.Arena) && !Funcionalitats.ArenaIRecerca)
                gameObject.SetActive(false);
        }

        private void Update()
        {
            if (accio != AccioDeBoto.Botiga && accio != AccioDeBoto.Mapa) return;
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            bool avis = accio == AccioDeBoto.Botiga
                ? GestorDeBotiga.Instancia != null && GestorDeBotiga.Instancia.HiHaGratisPerRecollir
                : GameManager.Instancia != null && GameManager.Instancia.HiHaGuanysPerRecollir(fraccioPerAvisar);
            if (_avis == null)
            {
                if (!avis) return;
                _avis = BotoDelMapa.PuntDAvisDe(gameObject);
            }
            _avis.Mostrar(avis);
        }

        private void Fer()
        {
            switch (accio)
            {
                case AccioDeBoto.Botiga:
                    if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.Obrir();
                    break;
                case AccioDeBoto.Configuracio:
                    if (PanellDeConfiguracio.Instancia != null) PanellDeConfiguracio.Instancia.Obrir();
                    break;
                case AccioDeBoto.Mapa:
                    GestorDAudio.Sonar(So.Obrir);
                    if (GameManager.Instancia != null) GameManager.Instancia.AnarAlMapa();
                    break;
                case AccioDeBoto.TornarAlPais:
                    GestorDAudio.Sonar(So.Tancar);
                    if (GameManager.Instancia != null) GameManager.Instancia.TornarAlPais();
                    break;
                case AccioDeBoto.Prestigi:
                    GestorDAudio.Sonar(So.Obrir);
                    if (GameManager.Instancia != null) GameManager.Instancia.AnarAlPrestigi();
                    break;
                case AccioDeBoto.Recerca:
                    GestorDAudio.Sonar(So.Obrir);
                    if (GameManager.Instancia != null) GameManager.Instancia.AnarALaRecerca();
                    break;
                case AccioDeBoto.Arena:
                    GestorDAudio.Sonar(So.Obrir);
                    if (GameManager.Instancia != null) GameManager.Instancia.AnarALArena();
                    break;
            }
        }
    }
}
