using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    public enum AccioDelMapa { Botiga, Missions, Esdeveniments, Prestigi, Recerca, Arena, Inventari }

    // Un lloc del mapa que obre alguna cosa: la ciutat comercial (la botiga),
    // el cartell de les missions diàries, els esdeveniments, el prestigi...
    // Els que encara no existeixen diuen "Aviat". Necessita un collider.
    public class PuntDelMapa : MonoBehaviour, IEsPotTocar
    {
        [SerializeField] private AccioDelMapa accio;
        [Tooltip("Opcional: el nom (s'omple sol en l'idioma del jugador)")]
        [SerializeField] private TMP_Text textNom;
        [Tooltip("Opcional: el punt vermell (a la botiga, quan hi ha alguna cosa gratis per recollir)")]
        [SerializeField] private GameObject puntDAvis;
        [Tooltip("La mida del punt vermell que es crea sol (sense Punt D'Avis posat a mà ni component " +
                 "PuntDAvis): la part de l'alçada del dibuix del lloc, que és gran (una illa sencera)")]
        [Range(0.02f, 0.5f)] [SerializeField] private float midaDelPuntDAvis = 0.08f;

        private GestorDelMapa _mapa;

        public AccioDelMapa Accio => accio;

        public void Inicialitzar(GestorDelMapa mapa)
        {
            _mapa = mapa;
            MidaConstantAlMapa.Posar(textNom);
            // Les illes de la recerca i de l'arena no hi són si estan apagades.
            if (!Disponible(accio)) gameObject.SetActive(false);
        }

        public static bool Disponible(AccioDelMapa accio) =>
            (accio != AccioDelMapa.Recerca && accio != AccioDelMapa.Arena) || Funcionalitats.ArenaIRecerca;

        // El nom de cada lloc (també el fan servir els botons fixos del mapa).
        public static string ClauDelNom(AccioDelMapa accio) => accio switch
        {
            AccioDelMapa.Botiga => "mapa.ciutat",
            AccioDelMapa.Missions => "mapa.missions",
            AccioDelMapa.Esdeveniments => "mapa.esdeveniments",
            AccioDelMapa.Recerca => "mapa.recerca",
            AccioDelMapa.Arena => "mapa.arena",
            AccioDelMapa.Inventari => "mapa.inventari",
            _ => "mapa.prestigi"
        };

        public void EnTocar()
        {
            if (_mapa != null) _mapa.Obrir(accio);
        }

        public void Refrescar()
        {
            if (textNom != null) textNom.text = Textos.T(ClauDelNom(accio));

            bool avis = accio == AccioDelMapa.Botiga && GestorDeBotiga.Instancia != null && GestorDeBotiga.Instancia.HiHaGratisPerRecollir;
            if (puntDAvis != null)
            {
                if (puntDAvis.activeSelf != avis) puntDAvis.SetActive(avis);
            }
            else if (avis || GetComponent<PuntDAvis>() != null)
            {
                // Sense un punt posat a mà, se'n fa un (PuntDAvis), petit; si el
                // PuntDAvis ja hi era (posat a mà), mana la seva mida.
                bool nou = GetComponent<PuntDAvis>() == null;
                PuntDAvis p = BotoDelMapa.PuntDAvisDe(gameObject);
                if (nou) p.PosarMida(midaDelPuntDAvis);
                p.Mostrar(avis);
            }
        }
    }
}
