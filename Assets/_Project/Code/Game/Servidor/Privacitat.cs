using System;
using UnityEngine;

namespace IdleFrogs.Game
{
    // L'avís de privacitat: fins que el jugador no l'accepta, no es crea el
    // compte ni s'envia res (ni la partida ni l'analítica). Si el text canvia
    // de manera important, s'apuja la Versio i es torna a demanar.
    public static class Privacitat
    {
        public const int Versio = 1;
        private const string Clau = "IdleFrogs.Privacitat.Versio";

        public static bool Acceptada => PlayerPrefs.GetInt(Clau, 0) >= Versio;

        // Quan s'accepta (el servidor i l'analítica comencen llavors).
        public static event Action EnAcceptar;

        public static void Acceptar()
        {
            if (Acceptada) return;
            PlayerPrefs.SetInt(Clau, Versio);
            PlayerPrefs.Save();
            EnAcceptar?.Invoke();
        }
    }
}
