using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una casella del calendari: el número del dia i el que dona, en dibuix (la
    // poció, el sac, les gemes) amb un numeret (el temps, quantes). Si la
    // recompensa no té dibuix, el text. Mantenir-la premuda explica què és.
    // La d'avui brilla i es pot tocar per recollir-la; les recollides porten el check.
    public class CasellaDelCalendari : MonoBehaviour
    {
        public enum Estat { Recollida, Avui, Futura }

        [SerializeField] private Image fons;
        [SerializeField] private Button boto;
        [SerializeField] private TMP_Text textDia;
        [Tooltip("Només si la recompensa no té dibuix")]
        [SerializeField] private TMP_Text textPremi;
        [Tooltip("El dibuix de la recompensa (IdleFrogs → Botiga → Pocions i sacs el posa)")]
        [SerializeField] private Image icona;
        [Tooltip("El numeret: el temps de la poció o del sac, quantes gemes...")]
        [SerializeField] private TMP_Text textNumero;
        [Tooltip("El check de les ja recollides")]
        [SerializeField] private GameObject marca;

        [Header("Colors del fons")]
        [SerializeField] private Color colorRecollida = new Color(0.62f, 0.6f, 0.55f);
        [SerializeField] private Color colorAvui = new Color(1f, 0.82f, 0.3f);
        [SerializeField] private Color colorFutura = new Color(0.97f, 0.92f, 0.8f);

        private PanellDelCalendari _panell;
        private Estat _estat;

        private void Awake()
        {
            if (boto != null) boto.onClick.AddListener(Tocar);
        }

        public void Pintar(PanellDelCalendari panell, int numero, DiaDelCalendari dia, Estat estat)
        {
            _panell = panell;
            _estat = estat;
            if (textDia != null) textDia.text = Textos.F("calendari.dia", numero);
            Recompensa r = dia != null && dia.recompenses.Count > 0 ? dia.recompenses[0] : null;
            Sprite dibuix = icona != null && dia != null && dia.recompenses.Count == 1 ? IconesDeRecompenses.Icona(r) : null;
            if (icona != null)
            {
                icona.sprite = dibuix;
                icona.preserveAspect = true;
                icona.gameObject.SetActive(dibuix != null);
            }
            if (textNumero != null)
            {
                string n = dibuix != null ? IconesDeRecompenses.Numero(r) : string.Empty;
                textNumero.gameObject.SetActive(!string.IsNullOrEmpty(n));
                textNumero.text = n;
            }
            if (textPremi != null)
            {
                textPremi.gameObject.SetActive(dibuix == null);
                textPremi.text = dibuix == null && dia != null ? TextosDeBotiga.Descripcio(dia.recompenses, "\n") : string.Empty;
            }
            if (dia != null)
                InfoDObjecte.Posar(gameObject, TextosDeBotiga.Descripcio(dia.recompenses, " + "),
                                   dia.recompenses.Count == 1 ? TextosDeBotiga.Explicacio(r) : null);
            if (fons != null) fons.color = estat == Estat.Recollida ? colorRecollida : estat == Estat.Avui ? colorAvui : colorFutura;
            if (marca != null && marca.activeSelf != (estat == Estat.Recollida)) marca.SetActive(estat == Estat.Recollida);
            if (boto != null) boto.interactable = estat == Estat.Avui;
            transform.localScale = Vector3.one;
        }

        // La d'avui batega.
        private void Update()
        {
            if (_estat != Estat.Avui) return;
            float e = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f);
            transform.localScale = new Vector3(e, e, 1f);
        }

        private void Tocar()
        {
            if (_estat == Estat.Avui && _panell != null) _panell.Recollir((RectTransform)transform);
        }
    }
}
