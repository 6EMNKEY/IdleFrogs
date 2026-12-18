using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // "La teva partida s'ha obert en un altre dispositiu": només un dispositiu per
    // compte (guanya el darrer). Aquí ja no es desa al núvol; tapa el joc fins que
    // es toca "Jugar aquí", que se'n torna a quedar la partida (la del núvol).
    // Es crea sol en joc, per sobre de tota la UI, com l'AvisBreu.
    public class AvisDAltreDispositiu : MonoBehaviour
    {
        private static AvisDAltreDispositiu _instancia;
        private Button _boto;
        private TMP_Text _textBoto;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Escoltar()
        {
            ClientDelServidor.EnExpulsat -= Mostrar;
            ClientDelServidor.EnExpulsat += Mostrar;
        }

        public static void Mostrar()
        {
            if (_instancia == null) Crear();
            _instancia._boto.interactable = true;
            _instancia._textBoto.text = Textos.T("compte.jugar_aqui");
            _instancia.gameObject.SetActive(true);
            Time.timeScale = 0f;
        }

        private void JugarAqui()
        {
            ClientDelServidor c = ClientDelServidor.Instancia;
            if (c == null) return;
            GestorDAudio.Sonar(So.Toc);
            _boto.interactable = false;
            _textBoto.text = Textos.T("compte.recuperant");
            c.RecuperarAqui(ok =>
            {
                if (this == null) return;
                if (!ok)
                {
                    _boto.interactable = true;
                    _textBoto.text = Textos.T("compte.jugar_aqui");
                    AvisBreu.Mostrar(Textos.T("compte.error"));
                    return;
                }
                Time.timeScale = 1f;
                gameObject.SetActive(false);
            });
        }

        private static void Crear()
        {
            var go = new GameObject("AvisDAltreDispositiu", typeof(RectTransform));
            DontDestroyOnLoad(go);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = OrdresDeCanvas.AltreDispositiu;
            MidesDeLaUI.Configurar(go.AddComponent<CanvasScaler>());
            go.AddComponent<GraphicRaycaster>();
            TMP_Text qualsevol = FindFirstObjectByType<TMP_Text>(FindObjectsInactive.Include);
            TMP_FontAsset lletra = qualsevol != null ? qualsevol.font : null;

            // Fons fosc que no deixa tocar res de sota.
            Image fons = Imatge("Fons", go.transform, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.8f));
            fons.raycastTarget = true;

            Image caixa = Imatge("Caixa", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Color(0.93f, 0.81f, 0.6f));
            caixa.rectTransform.sizeDelta = new Vector2(1000f, 600f);
            Text("Titol", caixa.transform, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.92f), Textos.T("compte.expulsat_titol"), 60, lletra);
            Text("Text", caixa.transform, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.7f), Textos.T("compte.expulsat_text"), 40, lletra);

            Image boto = Imatge("BotoJugarAqui", caixa.transform, new Vector2(0.3f, 0.08f), new Vector2(0.7f, 0.28f), new Color(0.3f, 0.7f, 0.25f));
            boto.raycastTarget = true;
            var b = boto.gameObject.AddComponent<Button>();
            TMP_Text tb = Text("Text", boto.transform, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f), Textos.T("compte.jugar_aqui"), 44, lletra);
            tb.color = Color.white;

            _instancia = go.AddComponent<AvisDAltreDispositiu>();
            _instancia._boto = b;
            _instancia._textBoto = tb;
            b.onClick.AddListener(_instancia.JugarAqui);
        }

        private static Image Imatge(string nom, Transform pare, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(nom, typeof(RectTransform), typeof(Image));
            var r = (RectTransform)go.transform;
            r.SetParent(pare, false);
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = r.offsetMax = Vector2.zero;
            var i = go.GetComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        private static TMP_Text Text(string nom, Transform pare, Vector2 min, Vector2 max, string text, float mida, TMP_FontAsset lletra)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(pare, false);
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = r.offsetMax = Vector2.zero;
            var t = go.AddComponent<TextMeshProUGUI>();
            if (lletra != null) t.font = lletra;
            t.text = text;
            t.color = new Color(0.33f, 0.05f, 0.05f);
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = true;
            t.fontSizeMin = 18;
            t.fontSizeMax = mida;
            t.raycastTarget = false;
            return t;
        }

        private void OnDestroy()
        {
            if (_instancia == this) _instancia = null;
        }
    }
}
