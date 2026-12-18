using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La pantalla de càrrega (escena "Carrega", la primera del build). Mentre la
    // barra avança i van sortint consells, es prepara la partida:
    //  1. L'avís de privacitat (si no s'ha acceptat, s'espera).
    //  2. Connectar amb el servidor (sense connexió es juga igual).
    //  3. La versió mínima (taula configuracio): si el joc és més vell, s'ha d'actualitzar.
    //  4. L'hora del servidor (antitrampes: el rellotge del mòbil no mana).
    //  5. La partida: la del núvol, si és més nova o si un altre dispositiu l'ha jugada.
    //  6. Els esdeveniments (preparat per quan n'hi hagi).
    //  7. L'escena del país.
    // IdleFrogs → Càrrega → Crear l'escena de càrrega la fa.
    public class PantallaDeCarrega : MonoBehaviour
    {
        [Header("Barra")]
        [Tooltip("La part plena de la barra (Image Filled, horitzontal)")]
        [SerializeField] private Image barra;
        [Tooltip("Com de pressa segueix la barra el progrés real")]
        [Min(0.1f)] [SerializeField] private float velocitatDeLaBarra = 2.5f;
        [SerializeField] private TMP_Text textEstat;
        [SerializeField] private TMP_Text textPercentatge;

        [Header("Consells")]
        [SerializeField] private TMP_Text textConsell;
        [Tooltip("Claus carrega.consell.0 ... carrega.consell.N-1")]
        [Min(0)] [SerializeField] private int nombreDeConsells = 8;
        [Min(0.5f)] [SerializeField] private float segonsPerConsell = 3.5f;

        [Header("Actualitzar")]
        [Tooltip("Surt si la versió del joc és més vella que la mínima")]
        [SerializeField] private GameObject panellDActualitzar;
        [SerializeField] private Button botoActualitzar;
        [SerializeField] private TMP_Text textVersio;

        [Header("Temps")]
        [Tooltip("Com a molt, segons esperant el servidor (després, sense connexió)")]
        [Min(1f)] [SerializeField] private float segonsMaximsDeConnexio = 8f;
        [Tooltip("Com a mínim, segons a la pantalla (que es puguin llegir els consells)")]
        [Min(0f)] [SerializeField] private float segonsMinims = 1.5f;

        private const string ClauDeLaBotiga = "url_ios", ClauDeLaBotigaAndroid = "url_android";
        // Una partida del núvol que no és més nova que la d'aquí per més d'això, no mana.
        private const double MargeDeSegons = 5.0;

        private float _progres, _mostrat;
        private int _consell = -1;
        private float _properConsell;
        private string _urlDeLaBotiga;

        private void Start()
        {
            if (panellDActualitzar != null) panellDActualitzar.SetActive(false);
            if (botoActualitzar != null) botoActualitzar.onClick.AddListener(ObrirLaBotiga);
            if (textVersio != null) textVersio.text = "v" + Application.version;
            if (nombreDeConsells > 0) _consell = UnityEngine.Random.Range(0, nombreDeConsells);
            SeguentConsell();
            StartCoroutine(Carregar());
        }

        private void Update()
        {
            _mostrat = Mathf.MoveTowards(_mostrat, _progres, Time.unscaledDeltaTime * velocitatDeLaBarra * Mathf.Max(0.1f, _progres - _mostrat + 0.1f));
            if (barra != null) barra.fillAmount = _mostrat;
            if (textPercentatge != null) textPercentatge.text = Mathf.RoundToInt(_mostrat * 100f) + "%";
            if (nombreDeConsells > 1 && Time.unscaledTime >= _properConsell) SeguentConsell();
        }

        private void SeguentConsell()
        {
            _properConsell = Time.unscaledTime + segonsPerConsell;
            if (textConsell == null || nombreDeConsells <= 0) return;
            _consell = (_consell + 1) % nombreDeConsells;
            textConsell.text = Textos.T("carrega.consell." + _consell);
        }

        private void Pas(string clau, float progres)
        {
            if (textEstat != null) textEstat.text = Textos.T(clau);
            _progres = Mathf.Max(_progres, progres);
        }

        private IEnumerator Carregar()
        {
            float inici = Time.unscaledTime;

            // 1. Privacitat: l'avís (UIGlobal) surt a sobre; fins que no s'accepta, no es connecta.
            Pas("carrega.privacitat", 0.05f);
            while (!Privacitat.Acceptada) yield return null;

            // 2. El servidor (la sessió i reclamar aquest dispositiu les fa el client en arrencar).
            Pas("carrega.connectant", 0.15f);
            ClientDelServidor c = ClientDelServidor.Instancia;
            float limit = Time.unscaledTime + segonsMaximsDeConnexio;
            while (c != null && !c.Preparat && Time.unscaledTime < limit) yield return null;
            bool enLinia = c != null && c.Preparat && c.TeSessio;

            // 3. La versió mínima.
            Pas("carrega.versio", 0.3f);
            if (enLinia)
            {
                Dictionary<string, string> config = null;
                yield return c.LlegirConfiguracio(v => config = v);
                if (config != null && EsMesVella(Application.version, config.TryGetValue("versio_minima", out string minima) ? minima : null))
                {
                    _urlDeLaBotiga = config.TryGetValue(Application.platform == RuntimePlatform.Android ? ClauDeLaBotigaAndroid : ClauDeLaBotiga, out string u) ? u : null;
                    Analitica.Registrar("versio_vella", ("versio", Application.version), ("minima", minima));
                    if (textEstat != null) textEstat.text = Textos.T("carrega.actualitza");
                    if (panellDActualitzar != null) panellDActualitzar.SetActive(true);
                    yield break; // No es pot jugar amb aquesta versió.
                }
            }

            // 4. L'hora: amb connexió ja és la del servidor (cada resposta la porta).
            Pas("carrega.hora", 0.45f);
            if (!Rellotge.Sincronitzat) Debug.Log("Càrrega: sense l'hora del servidor; es fa servir l'última diferència coneguda");
            GameManager gm = GameManager.Instancia;
            DateTime local = gm != null ? gm.MomentDeLaPartidaLocal : DateTime.MinValue;
            // Desada "en el futur": el rellotge del mòbil anava avançat.
            if (local != DateTime.MinValue && (local - Rellotge.Ara).TotalMinutes > 2)
                Analitica.Registrar("rellotge_avancat", ("minuts", ((int)(local - Rellotge.Ara).TotalMinutes).ToString()));

            // 5. La partida.
            Pas("carrega.partida", 0.6f);
            string delNuvol = null;
            if (enLinia && !c.DecisioPendent && !c.Expulsat)
            {
                string dades = null;
                DateTime quan = DateTime.MinValue;
                yield return c.PartidaDelNuvol((d, q) => { dades = d; quan = q; });
                bool preferirElNuvol = PlayerPrefs.GetInt(ClientDelServidor.ClauDePreferirElNuvol, 0) == 1;
                if (!string.IsNullOrEmpty(dades) && (preferirElNuvol || (quan - local).TotalSeconds > MargeDeSegons))
                    delNuvol = dades;
                PlayerPrefs.DeleteKey(ClientDelServidor.ClauDePreferirElNuvol);
            }
            if (gm != null) gm.AcabarLaCarrega(delNuvol);

            // 6. Els esdeveniments: quan n'hi hagi, es baixen aquí.
            Pas("carrega.esdeveniments", 0.7f);
            yield return null;

            // 7. L'escena del país.
            Pas("carrega.mon", 0.75f);
            while (Time.unscaledTime - inici < segonsMinims) yield return null;
            string escena = gm != null ? gm.NomDeLEscenaDelPais : "MainScene";
            AsyncOperation op = SceneManager.LoadSceneAsync(escena);
            if (op == null) { SceneManager.LoadScene(escena); yield break; }
            op.allowSceneActivation = false;
            while (op.progress < 0.9f)
            {
                _progres = Mathf.Max(_progres, 0.75f + op.progress / 0.9f * 0.25f);
                yield return null;
            }
            _progres = 1f;
            while (_mostrat < 0.99f) yield return null;
            op.allowSceneActivation = true;
        }

        // "1.2" < "1.3"? Sense mínima, o mal escrita, no bloqueja.
        public static bool EsMesVella(string versio, string minima)
        {
            if (string.IsNullOrWhiteSpace(minima)) return false;
            if (!Version.TryParse(Normalitzar(versio), out Version v) || !Version.TryParse(Normalitzar(minima), out Version m)) return false;
            return v < m;
        }

        private static string Normalitzar(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return "0.0";
            v = v.Trim();
            return v.Contains(".") ? v : v + ".0";
        }

        private void ObrirLaBotiga()
        {
            GestorDAudio.Sonar(So.Toc);
            if (!string.IsNullOrEmpty(_urlDeLaBotiga)) Application.OpenURL(_urlDeLaBotiga);
        }
    }
}
