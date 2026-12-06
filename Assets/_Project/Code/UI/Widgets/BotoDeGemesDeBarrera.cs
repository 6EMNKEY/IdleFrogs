using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // "Acabar ara" d'una barrera amb gemes: només surt mentre compta. El preu
    // baixa amb el temps que falta (Barrera → Gemes Per Hora). Tocar-lo
    // pregunta i, si acceptes, la barrera s'obre; sense gemes, la botiga.
    //
    // Va en un fill de la Barrera, amb un dibuix i un collider, com el
    // BotoDAnunciDeBarrera.
    public class BotoDeGemesDeBarrera : MonoBehaviour, IEsPotTocar
    {
        [Tooltip("El que s'amaga i es mostra. Buit: el dibuix i els textos d'aquest objecte")]
        [SerializeField] private GameObject arrel;
        [Tooltip("El preu en gemes. Buit: el primer text dels fills")]
        [SerializeField] private TMP_Text text;

        private Barrera _barrera;
        private Collider2D _collider;

        private void Awake()
        {
            _barrera = GetComponentInParent<Barrera>();
            _collider = GetComponent<Collider2D>();
            if (text == null) text = GetComponentInChildren<TMP_Text>(true);
        }

        private void Start()
        {
            if (_barrera == null)
            {
                Debug.LogError("BotoDeGemesDeBarrera: ha de penjar d'una Barrera", this);
                enabled = false;
                return;
            }
            _barrera.EnCanviDeTemps += Refrescar;
            if (GameManager.Instancia != null) GameManager.Instancia.EnTickDeSegon += Refrescar;
            Refrescar();
        }

        private void OnDestroy()
        {
            if (_barrera != null) _barrera.EnCanviDeTemps -= Refrescar;
            if (GameManager.Instancia != null) GameManager.Instancia.EnTickDeSegon -= Refrescar;
        }

        public void EnTocar()
        {
            if (!enabled || _barrera == null || !_barrera.EsPotAcabarAmbGemes) return;
            int gemes = _barrera.GemesPerAcabar;
            string preu = FormatadorDeNombres.Doblers(gemes) + Icones.Gema;
            FinestraDeConfirmacio.Preguntar(
                Textos.T("barrera.acabar_titol"),
                Textos.F("barrera.acabar_text", preu),
                Acabar,
                textAcceptar: preu,
                // El preu baixa mentre es pensa; si s'obre sola, la finestra marxa.
                refresc: () => _barrera == null || !_barrera.EsPotAcabarAmbGemes ? null
                    : new EstatDeConfirmacio { textAcceptar = FormatadorDeNombres.Doblers(_barrera.GemesPerAcabar) + Icones.Gema });
        }

        private void Acabar()
        {
            if (_barrera == null || !_barrera.EsPotAcabarAmbGemes) return;
            CurrencyManager c = CurrencyManager.Instancia;
            if (c == null || c.gemesActuals < _barrera.GemesPerAcabar)
            {
                GestorDAudio.Sonar(So.Error);
                if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.ObrirA(SeccioDeBotiga.Gemes);
                return;
            }
            bool fet = _barrera.AcabarAmbGemes();
            GestorDAudio.Sonar(fet ? So.Recompensa : So.Error);
            Refrescar();
        }

        private void Refrescar()
        {
            if (_barrera == null) return;
            bool visible = _barrera.EsPotAcabarAmbGemes;
            Mostrar(visible);
            if (visible && text != null) text.text = FormatadorDeNombres.Doblers(_barrera.GemesPerAcabar) + Icones.Gema;
        }

        private void Mostrar(bool visible)
        {
            if (arrel != null && arrel != gameObject)
            {
                if (arrel.activeSelf != visible) arrel.SetActive(visible);
            }
            else
            {
                // Aquest objecte ha de seguir encès: s'apaguen el dibuix i els textos.
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
            }
            if (_collider != null) _collider.enabled = visible;
        }
    }
}
