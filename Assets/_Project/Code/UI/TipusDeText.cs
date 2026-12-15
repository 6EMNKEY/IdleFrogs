using System;
using TMPro;
using UnityEngine;

namespace IdleFrogs.UI
{
    // Un estil de text: un fitxer que es crea a la finestra Project (botó dret →
    // Create → IdleFrogs → Estil de text) i s'arrossega al component EstilDeText
    // de qualsevol text. En canviar-lo, canvien tots els textos que el fan
    // servir (també a l'editor). Són els mateixos que els estils de text de Figma.
    [CreateAssetMenu(menuName = "IdleFrogs/Estil de text", fileName = "Estil de text", order = 0)]
    public class TipusDeText : ScriptableObject
    {
        [Header("Lletra")]
        public TMP_FontAsset lletra;
        [Tooltip("El material de la lletra (p. ex. el de contorn). Buit: el de la lletra")]
        public Material material;
        public FontStyles estil = FontStyles.Normal;

        [Header("Mida")]
        [Min(1f)] public float mida = 36f;
        [Tooltip("Si no hi cap, es fa més petit fins a la mida mínima")]
        public bool autoajust = true;
        [Min(1f)] public float midaMinima = 20f;

        [Header("Color")]
        public Color color = Color.white;

        [Header("Opcional")]
        [Tooltip("Marca-ho perquè l'alineació també sigui la de l'estil")]
        public bool posarAlineacio;
        public TextAlignmentOptions alineacio = TextAlignmentOptions.Center;
        [Tooltip("Marca-ho perquè els espais entre lletres i entre línies també siguin els de l'estil")]
        public bool posarEspais;
        public float espaiEntreLletres;
        public float espaiEntreLinies;

        // En canviar-lo (a l'editor), els textos que el fan servir es tornen a pintar.
        public static event Action<TipusDeText> EnCanvi;

        private void OnValidate() => EnCanvi?.Invoke(this);
    }
}
