using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // Les mides comunes de tota la UI (Disseny/GUIA_UI.md): els canvas es
    // dissenyen a 1920×1080 i segueixen l'alçada (el joc és apaïsat). L'alçada
    // és sempre 1080 unitats; l'amplada canvia amb la pantalla: 1440 a l'iPad
    // (4:3), 1920 a 16:9, ~2340 a l'iPhone (19,5:9). El que és important va
    // dins dels 1440 del mig; el HUD, enganxat a les vores (ZonaSegura).
    public static class MidesDeLaUI
    {
        public static readonly Vector2 Referencia = new Vector2(1920, 1080);
        public const float Match = 1f;

        // L'amplada que es veu a l'iPad (4:3): la zona que sempre hi és.
        public const float AmpladaSegura = 1440f;
        // Un panell, com a molt: cap a l'iPad amb marge.
        public static readonly Vector2 PanellMaxim = new Vector2(1380f, 1020f);

        public static void Configurar(CanvasScaler s)
        {
            if (s == null) return;
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = Referencia;
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            s.matchWidthOrHeight = Match;
        }
    }
}
