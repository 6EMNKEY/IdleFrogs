using System;
using TMPro;
using UnityEngine;

namespace IdleFrogs.UI
{
    // Els papers dels textos de la UI (Disseny/GUIA_UI.md): són els mateixos
    // estils de text que a Figma.
    public enum RolDeText { Titol, Subtitol, Cos, Petit, Boto, Xifra }

    [Serializable]
    public class EstilDeTextUI
    {
        public TMP_FontAsset lletra;
        [Tooltip("El material de la lletra (p. ex. el de contorn). Buit: el de la lletra")]
        public Material material;
        [Min(1f)] public float mida = 36f;
        public Color color = Color.white;
        public FontStyles estil = FontStyles.Normal;
        [Tooltip("Si no hi cap, es fa més petit fins a la mida mínima")]
        public bool autoajust;
        [Min(1f)] public float midaMinima = 18f;
    }

    // Els "tokens" de la UI en un sol lloc (Resources/EstilUI): la paleta i les
    // mides de panell. Els estils de text són fitxers a part (TipusDeText).
    [CreateAssetMenu(menuName = "IdleFrogs/Estil de la UI", fileName = "EstilUI")]
    public class EstilDeLaUI : ScriptableObject
    {
        // Els estils de text d'abans (6 papers fixos). Ara cada estil és un fitxer
        // (TipusDeText): IdleFrogs → UI → 7 els hi passa. Aquests ja no s'apliquen.
        [Header("Estils de text (antics: ara són fitxers d'estil)")]
        public EstilDeTextUI titol = new EstilDeTextUI { mida = 68f };
        public EstilDeTextUI subtitol = new EstilDeTextUI { mida = 46f };
        public EstilDeTextUI cos = new EstilDeTextUI { mida = 36f };
        public EstilDeTextUI petit = new EstilDeTextUI { mida = 28f };
        public EstilDeTextUI boto = new EstilDeTextUI { mida = 46f };
        public EstilDeTextUI xifra = new EstilDeTextUI { mida = 100f };

        [Header("Paleta")]
        public Color pergami = new Color(0.93f, 0.81f, 0.6f);
        public Color panell = new Color(0.84f, 0.73f, 0.65f);
        public Color vora = new Color(0.33f, 0.05f, 0.05f);
        public Color textFosc = new Color(0.37f, 0.26f, 0.19f);
        public Color textClar = Color.white;
        public Color verd = new Color(0.3f, 0.7f, 0.25f);
        public Color vermell = new Color(0.85f, 0.2f, 0.2f);
        public Color taronja = new Color(0.95f, 0.55f, 0.15f);
        public Color blau = new Color(0.25f, 0.5f, 0.85f);

        [Header("Panells (unitats del Canvas, 1920×1080)")]
        public Vector2 panellGran = new Vector2(1380f, 1000f);
        public Vector2 panellMitja = new Vector2(1000f, 820f);
        public Vector2 panellPetit = new Vector2(760f, 620f);
        [Min(0f)] public float marge = 24f;
        [Min(0f)] public float margeGran = 40f;

        // En canviar l'asset (a l'editor), els textos es tornen a pintar.
        public static event Action EnCanvi;

        private static EstilDeLaUI _actual;
        public static EstilDeLaUI Actual => _actual != null ? _actual : (_actual = Resources.Load<EstilDeLaUI>("EstilUI"));

        public EstilDeTextUI De(RolDeText r)
        {
            switch (r)
            {
                case RolDeText.Titol: return titol;
                case RolDeText.Subtitol: return subtitol;
                case RolDeText.Petit: return petit;
                case RolDeText.Boto: return boto;
                case RolDeText.Xifra: return xifra;
                default: return cos;
            }
        }

        private void OnValidate() => EnCanvi?.Invoke();
    }
}
