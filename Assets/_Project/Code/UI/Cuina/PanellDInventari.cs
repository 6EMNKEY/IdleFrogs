using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // L'inventari del territori on ets (ingredients i plats), amb el tope.
    // Global (Resources/UIGlobal): l'obre el botó d'inventari del mapa.
    public class PanellDInventari : MonoBehaviour
    {
        public static PanellDInventari Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoTancar;
        [SerializeField] private TMP_Text textTitol;
        [SerializeField] private RectTransform contingut;
        [SerializeField] private CasellaDeCuina plantilla;
        [Tooltip("\"123/300\"")]
        [SerializeField] private TMP_Text textTotal;
        [Tooltip("\"Encara no tens res\"")]
        [SerializeField] private TMP_Text textBuit;

        private readonly List<CasellaDeCuina> _caselles = new List<CasellaDeCuina>();

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (plantilla != null) plantilla.gameObject.SetActive(false);
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        public void Obrir()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            GestorDAudio.Sonar(So.Obrir);
            if (arrel != null) { arrel.SetActive(true); arrel.transform.SetAsLastSibling(); }
            if (g == null) return;

            PaisSO pais = GestorDePaisos.Instancia != null ? GestorDePaisos.Instancia.PaisActual : null;
            if (textTitol != null)
                textTitol.text = Textos.F("inventari.titol", pais != null ? pais.NomDelTerritori(g.Territori) : string.Empty);

            var tinc = new List<QuantitatGuardada>();
            foreach (QuantitatGuardada q in g.Dades.inventari) if (q != null && q.quantitat > 0) tinc.Add(q);
            while (_caselles.Count < tinc.Count) _caselles.Add(Instantiate(plantilla, contingut));
            for (int i = 0; i < _caselles.Count; i++)
            {
                bool hi = i < tinc.Count;
                _caselles[i].gameObject.SetActive(hi);
                if (hi) _caselles[i].Omplir(tinc[i].id, $"{IconesDeCuina.Nom(tinc[i].id)}  x{tinc[i].quantitat}");
            }
            if (textTotal != null) textTotal.text = Textos.F("cuina.inventari", g.Total, g.Capacitat);
            if (textBuit != null) textBuit.gameObject.SetActive(tinc.Count == 0);
        }

        public void Tancar()
        {
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
        }
    }
}
