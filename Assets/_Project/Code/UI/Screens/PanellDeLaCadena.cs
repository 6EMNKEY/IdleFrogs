using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El "?" del costat de l'ingrés idle: el que fan els pantans i el que pot
    // portar el tren, per segon. El més baix és el que frena (porta el "!").
    // Amb una habilitat d'encarregat encesa que hi afecta, el número puja una
    // estona: es pinta d'un altre color.
    public class PanellDeLaCadena : MonoBehaviour
    {
        public static PanellDeLaCadena Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoTancar;
        [SerializeField] private TMP_Text textPantans;
        [SerializeField] private TMP_Text textTren;
        [Tooltip("El \"!\" del que frena")]
        [SerializeField] private GameObject marcaPantans;
        [SerializeField] private GameObject marcaTren;
        [SerializeField] private Color colorNormal = new Color(0.2f, 0.12f, 0.06f);
        [Tooltip("Amb una habilitat encesa que l'apuja")]
        [SerializeField] private Color colorAmbHabilitat = new Color(0.1f, 0.55f, 0.95f);

        private float _rellotge;

        public bool EstaObert => arrel != null && arrel.activeSelf;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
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
            _rellotge = 0f;
            Refrescar();
            Analitica.Panell("Produccio", true);
        }

        public void Tancar()
        {
            Analitica.Panell("Produccio", false);
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
        }

        private void Update()
        {
            if (!EstaObert) return;
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            Refrescar();
        }

        private void Refrescar()
        {
            GameManager gm = GameManager.Instancia;
            if (gm == null) return;
            MesuresDeLaCadena ara = gm.Mesures();
            MesuresDeLaCadena sempre = gm.Mesures(senseHabilitats: true);
            double factor = (GestorDeBotiga.Instancia != null ? GestorDeBotiga.Instancia.FactorPermanent : 1) * gm.FactorDelPais;

            Pintar(textPantans, ara.pantans * factor, ara.pantans > sempre.pantans * 1.0001);
            Pintar(textTren, ara.tren * factor, ara.tren > sempre.tren * 1.0001);
            bool frenenElsPantans = ara.pantans <= ara.tren;
            if (marcaPantans != null) marcaPantans.SetActive(frenenElsPantans);
            if (marcaTren != null) marcaTren.SetActive(!frenenElsPantans);
        }

        private void Pintar(TMP_Text t, double perSegon, bool ambHabilitat)
        {
            if (t == null) return;
            t.text = FormatadorDeNombres.Ritme(perSegon) + Icones.Moneda;
            t.color = ambHabilitat ? colorAmbHabilitat : colorNormal;
        }
    }
}
