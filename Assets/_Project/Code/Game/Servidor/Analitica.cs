using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace IdleFrogs.Game
{
    // Els esdeveniments de joc per a l'analítica (Servidor/ESDEVENIMENTS.md).
    //
    //   Analitica.Registrar("panta_comprat", ("index", 3), ("preu", 12.4));
    //
    // Cada un porta el context (zona, pas de la guia, pantans, tren, diners,
    // gemes, segons de sessió). Es guarden en una cua al mòbil (fins a 1000,
    // al disc en passar a segon pla) i el ClientDelServidor els envia en lots.
    // Sense servidor configurat no es registra res.
    public static class Analitica
    {
        public const int Maxim = 1000;
        private const int MaximDErrors = 20;

        public static readonly string Sessio = Guid.NewGuid().ToString();
        private static readonly List<string> _cua = new List<string>();
        private static readonly Dictionary<string, float> _panellsOberts = new Dictionary<string, float>();
        private static readonly Dictionary<string, (int pas, float des)> _guies = new Dictionary<string, (int, float)>();
        private static bool _carregada;
        private static int _errors;

        private static string Ruta => Path.Combine(Application.persistentDataPath, "esdeveniments.json");

        public static bool Activa
        {
            get
            {
                ConfiguracioDelServidor c = ConfiguracioDelServidor.Actual;
                return c != null && c.EstaConfigurat && Privacitat.Acceptada;
            }
        }

        public static int Pendents => _cua.Count;

        // ---------------------------------------------------------------
        // Registrar
        // ---------------------------------------------------------------

        public static void Registrar(string nom, params (string clau, object valor)[] dades)
        {
            if (!Activa || string.IsNullOrEmpty(nom)) return;
            Carregar();
            var json = new StringBuilder(256);
            json.Append("{\"sessio\":").Append(Cadena(Sessio));
            json.Append(",\"moment\":").Append(Cadena(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)));
            json.Append(",\"nom\":").Append(Cadena(nom));
            json.Append(",\"versio\":").Append(Cadena(Application.version));
            json.Append(",\"plataforma\":").Append(Cadena(Application.platform.ToString()));
            json.Append(",\"dades\":{");
            bool primer = true;
            if (dades != null)
                foreach ((string clau, object valor) in dades) Camp(json, clau, valor, ref primer);
            Context(json, ref primer);
            json.Append("}}");

            _cua.Add(json.ToString());
            if (_cua.Count > Maxim) _cua.RemoveRange(0, _cua.Count - Maxim);
        }

        // Un comentari del jugador (taula comentaris), amb el mateix context.
        public static string FilaDeComentari(string text)
        {
            var json = new StringBuilder(256 + (text?.Length ?? 0));
            json.Append("{\"sessio\":").Append(Cadena(Sessio));
            json.Append(",\"moment\":").Append(Cadena(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)));
            json.Append(",\"text\":").Append(Cadena(text ?? string.Empty));
            json.Append(",\"versio\":").Append(Cadena(Application.version));
            json.Append(",\"plataforma\":").Append(Cadena(Application.platform.ToString()));
            json.Append(",\"dades\":{");
            bool primer = true;
            Context(json, ref primer);
            json.Append("}}");
            return json.ToString();
        }

        // El context de cada esdeveniment: on és el jugador.
        private static void Context(StringBuilder json, ref bool primer)
        {
            GameManager gm = GameManager.Instancia;
            if (gm != null)
            {
                Camp(json, "zona", gm.Zona, ref primer);
                Camp(json, "pas_guia", gm.PasDeLaGuia, ref primer);
                Camp(json, "pantans", gm.PantansComprats, ref primer);
                Camp(json, "nivell_tren", gm.NivellDelTren, ref primer);
            }
            CurrencyManager c = CurrencyManager.Instancia;
            if (c != null)
            {
                Camp(json, "doblers", Log10(c.doblersActuals), ref primer);
                Camp(json, "gemes", c.gemesActuals, ref primer);
            }
            Camp(json, "t", Math.Round(Time.realtimeSinceStartup, 1), ref primer);
        }

        // Els preus i els diners, en ordre de magnitud (12 = un bilió).
        public static double Log10(double x) => x > 0 ? Math.Round(Math.Log10(x), 2) : 0;

        // ---------------------------------------------------------------
        // Ajudes: panells, guies i errors
        // ---------------------------------------------------------------

        // Un panell s'obre o es tanca (en tancar-lo, quant ha estat obert).
        public static void Panell(string nom, bool obert)
        {
            if (!Activa) return;
            if (obert)
            {
                if (_panellsOberts.ContainsKey(nom)) return;
                _panellsOberts[nom] = Time.realtimeSinceStartup;
                Registrar("panell", ("nom", nom), ("obert", true));
            }
            else if (_panellsOberts.TryGetValue(nom, out float des))
            {
                _panellsOberts.Remove(nom);
                Registrar("panell", ("nom", nom), ("obert", false), ("segons", Math.Round(Time.realtimeSinceStartup - des, 1)));
            }
        }

        // El pas que ensenya ara una guia (-1: cap). Canviar de pas acaba l'anterior.
        public static void Guia(string guia, int pas)
        {
            if (!Activa) return;
            bool hiEra = _guies.TryGetValue(guia, out (int pas, float des) ara);
            if (hiEra && ara.pas == pas) return;
            if (hiEra && ara.pas >= 0)
                Registrar("guia_fet", ("guia", guia), ("pas", ara.pas), ("segons", Math.Round(Time.realtimeSinceStartup - ara.des, 1)));
            _guies[guia] = (pas, Time.realtimeSinceStartup);
            if (pas >= 0) Registrar("guia_pas", ("guia", guia), ("pas", pas));
        }

        public static void GuiaSaltada(string guia, int pas) => Registrar("guia_saltat", ("guia", guia), ("pas", pas));

        // Errors i excepcions del joc (com a molt 20 per sessió).
        public static void Error(string missatge, string pila)
        {
            if (!Activa || _errors >= MaximDErrors) return;
            _errors++;
            string on = string.Empty;
            if (!string.IsNullOrEmpty(pila))
            {
                string[] linies = pila.Split('\n');
                on = string.Join(" | ", linies, 0, Math.Min(3, linies.Length)).Trim();
            }
            Registrar("error", ("missatge", Tallar(missatge, 300)), ("on", Tallar(on, 400)));
        }

        private static string Tallar(string s, int n) => s == null ? string.Empty : s.Length <= n ? s : s.Substring(0, n);

        // ---------------------------------------------------------------
        // La cua (per al ClientDelServidor)
        // ---------------------------------------------------------------

        // Un lot per enviar: "[{...},{...}]" amb com a molt n esdeveniments.
        public static string Lot(int n, out int quants)
        {
            Carregar();
            quants = Math.Min(n, _cua.Count);
            if (quants == 0) return null;
            return "[" + string.Join(",", _cua.GetRange(0, quants)) + "]";
        }

        // Ja s'han enviat: fora de la cua.
        public static void Enviats(int quants)
        {
            if (quants > 0) _cua.RemoveRange(0, Math.Min(quants, _cua.Count));
        }

        // El compte s'ha esborrat: les seves dades pendents, fora (també del disc).
        public static void Buidar()
        {
            _cua.Clear();
            _carregada = true;
            try { if (File.Exists(Ruta)) File.Delete(Ruta); }
            catch (IOException e) { Debug.LogWarning("Analitica: no s'ha pogut esborrar la cua: " + e.Message); }
        }

        // Al disc (en passar a segon pla): el que no s'ha enviat sobreviu a tancar el joc.
        public static void Desar()
        {
            if (!_carregada) return;
            try { File.WriteAllText(Ruta, string.Join("\n", _cua)); }
            catch (IOException e) { Debug.LogWarning("Analitica: no s'ha pogut desar la cua: " + e.Message); }
        }

        private static void Carregar()
        {
            if (_carregada) return;
            _carregada = true;
            try
            {
                if (!File.Exists(Ruta)) return;
                foreach (string linia in File.ReadAllLines(Ruta))
                    if (!string.IsNullOrWhiteSpace(linia)) _cua.Add(linia);
                if (_cua.Count > Maxim) _cua.RemoveRange(0, _cua.Count - Maxim);
            }
            catch (IOException) { }
        }

        // ---------------------------------------------------------------
        // JSON
        // ---------------------------------------------------------------

        private static void Camp(StringBuilder json, string clau, object valor, ref bool primer)
        {
            if (!primer) json.Append(',');
            primer = false;
            json.Append(Cadena(clau)).Append(':').Append(Valor(valor));
        }

        private static string Valor(object v)
        {
            switch (v)
            {
                case null: return "null";
                case bool b: return b ? "true" : "false";
                case int i: return i.ToString(CultureInfo.InvariantCulture);
                case long l: return l.ToString(CultureInfo.InvariantCulture);
                case float f: return Nombre(f);
                case double d: return Nombre(d);
                case Enum e: return Cadena(e.ToString());
                default: return Cadena(v.ToString());
            }
        }

        private static string Nombre(double d) =>
            double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("R", CultureInfo.InvariantCulture);

        private static string Cadena(string s)
        {
            if (s == null) return "null";
            var b = new StringBuilder(s.Length + 2);
            b.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': b.Append("\\\""); break;
                    case '\\': b.Append("\\\\"); break;
                    case '\n': b.Append("\\n"); break;
                    case '\r': b.Append("\\r"); break;
                    case '\t': b.Append("\\t"); break;
                    default:
                        if (c < 0x20) b.Append("\\u").Append(((int)c).ToString("x4"));
                        else b.Append(c);
                        break;
                }
            }
            return b.Append('"').ToString();
        }
    }
}
