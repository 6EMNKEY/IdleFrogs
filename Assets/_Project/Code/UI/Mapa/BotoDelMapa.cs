using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Un botó fix del HUD del mapa (inventari, missions, prestigi): fa el
    // mateix que un lloc del mapa, però no es mou amb la càmera.
    [RequireComponent(typeof(Button))]
    public class BotoDelMapa : MonoBehaviour
    {
        [SerializeField] private AccioDelMapa accio;
        [Tooltip("Opcional: el nom a sota (s'omple sol en l'idioma del jugador)")]
        [SerializeField] private TMP_Text textNom;
        [Tooltip("Opcional: el punt vermell (a la botiga, quan hi ha alguna cosa gratis per recollir)")]
        [SerializeField] private GameObject puntDAvis;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Tocar);
            if (!PuntDelMapa.Disponible(accio)) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Textos.EnCanviDIdioma += Refrescar;
            Refrescar();
        }

        private void OnDisable() => Textos.EnCanviDIdioma -= Refrescar;

        private PuntDAvis _avis;

        // El punt vermell: a la botiga, si hi ha alguna cosa gratis per recollir.
        // Sense un punt posat a mà, se'n fa un (PuntDAvis).
        private void Update()
        {
            bool avis = accio == AccioDelMapa.Botiga && GestorDeBotiga.Instancia != null && GestorDeBotiga.Instancia.HiHaGratisPerRecollir;
            if (puntDAvis != null)
            {
                if (puntDAvis.activeSelf != avis) puntDAvis.SetActive(avis);
                return;
            }
            if (_avis == null) _avis = PuntDAvisDe(gameObject);
            _avis.Mostrar(avis);
        }

        // El d'aquest objecte, o un de nou (sense ?? : amb objectes de Unity no és fiable).
        public static PuntDAvis PuntDAvisDe(GameObject go)
        {
            PuntDAvis p = go.GetComponent<PuntDAvis>();
            return p != null ? p : go.AddComponent<PuntDAvis>();
        }

        private void Tocar()
        {
            if (GestorDelMapa.Instancia != null) GestorDelMapa.Instancia.Obrir(accio);
        }

        private void Refrescar()
        {
            if (textNom != null) textNom.text = Textos.T(PuntDelMapa.ClauDelNom(accio));
        }
    }
}
