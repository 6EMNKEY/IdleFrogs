using UnityEngine;

namespace IdleFrogs.Game
{
    // On és el servidor (Supabase): la URL del projecte i la clau pública
    // ("anon"). Va a Resources/Servidor. Buida, el joc funciona igual però
    // sense compte ni núvol (tot queda al mòbil).
    [CreateAssetMenu(menuName = "IdleFrogs/Servidor", fileName = "Servidor")]
    public class ConfiguracioDelServidor : ScriptableObject
    {
        [Tooltip("https://<projecte>.supabase.co")]
        public string url = "";
        [Tooltip("La clau pública del projecte (Project Settings → API → anon public). No la secreta (service_role)")]
        [TextArea] public string clauAnonima = "";
        [Tooltip("L'esquema de l'enllaç de tornada després d'Apple o Google (ha de coincidir amb el del Player " +
                 "Settings i amb el que hi ha a Supabase → Authentication → URL Configuration → Redirect URLs)")]
        public string esquema = "idlefrogs";
        [Tooltip("La pàgina de la política de privacitat (el botó \"Llegir\" de l'avís i dels ajustos)")]
        public string urlDePrivacitat = "";
        [Tooltip("Cada quants segons, com a molt, es puja la partida al núvol en desar")]
        [Min(10)] public float segonsEntrePujades = 60f;

        public string Tornada => esquema + "://auth";
        public bool EstaConfigurat => !string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(clauAnonima);

        private static ConfiguracioDelServidor _actual;
        private static bool _carregat;
        public static ConfiguracioDelServidor Actual
        {
            get
            {
                if (!_carregat) { _actual = Resources.Load<ConfiguracioDelServidor>("Servidor"); _carregat = true; }
                return _actual;
            }
        }
    }
}
