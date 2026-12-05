using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Quan el rebost s'omple, les granotes ja no poden guardar res: surt la
    // finestra de confirmació oferint d'ampliar-lo (amb diners, o la resta amb
    // gemes). Com a molt una vegada cada 'minutsEntreAvisos', i mai a sobre
    // d'una altra pregunta.
    public class AvisDeRebostPle : MonoBehaviour
    {
        [Min(0)] [SerializeField] private float minutsEntreAvisos = 5f;

        private float _properAvis = -1f;
        private bool _pendent;

        private void Start()
        {
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnRebostPle += Ple;
        }

        private void OnDestroy()
        {
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnRebostPle -= Ple;
        }

        private void Ple() => _pendent = true;

        private void Update()
        {
            if (!_pendent || Time.unscaledTime < _properAvis) return;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || !g.Desbloquejada || !g.Ple || g.RebostAlMaxim) { _pendent = false; return; }
            // Que no tapi una altra pregunta ni un panell obert: s'espera.
            if (FinestraDeConfirmacio.Instancia != null && FinestraDeConfirmacio.Instancia.EstaOberta) return;
            if ((PanellDeCuina.Instancia != null && PanellDeCuina.Instancia.EstaObert) ||
                (PanellDeComandes.Instancia != null && PanellDeComandes.Instancia.EstaObert) ||
                (PanellDelPanta.Instancia != null && PanellDelPanta.Instancia.EstaObert)) return;

            _pendent = false;
            _properAvis = Time.unscaledTime + minutsEntreAvisos * 60f;
            double preu = g.PreuDAmpliarElRebost;
            FinestraDeConfirmacio.Preguntar(
                Textos.T("rebost.ple_titol"),
                Textos.F("rebost.ple_text", g.Capacitat + g.PlacesPerAmpliacio, FormatadorDeNombres.Doblers(preu) + Icones.Moneda),
                () => BotoDAmpliarElRebost.Comprar(),
                textAcceptar: FormatadorDeNombres.Doblers(preu) + Icones.Moneda);
        }
    }
}
