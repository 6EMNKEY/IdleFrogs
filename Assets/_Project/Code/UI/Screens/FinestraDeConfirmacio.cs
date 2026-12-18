using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La finestra de "N'estàs segur?" de tot el joc. N'hi ha una sola, per
    // sobre de tots els panells; qui la necessita la crida amb el títol (només
    // l'acció: "Vendre"), l'explicació (la frase sencera: "Vendre X per 50K")
    // i el que s'ha de fer si s'accepta:
    //
    //     FinestraDeConfirmacio.Preguntar(Textos.T("conf.vendre.titol"),
    //         Textos.F("conf.vendre.text", nom, preu), () => Vendre(e), perillosa: true);
    //
    // Cancel·lar, la X i tocar el fons no fan mai l'acció. Només hi ha una
    // pregunta alhora: si n'arriba una altra amb aquesta oberta, la primera
    // compta com a cancel·lada.
    //
    // Amb icones ("et falta això"), surten en fila al mig, sota l'explicació:
    // la fila es fa sola la primera vegada, dins del lloc del text.
    public struct IconaDeConfirmacio
    {
        public Sprite sprite;
        public Color color;
        public string text;
        public string id;   // opcional: una cosa de la cuina (mantenir-la premuda diu què és)
        public IconaDeConfirmacio(Sprite sprite, Color color, string text, string id = null)
        { this.sprite = sprite; this.color = color; this.text = text; this.id = id; }
    }

    // El que canvia mentre la finestra és oberta (el temps que falta i el
    // preu): el text del botó d'acceptar i el de cada icona. null = es queda.
    public class EstatDeConfirmacio
    {
        public string textAcceptar;
        public string[] textosDeLesIcones;
    }

    public class FinestraDeConfirmacio : MonoBehaviour
    {
        public static FinestraDeConfirmacio Instancia { get; private set; }

        public bool EstaOberta => arrel != null && arrel.activeSelf;

        [Header("Arrel (el que s'amaga i es mostra)")]
        [Tooltip("Amb un fons a pantalla completa amb Raycast Target, perquè no passi cap toc a sota")]
        [SerializeField] private GameObject arrel;

        [Header("Textos")]
        [SerializeField] private TMP_Text textTitol;
        [SerializeField] private TMP_Text textExplicacio;

        [Header("Botons")]
        [SerializeField] private Button botoAcceptar;
        [Tooltip("Opcional: el text del botó d'acceptar. Buit: el primer TMP de dins del botó")]
        [SerializeField] private TMP_Text textAcceptar;
        [SerializeField] private Button botoCancellar;
        [Tooltip("Opcional: el text del botó de cancel·lar. Buit: el primer TMP de dins del botó")]
        [SerializeField] private TMP_Text textCancellar;
        [Tooltip("Opcional: el tercer botó, \"Veure anunci\". Només surt quan la pregunta en porta " +
                 "(\"Et falten X\" amb pocs minuts d'ingressos). Buit: no s'ofereix mai")]
        [SerializeField] private Button botoAnunci;
        [Tooltip("Opcional: el text del botó de l'anunci. Buit: el primer TMP de dins del botó")]
        [SerializeField] private TMP_Text textAnunci;
        [Tooltip("Opcional: la X de la cantonada. Cancel·la")]
        [SerializeField] private Button botoTancar;
        [Tooltip("Opcional: un Button al fons fosc. Tocar fora de la finestra cancel·la")]
        [SerializeField] private Button botoDelFons;

        [Header("Acció perillosa (vendre, reiniciar...)")]
        [Tooltip("El color del botó d'acceptar quan el que fa no té volta enrere")]
        [SerializeField] private Color colorPerillos = new Color(0.85f, 0.25f, 0.2f, 1f);

        private Action _siAccepta;
        private Action _siCancella;
        // La creu i tocar fora: si hi és, fan això (no el mateix que "No").
        private Action _siTanca;
        private Action _siAnunci;
        private Color _colorNormal = Color.white;

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            Instancia = this;

            if (textAcceptar == null && botoAcceptar != null) textAcceptar = botoAcceptar.GetComponentInChildren<TMP_Text>(true);
            if (textCancellar == null && botoCancellar != null) textCancellar = botoCancellar.GetComponentInChildren<TMP_Text>(true);
            if (textAnunci == null && botoAnunci != null) textAnunci = botoAnunci.GetComponentInChildren<TMP_Text>(true);
            if (botoAcceptar != null && botoAcceptar.image != null) _colorNormal = botoAcceptar.image.color;

            if (botoAcceptar != null) botoAcceptar.onClick.AddListener(Acceptar);
            if (botoCancellar != null) botoCancellar.onClick.AddListener(Cancellar);
            if (botoAnunci != null) botoAnunci.onClick.AddListener(VeureAnunci);
            if (botoTancar != null) botoTancar.onClick.AddListener(TancarSenseTriar);
            if (botoDelFons != null) botoDelFons.onClick.AddListener(TancarSenseTriar);

            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        // Si la finestra té el botó de l'anunci (si no, no cal oferir-lo).
        public static bool PotOferirAnunci => Instancia != null && Instancia.botoAnunci != null;

        // textAcceptar / textCancellar buits: "Accept" i "Cancel" de l'idioma.
        // siAnunci: si n'hi ha, surt el botó de l'anunci, que fa això en tocar-lo.
        public static void Preguntar(string titol, string explicacio, Action siAccepta,
                                     Action siCancella = null, string textAcceptar = null,
                                     string textCancellar = null, bool perillosa = false,
                                     Action siAnunci = null, string textAnunci = null,
                                     IList<IconaDeConfirmacio> icones = null,
                                     Func<EstatDeConfirmacio> refresc = null,
                                     Action siTanca = null)
        {
            if (Instancia == null)
            {
                // Sense finestra a l'escena el joc no s'ha d'encallar: el que
                // es pot desfer es fa directament. El que no (vendre,
                // reiniciar) no es fa mai sense preguntar.
                if (perillosa)
                {
                    Debug.LogError($"FinestraDeConfirmacio: no n'hi ha cap a l'escena; no es fa \"{titol}\"");
                    siCancella?.Invoke();
                    return;
                }
                Debug.LogWarning($"FinestraDeConfirmacio: no n'hi ha cap a l'escena; s'accepta sense preguntar ({titol})");
                siAccepta?.Invoke();
                return;
            }
            Instancia.Obrir(titol, explicacio, siAccepta, siCancella, textAcceptar, textCancellar, perillosa,
                            siAnunci, textAnunci, icones);
            // refresc: es crida cada mig segon; si torna null, ja no té sentit
            // (la caça s'ha acabat sola) i es tanca com si es cancel·lés.
            Instancia._refresc = refresc;
            Instancia._properRefresc = 0f;
            Instancia._siTanca = siTanca;
        }

        private Func<EstatDeConfirmacio> _refresc;
        private float _properRefresc;

        private void Update()
        {
            if (_refresc == null || !EstaOberta || Time.unscaledTime < _properRefresc) return;
            _properRefresc = Time.unscaledTime + 0.5f;
            EstatDeConfirmacio e = _refresc();
            if (e == null) { Cancellar(); return; }
            if (e.textAcceptar != null && textAcceptar != null) textAcceptar.text = e.textAcceptar;
            if (e.textosDeLesIcones == null) return;
            for (int i = 0; i < e.textosDeLesIcones.Length && i < _celles.Count; i++)
                if (e.textosDeLesIcones[i] != null) _celles[i].text.text = e.textosDeLesIcones[i];
        }

        private void Obrir(string titol, string explicacio, Action siAccepta, Action siCancella,
                           string acceptar, string cancellar, bool perillosa, Action siAnunci, string anunci,
                           IList<IconaDeConfirmacio> icones)
        {
            // La que hi havia queda cancel·lada.
            if (EstaOberta) Cancellar();
            MostrarIcones(icones);

            _siAccepta = siAccepta;
            _siCancella = siCancella;
            _siAnunci = siAnunci;

            if (botoAnunci != null) botoAnunci.gameObject.SetActive(siAnunci != null);
            if (textAnunci != null) textAnunci.text = string.IsNullOrEmpty(anunci) ? Textos.T("botiga.anunci") : anunci;

            if (textTitol != null) textTitol.text = titol ?? string.Empty;
            if (textExplicacio != null) textExplicacio.text = explicacio ?? string.Empty;
            if (textAcceptar != null) textAcceptar.text = string.IsNullOrEmpty(acceptar) ? Textos.T("ui.acceptar") : acceptar;
            if (textCancellar != null) textCancellar.text = string.IsNullOrEmpty(cancellar) ? Textos.T("ui.cancellar") : cancellar;
            if (botoAcceptar != null && botoAcceptar.image != null)
                botoAcceptar.image.color = perillosa ? colorPerillos : _colorNormal;

            if (arrel != null)
            {
                GestorDAudio.Sonar(So.Obrir);
                arrel.SetActive(true);
                // Damunt de tot el que hi hagi al mateix Canvas.
                arrel.transform.SetAsLastSibling();
            }
        }

        // Es buida abans de cridar: si l'acció obre una altra pregunta, no
        // l'esborrem en tancar aquesta.
        private void Acceptar()
        {
            GestorDAudio.Sonar(So.Acceptar);
            Action accio = _siAccepta;
            Tancar();
            accio?.Invoke();
        }

        private void VeureAnunci()
        {
            GestorDAudio.Sonar(So.Acceptar);
            Action accio = _siAnunci;
            Tancar();
            accio?.Invoke();
        }

        // La creu o tocar fora: sense triar (si la pregunta en té un, el seu "tancar"; si no, com "No").
        private void TancarSenseTriar()
        {
            if (_siTanca == null) { Cancellar(); return; }
            GestorDAudio.Sonar(So.Cancellar);
            Action accio = _siTanca;
            Tancar();
            accio?.Invoke();
        }

        private void Cancellar()
        {
            GestorDAudio.Sonar(So.Cancellar);
            Action accio = _siCancella;
            Tancar();
            accio?.Invoke();
        }

        // ---------------------------------------------------------------
        // Les icones: ocupen la part de baix del lloc de l'explicació
        // ---------------------------------------------------------------

        private RectTransform _icones;
        private readonly List<(Image icona, TMP_Text text)> _celles = new List<(Image, TMP_Text)>();
        // El lloc original del text (amb qualsevol ancoratge): amb icones, el
        // text es queda la part de dalt i les icones, la de baix.
        private Vector2 _offsetMin, _offsetMax;
        private float _alcada;
        private bool _textGuardat;

        private const float PartDelText = 0.4f;   // amb icones, el text es queda la part de dalt

        private void MostrarIcones(IList<IconaDeConfirmacio> icones)
        {
            if (textExplicacio == null) return;
            RectTransform text = textExplicacio.rectTransform;
            if (!_textGuardat)
            {
                _offsetMin = text.offsetMin;
                _offsetMax = text.offsetMax;
                _alcada = text.rect.height;
                _textGuardat = true;
            }
            bool hi = icones != null && icones.Count > 0;
            float tall = _alcada * (1f - PartDelText);
            text.offsetMin = hi ? new Vector2(_offsetMin.x, _offsetMin.y + tall) : _offsetMin;
            text.offsetMax = _offsetMax;
            if (!hi)
            {
                if (_icones != null) _icones.gameObject.SetActive(false);
                return;
            }

            if (_icones == null)
            {
                var go = new GameObject("Icones", typeof(RectTransform));
                _icones = (RectTransform)go.transform;
                _icones.SetParent(text.parent, false);
                var fila = go.AddComponent<HorizontalLayoutGroup>();
                fila.childAlignment = TextAnchor.MiddleCenter;
                fila.spacing = 30;
                fila.childControlWidth = fila.childControlHeight = false;
                fila.childForceExpandWidth = fila.childForceExpandHeight = false;
            }
            _icones.anchorMin = text.anchorMin;
            _icones.anchorMax = text.anchorMax;
            _icones.pivot = text.pivot;
            _icones.offsetMin = _offsetMin;
            _icones.offsetMax = new Vector2(_offsetMax.x, _offsetMin.y + tall);
            _icones.gameObject.SetActive(true);
            // Que les icones hi càpiguen d'alçada.
            float mida = Mathf.Clamp(tall, 80f, 190f);
            foreach (var c in _celles) ((RectTransform)c.icona.transform.parent).sizeDelta = new Vector2(mida * 0.8f, mida);

            while (_celles.Count < icones.Count)
            {
                _celles.Add(NovaCella());
                ((RectTransform)_celles[_celles.Count - 1].icona.transform.parent).sizeDelta = new Vector2(Mathf.Clamp(tall, 80f, 190f) * 0.8f, Mathf.Clamp(tall, 80f, 190f));
            }
            for (int i = 0; i < _celles.Count; i++)
            {
                bool cal = i < icones.Count;
                _celles[i].icona.transform.parent.gameObject.SetActive(cal);
                if (!cal) continue;
                _celles[i].icona.sprite = icones[i].sprite;
                _celles[i].icona.color = icones[i].sprite != null ? Color.white : icones[i].color;
                _celles[i].text.text = icones[i].text ?? string.Empty;
                _celles[i].icona.raycastTarget = !string.IsNullOrEmpty(icones[i].id);
                InfoDObjecte.Posar(_celles[i].icona.gameObject, icones[i].id);
            }
        }

        // Una icona amb el seu text a la cantonada de baix a la dreta ("x2").
        private (Image, TMP_Text) NovaCella()
        {
            var cel = new GameObject("Icona", typeof(RectTransform));
            var rt = (RectTransform)cel.transform;
            rt.SetParent(_icones, false);
            rt.sizeDelta = new Vector2(150, 190);

            var ic = new GameObject("Dibuix", typeof(RectTransform));
            var irt = (RectTransform)ic.transform;
            irt.SetParent(rt, false);
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = irt.offsetMax = Vector2.zero;
            var img = ic.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;

            var tx = new GameObject("Text", typeof(RectTransform));
            var trt = (RectTransform)tx.transform;
            trt.SetParent(rt, false);
            trt.anchorMin = new Vector2(0.2f, -0.08f);
            trt.anchorMax = new Vector2(1.15f, 0.34f);
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            var t = tx.AddComponent<TextMeshProUGUI>();
            t.font = textExplicacio.font;
            t.enableAutoSizing = true;
            t.fontSizeMin = 16;
            t.fontSizeMax = 40;
            t.fontStyle = FontStyles.Bold;
            t.color = Color.white;
            // La vora negra, amb un material propi: la cel·la es crea amb la
            // finestra amagada i el text encara no té material (outlineWidth peta).
            Material vora = MaterialAmbVora();
            if (vora != null) t.fontSharedMaterial = vora;
            t.alignment = TextAlignmentOptions.BottomRight;
            t.raycastTarget = false;
            return (img, t);
        }

        private Material _materialAmbVora;

        private Material MaterialAmbVora()
        {
            if (_materialAmbVora != null) return _materialAmbVora;
            Material base_ = textExplicacio != null ? textExplicacio.fontSharedMaterial : null;
            if (base_ == null && textExplicacio != null && textExplicacio.font != null) base_ = textExplicacio.font.material;
            if (base_ == null) return null;
            _materialAmbVora = new Material(base_) { name = base_.name + " (vora)" };
            _materialAmbVora.EnableKeyword(ShaderUtilities.Keyword_Outline);
            _materialAmbVora.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
            _materialAmbVora.SetColor(ShaderUtilities.ID_OutlineColor, Color.black);
            return _materialAmbVora;
        }

        private void Tancar()
        {
            _refresc = null;
            _siAccepta = null;
            _siCancella = null;
            _siAnunci = null;
            _siTanca = null;
            if (arrel != null) arrel.SetActive(false);
        }
    }
}
