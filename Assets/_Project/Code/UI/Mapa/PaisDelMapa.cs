using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Un territori d'un país dibuixat al mapa (un objecte per territori; el
    // primer, 0). Necessita un collider (millor un PolygonCollider2D: Unity
    // en treu la forma del dibuix i només es toca sobre el territori). Totes
    // les peces són opcionals.
    public class PaisDelMapa : MonoBehaviour, IEsPotTocar
    {
        [SerializeField] private PaisSO pais;
        [Tooltip("Quin territori del país és (0 = el primer)")]
        [Range(0, Territoris.Maxim - 1)] [SerializeField] private int territori;

        [Header("Dibuix")]
        [Tooltip("Buit: el SpriteRenderer d'aquest objecte")]
        [SerializeField] private SpriteRenderer dibuix;
        [SerializeField] private Color colorBloquejat = new Color(0.5f, 0.5f, 0.5f, 1f);

        [Header("Peces (opcionals; textos del món: TextMeshPro, no UGUI)")]
        [SerializeField] private TMP_Text textNom;
        [SerializeField] private GameObject cadenat;
        [Tooltip("El preu del següent país o territori, a sota del nom")]
        [SerializeField] private TMP_Text textPreu;
        [Tooltip("La bombolla fosca darrere del preu (fill del text del preu, en mode Sliced): s'ajusta a la mida del text")]
        [SerializeField] private SpriteRenderer fonsDelPreu;
        [Tooltip("Espai entre el text del preu i la vora de la bombolla, en unitats del text")]
        [SerializeField] private Vector2 margeDelPreu = new Vector2(0.3f, 0.12f);
        [Tooltip("S'encén al país on ets")]
        [SerializeField] private GameObject marcDeLActual;

        [Header("El que ha guanyat mentre no hi eres")]
        [Tooltip("La bombolla amb la moneda del país (prefab BombollaDeGuanys): tocar-la ho recull. " +
                 "Si hi és, substitueix el cartellet de sota")]
        [SerializeField] private BombollaDeGuanys bombollaDeGuanys;
        [Tooltip("El cartellet amb els guanys i el botó de recollir (BotoRecollirDelMapa). S'amaga si no hi ha res")]
        [SerializeField] private GameObject arrelDeGuanys;
        [SerializeField] private TMP_Text textGuanys;

        private GestorDelMapa _mapa;
        private Color _colorNormal = Color.white;

        public PaisSO Pais => pais;
        public int Territori => territori;
        public int Zona => GestorDePaisos.Instancia != null ? GestorDePaisos.Instancia.ZonaDe(pais, territori) : -1;

        private void Awake()
        {
            if (dibuix == null) dibuix = GetComponent<SpriteRenderer>();
            if (dibuix != null) _colorNormal = dibuix.color;
        }

        public void Inicialitzar(GestorDelMapa mapa)
        {
            _mapa = mapa;
            // Els textos, sempre igual de grans a la pantalla (com al zoom màxim).
            MidaConstantAlMapa.Posar(textNom);
            MidaConstantAlMapa.Posar(textPreu);
            MidaConstantAlMapa.Posar(textGuanys);
        }

        public void EnTocar()
        {
            if (_mapa != null) _mapa.EnTocarPais(this);
        }

        public void Refrescar()
        {
            GestorDePaisos g = GestorDePaisos.Instancia;
            GameManager gm = GameManager.Instancia;
            if (pais == null || g == null) return;

            bool ciutat = pais.esCiutatComercial;
            bool obert = ciutat ? g.EstaDesbloquejat(pais) : g.TerritoriObert(pais, territori);
            // El preu del país següent, al seu primer territori; i el del
            // territori següent d'un país que ja tens.
            bool seguent = g.EsElSeguent(pais) && territori == 0;
            bool territoriSeguent = !ciutat && territori > 0 && g.SeguentTerritori(pais) == territori;
            int zona = Zona;
            bool actual = !ciutat && gm != null && zona == gm.Zona;

            if (dibuix != null) dibuix.color = obert ? _colorNormal : colorBloquejat;
            if (textNom != null) textNom.text = ciutat ? pais.NomVisible : pais.NomDelTerritori(territori);
            Activar(cadenat, !obert);
            Activar(marcDeLActual, actual);

            if (textPreu != null)
            {
                Activar(textPreu.gameObject, seguent || territoriSeguent);
                // El país, amb la moneda del país on ets; el territori, amb la del seu país.
                if (seguent) textPreu.text = FormatadorDeNombres.Doblers(pais.preuDeDesbloqueig) + Icones.MonedaDe(g.PaisActual);
                else if (territoriSeguent) textPreu.text = FormatadorDeNombres.Doblers(g.PreuDelTerritori(pais, territori)) + Icones.MonedaDe(pais);
                if (seguent || territoriSeguent) AjustarElFonsDelPreu();
            }

            double guanys = !ciutat && obert && gm != null ? gm.GuanysPendents(zona) : 0;
            if (bombollaDeGuanys != null)
            {
                // Només quan n'hi ha prou: almenys uns segons de producció (SegonsMinims del prefab).
                double perSegon = gm != null ? gm.GuanysPerSegon(zona) : 0;
                bool surt = guanys > 0 && (perSegon <= 0 || guanys >= perSegon * bombollaDeGuanys.SegonsMinims);
                Activar(bombollaDeGuanys.gameObject, surt);
                if (surt) bombollaDeGuanys.PosarMoneda(pais.iconaDeMoneda);
            }
            Activar(arrelDeGuanys, guanys > 0 && bombollaDeGuanys == null);
            if (guanys > 0 && textGuanys != null && bombollaDeGuanys == null)
                textGuanys.text = $"+{FormatadorDeNombres.Doblers(guanys)}{Icones.MonedaDe(pais)}";
        }

        // La bombolla fosca, a la mida del text (els dos en l'espai del text).
        private void AjustarElFonsDelPreu()
        {
            if (fonsDelPreu == null || textPreu == null) return;
            textPreu.ForceMeshUpdate();
            Bounds b = textPreu.textBounds;
            if (b.size.x <= 0f) return;
            fonsDelPreu.transform.localPosition = new Vector3(b.center.x, b.center.y, 0f);
            fonsDelPreu.size = new Vector2(b.size.x + margeDelPreu.x * 2f, b.size.y + margeDelPreu.y * 2f);
        }

        private static void Activar(GameObject go, bool si)
        {
            if (go != null && go.activeSelf != si) go.SetActive(si);
        }
    }
}
