using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El botó de les comandes al HUD: quantes n'hi ha ("3") i el punt vermell
    // si en pots servir alguna. Obre el panell de comandes. No es veu fins
    // que la cuina és desbloquejada (al primer territori, el segon pantà).
    [RequireComponent(typeof(Button))]
    public class BotoDeComandes : MonoBehaviour
    {
        [Tooltip("Opcional: quantes comandes hi ha")]
        [SerializeField] private TMP_Text textNombre;

        private PuntDAvis _avis;
        private float _rellotge;
        private CanvasGroup _grup;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => { if (PanellDeComandes.Instancia != null) PanellDeComandes.Instancia.Obrir(); });
            if (!Funcionalitats.Comandes) gameObject.SetActive(false);
            // S'amaga amb un CanvasGroup: apagant l'objecte, l'Update no tornaria a mirar.
            _grup = GetComponent<CanvasGroup>();
            if (_grup == null) _grup = gameObject.AddComponent<CanvasGroup>();
            Mostrar(false);
        }

        private void Mostrar(bool si)
        {
            _grup.alpha = si ? 1f : 0f;
            _grup.interactable = si;
            _grup.blocksRaycasts = si;
        }

        private void Update()
        {
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool obert = g != null && g.ComandesObertes;
            Mostrar(obert);
            bool avis = obert && g.HiHaComandesPerServir;
            if (textNombre != null) textNombre.text = g != null && g.Activa ? g.ComandesActives.ToString() : string.Empty;
            if (_avis == null)
            {
                if (!avis) return;
                _avis = BotoDelMapa.PuntDAvisDe(gameObject);
            }
            _avis.Mostrar(avis);
        }
    }
}
