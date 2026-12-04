using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una comanda al panell: el rang (F…S), què demana (icona i "tens/cal"),
    // què paga i els botons de servir i rebutjar. Si el lloc és buit, el
    // temps que falta per a la següent.
    public class TargetaDeComanda : MonoBehaviour
    {
        [SerializeField] private Image fons;
        [SerializeField] private Image insignia;
        [SerializeField] private TMP_Text textRang;
        [SerializeField] private RectTransform linies;
        [SerializeField] private CasellaDeCuina plantillaDeLinia;
        [SerializeField] private TMP_Text textRecompensa;
        [SerializeField] private Button botoServir;
        [SerializeField] private Button botoRebutjar;
        [Tooltip("\"Nova comanda en 0:45\"")]
        [SerializeField] private TMP_Text textEspera;
        [SerializeField] private Color colorNormal = new Color(0.95f, 0.9f, 0.8f);
        [SerializeField] private Color colorSeleccionada = new Color(1f, 0.95f, 0.6f);
        [SerializeField] private Color colorBuida = new Color(0.75f, 0.72f, 0.68f);

        private readonly List<CasellaDeCuina> _linies = new List<CasellaDeCuina>();
        public int Index { get; set; }
        public Button BotoServir => botoServir;
        public Button BotoRebutjar => botoRebutjar;

        private void Awake()
        {
            if (plantillaDeLinia != null) plantillaDeLinia.gameObject.SetActive(false);
        }

        public void Omplir(ComandaGuardada c, bool seleccionada)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool activa = c != null && c.activa;

            if (fons != null) fons.color = !activa ? colorBuida : seleccionada ? colorSeleccionada : colorNormal;
            if (insignia != null)
            {
                insignia.gameObject.SetActive(activa);
                if (activa) insignia.color = IconesDeCuina.ColorDelRang(c.rang);
            }
            if (textRang != null) textRang.text = activa ? IconesDeCuina.NomDelRang(c.rang) : string.Empty;

            int n = activa ? c.linies.Count : 0;
            while (_linies.Count < n) _linies.Add(Instantiate(plantillaDeLinia, linies));
            for (int i = 0; i < _linies.Count; i++)
            {
                bool hi = i < n;
                _linies[i].gameObject.SetActive(hi);
                if (!hi) continue;
                LiniaDeComanda l = c.linies[i];
                int tinc = g != null ? g.Quantitat(l.id) : 0;
                string color = tinc >= l.quantitat ? "#2E7D32" : "#C62828";
                _linies[i].Omplir(l.id, $"<color={color}>{Mathf.Min(tinc, l.quantitat)}/{l.quantitat}</color>");
            }

            if (textRecompensa != null)
                textRecompensa.text = activa && g != null ? $"+{FormatadorDeNombres.Doblers(g.Recompensa(c))}{Icones.Moneda}" : string.Empty;
            if (botoServir != null)
            {
                botoServir.gameObject.SetActive(activa);
                if (activa) CompraAmbGemes.Pintar(botoServir, g != null && g.PotServir(Index));
            }
            if (botoRebutjar != null) botoRebutjar.gameObject.SetActive(activa);
            if (textEspera != null)
                textEspera.text = activa || g == null ? string.Empty
                    : Textos.F("comandes.nova_en", FormatadorDeNombres.Temps(g.SegonsPerALaSeguent(c)));
        }
    }
}
