using TMPro;
using UnityEngine;

namespace IdleFrogs.UI
{
    // L'estil d'un text: arrossega-hi un fitxer d'estil (TipusDeText: Create →
    // IdleFrogs → Estil de text) i el text n'agafa la lletra, la mida, el color...
    // En canviar el fitxer, canvien tots els que el fan servir, també a l'editor.
    // El text en si no el toca (TextLocalitzat i el codi el segueixen posant).
    // Sense fitxer no fa res.
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public class EstilDeText : MonoBehaviour
    {
        [Tooltip("El fitxer d'estil (Create → IdleFrogs → Estil de text)")]
        [SerializeField] private TipusDeText estil;
        [Tooltip("Desmarca-ho si el color el posa el codi (p. ex. vermell quan no arriba) o el vols propi")]
        [SerializeField] private bool posarColor = true;
        [Tooltip("Desmarca-ho per a una mida pròpia (fora de l'estil)")]
        [SerializeField] private bool posarMida = true;
        // D'abans dels fitxers d'estil (els 6 papers fixos): només per passar-los a fitxers.
        [HideInInspector] [SerializeField] private RolDeText rol = RolDeText.Cos;

        public TipusDeText Estil => estil;
        public RolDeText Rol => rol;

        private void OnEnable()
        {
            TipusDeText.EnCanvi += EnCanviarUnEstil;
            Aplicar();
        }

        private void OnDisable() => TipusDeText.EnCanvi -= EnCanviarUnEstil;

        private void EnCanviarUnEstil(TipusDeText canviat)
        {
            if (canviat == estil) Aplicar();
        }

#if UNITY_EDITOR
        private void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null) Aplicar(); };
#endif

        public void Aplicar()
        {
            var t = GetComponent<TMP_Text>();
            if (estil == null || t == null) return;
            bool canvi = false;
            if (estil.lletra != null && t.font != estil.lletra) { t.font = estil.lletra; canvi = true; }
            if (estil.material != null && t.fontSharedMaterial != estil.material) { t.fontSharedMaterial = estil.material; canvi = true; }
            if (posarMida)
            {
                if (t.enableAutoSizing != estil.autoajust) { t.enableAutoSizing = estil.autoajust; canvi = true; }
                if (estil.autoajust)
                {
                    float minim = Mathf.Min(estil.midaMinima, estil.mida);
                    if (!Mathf.Approximately(t.fontSizeMax, estil.mida)) { t.fontSizeMax = estil.mida; canvi = true; }
                    if (!Mathf.Approximately(t.fontSizeMin, minim)) { t.fontSizeMin = minim; canvi = true; }
                }
                if (!Mathf.Approximately(t.fontSize, estil.mida)) { t.fontSize = estil.mida; canvi = true; }
            }
            if (posarColor && t.color != estil.color) { t.color = estil.color; canvi = true; }
            if (t.fontStyle != estil.estil) { t.fontStyle = estil.estil; canvi = true; }
            if (estil.posarAlineacio && t.alignment != estil.alineacio) { t.alignment = estil.alineacio; canvi = true; }
            if (estil.posarEspais)
            {
                if (!Mathf.Approximately(t.characterSpacing, estil.espaiEntreLletres)) { t.characterSpacing = estil.espaiEntreLletres; canvi = true; }
                if (!Mathf.Approximately(t.lineSpacing, estil.espaiEntreLinies)) { t.lineSpacing = estil.espaiEntreLinies; canvi = true; }
            }
#if UNITY_EDITOR
            if (canvi && !Application.isPlaying) UnityEditor.EditorUtility.SetDirty(t);
#endif
        }

        // Per als menús que els assignen.
        public void Configurar(TipusDeText e, bool color)
        {
            estil = e;
            posarColor = color;
        }
    }
}
