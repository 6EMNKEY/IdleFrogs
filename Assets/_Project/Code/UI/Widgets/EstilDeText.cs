using TMPro;
using UnityEngine;

namespace IdleFrogs.UI
{
    // El paper d'un text (títol, subtítol, cos...): en pren la lletra, la mida
    // i el color de Resources/EstilUI. Canviar l'estil allà els canvia tots,
    // també a l'editor. El text en si no el toca (TextLocalitzat i el codi el
    // segueixen posant).
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public class EstilDeText : MonoBehaviour
    {
        [SerializeField] private RolDeText rol = RolDeText.Cos;
        // Desmarcat per defecte: en afegir el component (que s'aplica a l'acte) no
        // ha de canviar el color que ja té el text.
        [Tooltip("Marca-ho perquè el color també sigui el de l'estil (si no, es queda el que té el text)")]
        [SerializeField] private bool posarColor;
        [Tooltip("Desmarca-ho per a una mida pròpia (fora de l'escala)")]
        [SerializeField] private bool posarMida = true;

        public RolDeText Rol => rol;

        private void OnEnable()
        {
            EstilDeLaUI.EnCanvi += Aplicar;
            Aplicar();
        }

        private void OnDisable() => EstilDeLaUI.EnCanvi -= Aplicar;

#if UNITY_EDITOR
        private void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this != null) Aplicar(); };
#endif

        public void Aplicar()
        {
            EstilDeLaUI estil = EstilDeLaUI.Actual;
            var t = GetComponent<TMP_Text>();
            if (estil == null || t == null) return;
            EstilDeTextUI e = estil.De(rol);
            bool canvi = false;
            if (e.lletra != null && t.font != e.lletra) { t.font = e.lletra; canvi = true; }
            if (e.material != null && t.fontSharedMaterial != e.material) { t.fontSharedMaterial = e.material; canvi = true; }
            if (posarMida)
            {
                if (t.enableAutoSizing != e.autoajust) { t.enableAutoSizing = e.autoajust; canvi = true; }
                if (e.autoajust)
                {
                    float minim = Mathf.Min(e.midaMinima, e.mida);
                    if (!Mathf.Approximately(t.fontSizeMax, e.mida)) { t.fontSizeMax = e.mida; canvi = true; }
                    if (!Mathf.Approximately(t.fontSizeMin, minim)) { t.fontSizeMin = minim; canvi = true; }
                }
                if (!Mathf.Approximately(t.fontSize, e.mida)) { t.fontSize = e.mida; canvi = true; }
            }
            if (posarColor && t.color != e.color) { t.color = e.color; canvi = true; }
            if (t.fontStyle != e.estil) { t.fontStyle = e.estil; canvi = true; }
#if UNITY_EDITOR
            if (canvi && !Application.isPlaying) UnityEditor.EditorUtility.SetDirty(t);
#endif
        }

        // Per al menú que els assigna: sense tocar el color (el que tenen es queda).
        public void Configurar(RolDeText r, bool color)
        {
            rol = r;
            posarColor = color;
        }
    }
}
