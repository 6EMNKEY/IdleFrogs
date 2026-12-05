using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // "+25 · 1,2K": amplia el rebost del territori. Si no arriben les monedes,
    // es pot posar la resta amb gemes (CompraAmbGemes), com a la resta del joc.
    // Al màxim, diu "Màxim" i no fa res.
    [RequireComponent(typeof(Button))]
    public class BotoDAmpliarElRebost : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;

        private Button _boto;
        private float _rellotge;

        private void Awake()
        {
            _boto = GetComponent<Button>();
            if (text == null) text = GetComponentInChildren<TMP_Text>(true);
            _boto.onClick.AddListener(Ampliar);
        }

        private void OnEnable() => Refrescar();

        private void Update()
        {
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            Refrescar();
        }

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || text == null) return;
            if (g.RebostAlMaxim)
            {
                text.text = Textos.T("rebost.maxim");
                CompraAmbGemes.Pintar(_boto, false);
                return;
            }
            double preu = g.PreuDAmpliarElRebost;
            text.text = Textos.F("rebost.ampliar", g.PlacesPerAmpliacio, FormatadorDeNombres.Doblers(preu) + Icones.Moneda);
            CompraAmbGemes.Pintar(_boto, CurrencyManager.Instancia != null && CurrencyManager.Instancia.doblersActuals >= preu);
        }

        private void Ampliar() => Comprar(Refrescar);

        // També des de l'avís de rebost ple. Si no arriben les monedes, la resta amb gemes.
        public static void Comprar(System.Action despres = null)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || g.RebostAlMaxim) { GestorDAudio.Sonar(So.Error); return; }
            double preu = g.PreuDAmpliarElRebost;
            int places = g.Capacitat + g.PlacesPerAmpliacio;
            CompraAmbGemes.Intentar(preu, Textos.T("rebost.titol"),
                enGemes => Textos.F("rebost.text", places, enGemes),
                () =>
                {
                    if (!g.AmpliarElRebost()) return;
                    GestorDAudio.Sonar(So.Recompensa);
                    despres?.Invoke();
                });
        }
    }
}
