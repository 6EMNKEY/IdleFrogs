using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una nota del tauler de comandes: el client (un nom inventat), què paga i
    // el rang (F…S, la medalla si n'hi ha), amb una marca verda si ja la pots
    // enviar. Tocar-la la mostra al detall i la fa balancejar (BalanceigDeNota).
    // Si el lloc és buit, el temps que falta per a la següent.
    public class TargetaDeComanda : MonoBehaviour
    {
        [SerializeField] private Button boto;
        [SerializeField] private Image fons;
        [Tooltip("Es veu a la nota triada")]
        [SerializeField] private GameObject vora;
        [Tooltip("El nom del client (inventat: Resources/Cuina → Noms De Clients)")]
        [SerializeField] private TMP_Text textNom;
        [SerializeField] private TMP_Text textRecompensa;
        [SerializeField] private Image insignia;
        [SerializeField] private TMP_Text textRang;
        [Tooltip("La marca verda: es pot enviar")]
        [SerializeField] private GameObject marca;
        [Tooltip("\"Nova comanda en 0:45\"")]
        [SerializeField] private TMP_Text textEspera;
        [SerializeField] private Color colorNormal = new Color(1f, 0.96f, 0.7f);
        [SerializeField] private Color colorBuida = new Color(0.82f, 0.78f, 0.66f);
        [Tooltip("Opcional: el balanceig en tocar-la. Buit: el del mateix objecte, si n'hi ha")]
        [SerializeField] private BalanceigDeNota balanceig;
        [Tooltip("La insígnia es dibuixa per sobre de totes les notes (la medalla en surt i les del costat " +
                 "la taparien): tants ordres de dibuix per sobre del Canvas del panell")]
        [Min(1)] [SerializeField] private int insigniaPerSobre = 1;

        public int Index { get; set; }
        public Button Boto => boto;

        private Sprite _insigniaPerDefecte;

        private void Awake()
        {
            if (insignia != null) _insigniaPerDefecte = insignia.sprite;
            if (balanceig == null) balanceig = GetComponent<BalanceigDeNota>();
            PosarLaInsigniaAlDavant();
        }

        // Un Canvas propi amb un ordre de dibuix més alt: per sobre de les altres
        // notes, i continua girant amb la seva quan es balanceja.
        private void PosarLaInsigniaAlDavant()
        {
            if (insignia == null) return;
            Canvas pare = GetComponentInParent<Canvas>();
            if (pare == null) return;
            Canvas propi = insignia.GetComponent<Canvas>();
            if (propi == null) propi = insignia.gameObject.AddComponent<Canvas>();
            propi.overrideSorting = true;
            propi.sortingLayerID = pare.rootCanvas.sortingLayerID;
            propi.sortingOrder = pare.rootCanvas.sortingOrder + insigniaPerSobre;
        }

        public void Balancejar()
        {
            if (balanceig != null) balanceig.Balancejar();
        }

        public void Omplir(ComandaGuardada c, bool triada)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool activa = c != null && c.activa;

            if (fons != null) fons.color = activa ? colorNormal : colorBuida;
            if (vora != null) vora.SetActive(triada && activa);
            if (textRecompensa != null)
                textRecompensa.text = activa && g != null ? $"{FormatadorDeNombres.Doblers(g.Recompensa(c))} {Icones.Moneda}" : string.Empty;
            if (textNom != null) textNom.text = activa ? IconesDeCuina.NomDelClient(c.numero) : string.Empty;
            if (insignia != null) insignia.gameObject.SetActive(activa);
            if (activa) IconesDeCuina.PosarRang(insignia, textRang, c.rang, _insigniaPerDefecte);
            else if (textRang != null) textRang.text = string.Empty;
            if (marca != null) marca.SetActive(activa && g != null && g.PotServir(Index));
            if (textEspera != null)
                textEspera.text = activa || g == null ? string.Empty
                    : Textos.F("comandes.nova_en", FormatadorDeNombres.Temps(g.SegonsPerALaSeguent(c)));
            if (boto != null) boto.interactable = activa;
        }
    }
}
