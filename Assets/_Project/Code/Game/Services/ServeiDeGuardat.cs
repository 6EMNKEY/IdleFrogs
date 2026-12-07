using System.IO;
using UnityEngine;

namespace IdleFrogs.Game
{
    public static class ServeiDeGuardat
    {
        private static string Ruta => Path.Combine(Application.persistentDataPath, "partida.json");

        public static bool Existeix() => File.Exists(Ruta);

        // Cada cop que es desa (el núvol l'escolta per pujar-la).
        public static event System.Action EnGuardar;

        public static void Guardar(DadesDePartida dades)
        {
            Escriure(JsonUtility.ToJson(dades, true));
            EnGuardar?.Invoke();
        }

        // La partida tal com és al disc (per pujar-la al núvol).
        public static string LlegirText()
        {
            try { return File.Exists(Ruta) ? File.ReadAllText(Ruta) : null; }
            catch (IOException) { return null; }
        }

        // Una partida que ve de fora (el núvol): només si es pot llegir.
        public static bool GuardarText(string json)
        {
            try { if (MigracioDePartida.Llegir(json) == null) return false; }
            catch (System.Exception) { return false; }
            Escriure(json);
            return true;
        }

        private static void Escriure(string json)
        {
            // Escrivim a un temporal i després el movem. Si el mòbil mata
            // l'app a mitja escriptura, el fitxer bo encara és sencer.
            string temporal = Ruta + ".tmp";
            try
            {
                File.WriteAllText(temporal, json);
                if (File.Exists(Ruta)) File.Delete(Ruta);
                File.Move(temporal, Ruta);
            }
            catch (IOException e)
            {
                Debug.LogError($"ServeiDeGuardat: no s'ha pogut guardar — {e.Message}");
            }
        }

        public static DadesDePartida Carregar()
        {
            if (!File.Exists(Ruta)) return null;
            try
            {
                // Les partides velles (d'una sola zona) es converteixen aquí.
                return MigracioDePartida.Llegir(File.ReadAllText(Ruta));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"ServeiDeGuardat: partida corrupta, s'ignora — {e.Message}");
                return null;
            }
        }

        public static void Esborrar()
        {
            if (File.Exists(Ruta)) File.Delete(Ruta);
            // Un .tmp que hagi quedat d'un guardat a mitges no ha de sobreviure.
            if (File.Exists(Ruta + ".tmp")) File.Delete(Ruta + ".tmp");
        }
    }
}
