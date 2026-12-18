using System;
using System.Globalization;
using UnityEngine;

namespace IdleFrogs.Game
{
    // L'hora del joc: la del servidor, no la del mòbil. Avançar el rellotge del
    // mòbil no dona més guanys offline, barreres acabades ni calendaris. El
    // desfasament (servidor − mòbil) es calcula amb la capçalera Date de les
    // respostes del servidor (ClientDelServidor) i es recorda per quan no hi ha
    // connexió. Tot el joc fa servir Rellotge.Ara en lloc de DateTime.UtcNow.
    public static class Rellotge
    {
        private const string Clau = "IdleFrogs.Rellotge.Desfasament";
        private static double? _desfasament;

        // Si en aquesta sessió ja s'ha parlat amb el servidor.
        public static bool Sincronitzat { get; private set; }

        private static double Desfasament
        {
            get
            {
                if (_desfasament == null)
                {
                    string desat = PlayerPrefs.GetString(Clau, "0");
                    _desfasament = double.TryParse(desat, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0;
                }
                return _desfasament.Value;
            }
        }

        public static DateTime Ara => DateTime.UtcNow.AddSeconds(Desfasament);
        public static DateTime AraLocal => DateTime.Now.AddSeconds(Desfasament);
        public static DateTime Avui => AraLocal.Date;

        // L'hora del servidor (capçalera Date, d'un segon de precisió).
        public static void Sincronitzar(DateTime servidorUtc)
        {
            double nou = (servidorUtc - DateTime.UtcNow).TotalSeconds;
            // Diferències de menys de 3 s són la precisió de la capçalera i el viatge.
            if (Math.Abs(nou) < 3) nou = 0;
            Sincronitzat = true;
            if (_desfasament != null && Math.Abs(_desfasament.Value - nou) < 3) return;
            _desfasament = nou;
            PlayerPrefs.SetString(Clau, nou.ToString("R", CultureInfo.InvariantCulture));
            if (Math.Abs(nou) > 120) Debug.LogWarning($"Rellotge: el mòbil va {nou:0} s desfasat del servidor");
        }

        // "Thu, 18 Dec 2026 10:00:00 GMT"
        public static bool LlegirCapcalera(string date, out DateTime utc) =>
            DateTime.TryParseExact(date, "r", CultureInfo.InvariantCulture,
                                   DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out utc);
    }
}
