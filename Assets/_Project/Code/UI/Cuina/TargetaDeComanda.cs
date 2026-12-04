using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una nota del tauler de comandes: què paga i el rang (F…S), amb una
    // marca verda si ja la pots enviar. Tocar-la la mostra al detall. Si el
    // lloc és buit, el temps que falta per a la següent.
    public class TargetaDeComanda : MonoBehaviour
    {
        [SerializeField] private Button boto;
        [SerializeField] private Image fons;
        [Tooltip("Es veu a la nota triada")]
        [SerializeField] private GameObject vora;
        [SerializeField] private TMP_Text textRecompensa;
        [SerializeField] private Image insignia;
        [SerializeField] private TMP_Text textRang;
        [Tooltip("La marca verda: es pot enviar")]
        [SerializeField] private GameObject marca;
        [Tooltip("\"Nova comanda en 0:45\"")]
        [SerializeField] private TMP_Text textEspera;
        [SerializeField] private Color colorNormal = new Color(1f, 0.96f, 0.7f);
        [SerializeField] private Color colorBuida = new Color(0.82f, 0.78f, 0.66f);

        public int Index { get; set; }
        public Button Boto => boto;

        public void Omplir(ComandaGuardada c, bool triada)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool activa = c != null && c.activa;

            if (fons != null) fons.color = activa ? colorNormal : colorBuida;
            if (vora != null) vora.SetActive(triada && activa);
            if (textRecompensa != null)
                textRecompensa.text = activa && g != null ? $"{FormatadorDeNombres.Doblers(g.Recompensa(c))} {Icones.Moneda}" : string.Empty;
            if (insignia != null)
            {
                insignia.gameObject.SetActive(activa);
                if (activa) insignia.color = IconesDeCuina.ColorDelRang(c.rang);
            }
            if (textRang != null) textRang.text = activa ? IconesDeCuina.NomDelRang(c.rang) : string.Empty;
            if (marca != null) marca.SetActive(activa && g != null && g.PotServir(Index));
            if (textEspera != null)
                textEspera.text = activa || g == null ? string.Empty
                    : Textos.F("comandes.nova_en", FormatadorDeNombres.Temps(g.SegonsPerALaSeguent(c)));
            if (boto != null) boto.interactable = activa;
        }
    }
}
