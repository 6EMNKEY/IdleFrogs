using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La bombolla d'un territori del mapa quan ha guanyat diners mentre no hi
    // eres (com la de la cistella dels pantans), amb la icona de la moneda del
    // país. Tocar-la ho recull: en salten monedes i el número puja i s'esvaeix
    // (EfecteDeGuanys).
    //
    // És un prefab (Prefabs/Mapa/BombollaDeGuanys): s'hi pot canviar el dibuix,
    // la mida de la icona, el bot, les monedes i el text. El toc és del collider
    // del Fons, que té l'Order in Layer més alt que el país.
    public class BombollaDeGuanys : MonoBehaviour, IEsPotTocar
    {
        [Tooltip("El que puja i baixa (el fons i la icona)")]
        [SerializeField] private Transform cos;
        [SerializeField] private SpriteRenderer fons;
        [Tooltip("La moneda: la Icona De Moneda del país; si no en té, la que hi hagi aquí")]
        [SerializeField] private SpriteRenderer icona;
        [Tooltip("La icona: la part de l'alçada de la bombolla que ocupa")]
        [Range(0.2f, 1.2f)] [SerializeField] private float midaDeLaIcona = 0.7f;
        [Tooltip("Quant puja i baixa, en unitats del món")]
        [Min(0f)] [SerializeField] private float bot = 0.08f;
        [Min(0f)] [SerializeField] private float velocitatDelBot = 2.5f;
        [Tooltip("No surt fins que el territori ha guanyat almenys aquests segons de producció")]
        [Min(0f)] [SerializeField] private float segonsMinims = 30f;

        [Header("En recollir")]
        [Min(0)] [SerializeField] private int monedes = 8;
        [Tooltip("Fins on salten les monedes, en unitats del món")]
        [Min(0f)] [SerializeField] private float alcadaDelSalt = 1.2f;
        [Min(0.1f)] [SerializeField] private float segonsDeLesMonedes = 0.8f;
        [Tooltip("Les monedes: la part de la mida de la icona")]
        [Range(0.1f, 1.5f)] [SerializeField] private float midaDeLesMonedes = 0.6f;
        [Tooltip("El text \"+1,2M\" que puja i s'esvaeix (amagat: se'n fa una còpia)")]
        [SerializeField] private TMP_Text textFlotant;
        [Min(0f)] [SerializeField] private float pujadaDelText = 1.4f;
        [Min(0.1f)] [SerializeField] private float segonsDelText = 1.2f;

        public float SegonsMinims => segonsMinims;

        private PaisDelMapa _pais;
        private Vector3 _posicioDelCos;
        private float _fase;

        private void Awake()
        {
            _pais = GetComponentInParent<PaisDelMapa>();
            if (cos != null) _posicioDelCos = cos.localPosition;
            // Que no botin totes alhora.
            _fase = Random.value * Mathf.PI * 2f;
            if (textFlotant != null) textFlotant.gameObject.SetActive(false);
            PosarMoneda(null);
        }

        private void Update()
        {
            if (cos != null)
                cos.localPosition = _posicioDelCos + Vector3.up * (Mathf.Sin(Time.unscaledTime * velocitatDelBot + _fase) * bot);
        }

        // La moneda del país (null: es queda la del prefab), a la mida de la bombolla.
        public void PosarMoneda(Sprite moneda)
        {
            if (icona == null) return;
            if (moneda != null && icona.sprite != moneda) icona.sprite = moneda;
            float alcada = fons != null && fons.sprite != null ? fons.sprite.bounds.size.y : 1f;
            float mida = icona.sprite != null ? Mathf.Max(icona.sprite.bounds.size.x, icona.sprite.bounds.size.y) : 1f;
            icona.transform.localScale = Vector3.one * (midaDeLaIcona * alcada / Mathf.Max(0.01f, mida));
        }

        public void EnTocar()
        {
            if (_pais == null || GestorDelMapa.Instancia == null) return;
            // Abans de recollir: en recollir, la bombolla s'amaga.
            Vector3 on = icona != null ? icona.transform.position : transform.position;
            Sprite moneda = icona != null ? icona.sprite : null;
            float mida = (icona != null ? icona.bounds.size.y : 0.6f) * midaDeLesMonedes;
            int ordre = (icona != null ? icona.sortingOrder : 20) + 1;

            double guanys = GestorDelMapa.Instancia.Recollir(_pais);
            if (guanys <= 0) return;
            EfecteDeGuanys.Crear(on, moneda, mida, ordre, monedes, alcadaDelSalt, segonsDeLesMonedes,
                                 textFlotant, $"+{FormatadorDeNombres.Doblers(guanys)}{Icones.MonedaDe(_pais.Pais)}",
                                 pujadaDelText, segonsDelText);
        }
    }
}
