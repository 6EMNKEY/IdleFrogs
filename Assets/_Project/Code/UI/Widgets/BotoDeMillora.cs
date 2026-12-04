using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Va al sprite del botó, amb un Collider2D. El toc li arriba del
    // DetectorDeTocs, igual que a les granotes.
    //
    // Dins d'un prefab es busca la unitat sol, perquè un prefab no pot
    // referenciar objectes d'escena. Però el botó del tren viu a sobre de
    // l'estació, que no és el tren: en aquest cas s'omple el camp a mà.
    public class BotoDeMillora : MonoBehaviour, IEsPotTocar
    {
        [Tooltip("Buit dins d'un prefab (es busca sol pujant per la jerarquia). " +
                 "Omple'l quan el botó no penja de la unitat que millora.")]
        [SerializeField] private UnitatMillorable unitat;

        private TMP_Text _textNivell;
        private PuntDAvis _avis;
        private float _rellotge;

        private void Awake()
        {
            if (unitat == null) unitat = GetComponentInParent<UnitatMillorable>();
            _textNivell = GetComponentInChildren<TMP_Text>();
            _avis = GetComponent<PuntDAvis>();
            if (_avis == null) _avis = gameObject.AddComponent<PuntDAvis>();
        }

        // El punt vermell: si ja es pot pagar com a mínim un nivell.
        private void Update()
        {
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.25f;
            CurrencyManager c = CurrencyManager.Instancia;
            bool pot = unitat != null && c != null && unitat.EstaComprat && unitat.Nivell < unitat.NivellMaxim &&
                       c.doblersActuals >= unitat.CostDeMillora(1);
            _avis.Mostrar(pot);
        }

        private void Start()
        {
            // Amb la cuina, el restaurant no es millora (no és un tram): tocar-lo obre la cuina.
            if (unitat is Tenda && Funcionalitats.Comandes)
            {
                gameObject.SetActive(false);
                return;
            }
            if (unitat == null || _textNivell == null)
            {
                Debug.LogError("BotoDeMillora: necessita una UnitatMillorable (al pare o al camp) i un TMP_Text a dins", this);
                enabled = false;
                return;
            }

            unitat.EnCanviDeNivell += Refrescar;
            Textos.EnCanviDIdioma += Refrescar;
            Refrescar();
        }

        private void OnDestroy()
        {
            if (unitat != null) unitat.EnCanviDeNivell -= Refrescar;
            Textos.EnCanviDIdioma -= Refrescar;
        }

        public void EnTocar()
        {
            if (!enabled) return;
            if (PanellDeMillora.Instancia != null)
                PanellDeMillora.Instancia.Obrir(unitat);
        }

        private void Refrescar() => _textNivell.text = Textos.F("mon.nivell", unitat.Nivell);
    }
}
