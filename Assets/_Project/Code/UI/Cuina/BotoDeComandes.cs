using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El botó de les comandes al HUD: quantes n'hi ha ("3") i el punt vermell
    // si en pots servir alguna. Obre el panell de comandes.
    [RequireComponent(typeof(Button))]
    public class BotoDeComandes : MonoBehaviour
    {
        [Tooltip("Opcional: quantes comandes hi ha")]
        [SerializeField] private TMP_Text textNombre;

        private PuntDAvis _avis;
        private float _rellotge;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(() => { if (PanellDeComandes.Instancia != null) PanellDeComandes.Instancia.Obrir(); });
            if (!Funcionalitats.Comandes) gameObject.SetActive(false);
        }

        private void Update()
        {
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool avis = g != null && g.Activa && g.HiHaComandesPerServir;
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
