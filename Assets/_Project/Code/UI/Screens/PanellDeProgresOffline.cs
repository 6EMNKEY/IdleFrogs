using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // "Offline Progress!!": el que has guanyat mentre no hi eres, idle × temps.
    //
    // Els doblers no es donen en carregar: es queden pendents (i guardats) fins
    // que el jugador tria. Dos botons cobren el doble, un pagant gemes i
    // l'altre veient un vídeo; la creu cobra el que hi ha, sense doblar. Les
    // monedes volen del total cap al comptador.
    //
    // En obrir-lo, el total compta de 0 fins al que s'ha guanyat amb les lletres
    // ballant (uns 2 segons) i fa un petit salt en arribar.
    public class PanellDeProgresOffline : MonoBehaviour
    {
        [Header("Arrel del panell (el que s'amaga i es mostra)")]
        [SerializeField] private GameObject arrel;

        [Header("Textos")]
        [Tooltip("\"36000s x 18.5B\" i la moneda")]
        [SerializeField] private TMP_Text textCalcul;
        [Tooltip("El càlcul ja no surt (només el total): marca-ho per tornar-lo a ensenyar")]
        [SerializeField] private bool mostrarElCalcul;
        [Tooltip("\"78T!!\" i la moneda")]
        [SerializeField] private TMP_Text textTotal;

        [Header("Animació del total en obrir")]
        [Tooltip("Segons que triga a comptar de 0 al total")]
        [Range(0.5f, 3f)] [SerializeField] private float segonsDelComptador = 2f;
        [Tooltip("Quant ballen les lletres mentre compta, en unitats del Canvas")]
        [Min(0f)] [SerializeField] private float ballDeLesLletres = 10f;

        [Header("Sons (GestorDAudio: OfflineEntrar i OfflineComptador; sense clips, Recompensa i Moneda)")]
        [Tooltip("Segons entre dos tics mentre el número puja")]
        [Range(0.03f, 0.5f)] [SerializeField] private float segonsEntreTics = 0.08f;
        [Tooltip("El to del primer tic i del darrer (cada cop més agut)")]
        [SerializeField] private Vector2 toDelsTics = new Vector2(0.9f, 1.5f);

        [Header("Esclat de monedes en cobrar")]
        [Tooltip("D'on surten les monedes. Buit: del text del total")]
        [SerializeField] private RectTransform origenDeLEsclat;

        [Header("x2 pagant gemes")]
        [FormerlySerializedAs("botoAcceptar")]
        [SerializeField] private Button botoX2Gemes;
        [Tooltip("Opcional: el text del botó (\"x2 200 gemes\"). Buit: el primer TMP de dins del botó")]
        [SerializeField] private TMP_Text textX2Gemes;
        [Min(0)] [SerializeField] private int gemesPerX2 = 200;

        [Header("x2 veient un vídeo (amb \"Sense anuncis\", sense vídeo)")]
        [SerializeField] private Button botoX2Anunci;
        [Tooltip("Opcional: el text del botó x2. Buit: el primer TMP de dins del botó")]
        [SerializeField] private TMP_Text textX2Anunci;

        [Header("La creu: cobra sense doblar")]
        [SerializeField] private Button botoTancar;

        private bool _esperantAnunci;
        private Coroutine _animacio;
        private Vector3 _escalaDelTotal = Vector3.one;

        private void Awake()
        {
            if (textTotal != null) _escalaDelTotal = textTotal.transform.localScale;
            if (botoTancar != null) botoTancar.onClick.AddListener(Cobrar);
            if (botoX2Gemes != null)
            {
                botoX2Gemes.onClick.AddListener(CobrarDobleAmbGemes);
                if (textX2Gemes == null) textX2Gemes = botoX2Gemes.GetComponentInChildren<TMP_Text>(true);
            }
            if (botoX2Anunci != null)
            {
                botoX2Anunci.onClick.AddListener(CobrarDoble);
                if (textX2Anunci == null) textX2Anunci = botoX2Anunci.GetComponentInChildren<TMP_Text>(true);
            }
            // Aquests textos els posa el panell: un TextLocalitzat ("ACCEPT") els trepitjaria.
            NoLocalitzar(textX2Gemes);
            NoLocalitzar(textX2Anunci);
            if (arrel != null) arrel.SetActive(false);
        }

        // El GameManager pot haver fet el càlcul abans o després d'aquest
        // Start: si ja hi ha una recompensa pendent, s'ensenya ara; si no,
        // arribarà per l'event.
        private void Start()
        {
            if (GameManager.Instancia == null) return;

            GameManager.Instancia.EnProgresOffline += Ensenyar;
            // Si compra gemes a la botiga amb el panell obert, el botó s'encén.
            if (CurrencyManager.Instancia != null) CurrencyManager.Instancia.EnCanviDeGemes += RefrescarPerGemes;
            if (GameManager.Instancia.HiHaRecompensaOffline)
                Ensenyar(GameManager.Instancia.RecompensaOfflinePendent);
        }

        private void OnDestroy()
        {
            if (GameManager.Instancia != null)
                GameManager.Instancia.EnProgresOffline -= Ensenyar;
            if (CurrencyManager.Instancia != null) CurrencyManager.Instancia.EnCanviDeGemes -= RefrescarPerGemes;
        }

        private void Ensenyar(RecompensaOffline r)
        {
            if (textCalcul != null)
            {
                textCalcul.gameObject.SetActive(mostrarElCalcul);
                string segons = System.Math.Round(r.segonsComptats).ToString("0", CultureInfo.InvariantCulture);
                textCalcul.text = $"{segons}s x {FormatadorDeNombres.Doblers(r.PerSegon)}{Icones.Moneda}";
            }
            if (textTotal != null) textTotal.text = TextDelTotal(r.doblers);

            if (arrel != null) arrel.SetActive(true);
            RefrescarBotons();
            GestorDAudio.Sonar(So.OfflineEntrar, So.Recompensa);
            if (textTotal != null && isActiveAndEnabled)
            {
                AturarLAnimacio();
                _animacio = StartCoroutine(ComptarElTotal(r.doblers));
            }
        }

        private static string TextDelTotal(double doblers) => $"{FormatadorDeNombres.Doblers(doblers)}!!{Icones.Moneda}";

        // De 0 al total (cada cop més a poc a poc) amb les lletres ballant, i un
        // petit salt en arribar: uns 2,25 segons en total.
        private IEnumerator ComptarElTotal(double total)
        {
            float properTic = 0f;
            for (float t = 0f; t < segonsDelComptador; t += Time.unscaledDeltaTime)
            {
                float f = t / segonsDelComptador;
                if (t >= properTic)
                {
                    properTic = t + segonsEntreTics;
                    GestorDAudio.Sonar(So.OfflineComptador, So.Moneda, Mathf.Lerp(toDelsTics.x, toDelsTics.y, f));
                }
                textTotal.text = TextDelTotal(total * (1f - Mathf.Pow(1f - f, 3f)));
                BallarLesLletres(Time.unscaledTime, ballDeLesLletres * (1f - 0.7f * f));
                yield return null;
            }
            textTotal.text = TextDelTotal(total);
            const float salt = 0.25f;
            for (float t = 0f; t < salt; t += Time.unscaledDeltaTime)
            {
                textTotal.transform.localScale = _escalaDelTotal * (1f + 0.15f * Mathf.Sin(t / salt * Mathf.PI));
                yield return null;
            }
            textTotal.transform.localScale = _escalaDelTotal;
            _animacio = null;
        }

        // Cada lletra puja i baixa una mica, desfasada de la del costat (una onada).
        private void BallarLesLletres(float temps, float amplitud)
        {
            textTotal.ForceMeshUpdate();
            TMP_TextInfo info = textTotal.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo c = info.characterInfo[i];
                if (!c.isVisible) continue;
                Vector3[] vertexs = info.meshInfo[c.materialReferenceIndex].vertices;
                var d = new Vector3(0f, Mathf.Sin(temps * 12f + i * 0.8f) * amplitud, 0f);
                for (int k = 0; k < 4; k++) vertexs[c.vertexIndex + k] += d;
            }
            textTotal.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }

        private void AturarLAnimacio()
        {
            if (_animacio != null) StopCoroutine(_animacio);
            _animacio = null;
            if (textTotal != null) textTotal.transform.localScale = _escalaDelTotal;
        }

        private void RefrescarPerGemes(int _)
        {
            if (arrel == null || arrel.activeSelf) RefrescarBotons();
        }

        private static void NoLocalitzar(TMP_Text t)
        {
            TextLocalitzat loc = t != null ? t.GetComponent<TextLocalitzat>() : null;
            if (loc != null) loc.enabled = false;
        }

        private void RefrescarBotons()
        {
            if (textX2Gemes != null) textX2Gemes.text = Textos.F("offline.x2_gemes", FormatadorDeNombres.Doblers(gemesPerX2) + Icones.Gema);
            if (textX2Anunci != null)
                textX2Anunci.text = Textos.F("anunci.xn", FormatadorDeNombres.Factor(2 + Recerca.Suma(TipusDEfecteDeRecerca.AnunciOffline)));
            CompraAmbGemes.Pintar(botoX2Gemes, CurrencyManager.Instancia != null && CurrencyManager.Instancia.gemesActuals >= gemesPerX2);
        }

        public void Cobrar() => Cobrar(1);

        // Sense prou gemes s'obre la botiga a Gemes i el panell es queda obert.
        private void CobrarDobleAmbGemes()
        {
            if (_esperantAnunci || CurrencyManager.Instancia == null) return;
            if (!CurrencyManager.Instancia.GastarGemes(gemesPerX2))
            {
                GestorDAudio.Sonar(So.Error);
                if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.ObrirA(SeccioDeBotiga.Gemes);
                return;
            }
            Cobrar(2);
        }

        private void CobrarDoble()
        {
            if (_esperantAnunci || GestorDeBotiga.Instancia == null) return;
            _esperantAnunci = true;
            GestorDeBotiga.Instancia.VeureAnunci(vist =>
            {
                _esperantAnunci = false;
                // El x2 del vídeo, més el que hi sumi la recerca d'anuncis.
                if (vist) Cobrar(2 + Recerca.Suma(TipusDEfecteDeRecerca.AnunciOffline));
                else GestorDAudio.Sonar(So.Error);
            });
        }

        private void Cobrar(double factor)
        {
            if (arrel != null && !arrel.activeSelf) return;
            if (_esperantAnunci) return;

            // On és l'origen, abans d'amagar el panell: un cop apagat ja no és
            // a la pantalla.
            RectTransform origen = origenDeLEsclat != null ? origenDeLEsclat
                                 : textTotal != null ? textTotal.rectTransform : null;
            Vector2 punt = origen != null ? EfecteDeRecompensa.PuntDePantalla(origen) : Vector2.zero;

            AturarLAnimacio();
            if (arrel != null) arrel.SetActive(false);
            if (GameManager.Instancia == null) return;

            double cobrat = GameManager.Instancia.CobrarRecompensaOffline(factor);
            if (cobrat > 0) GestorDAudio.Sonar(So.Recompensa);
            if (cobrat > 0 && origen != null && EfecteDeRecompensa.Instancia != null)
                EfecteDeRecompensa.Instancia.Llancar(TipusDeMoneda.Doblers, punt, cobrat);
        }
    }
}
