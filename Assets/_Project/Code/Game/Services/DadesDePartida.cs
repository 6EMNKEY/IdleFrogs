using System;
using System.Collections.Generic;

namespace IdleFrogs.Game
{
    [Serializable]
    public class BarreraGuardada
    {
        public bool iniciada;
        public bool oberta;
        public long vencimentUtc;
        public int anuncisFets;
    }

    [Serializable]
    public class EncarregatGuardat
    {
        public string idDefinicio;   // EncarregatSO.id, no l'índex de l'array
        public int idInstancia;      // en pots tenir dos d'iguals a ranures diferents
        public bool assignat;
        public int llocTipus;        // TipusDeLloc
        public int llocIndex;        // índex del pantà; 0 per a tren i tenda
        public long fiDeLHabilitatUtc;
        public long fiDeRecarregaUtc;
        // El que va costar; vendre'l en torna la meitat. 0 a les partides
        // d'abans, i llavors el gestor el reconstrueix.
        public double preuPagat;
    }

    // Tot el que pertany a una zona (un mapa: els seus pantans, el seu tren,
    // la seva tenda). Els encarregats també hi van: són de cada zona i no
    // es passen d'una a l'altra.
    [Serializable]
    public class ZonaGuardada
    {
        // L'índex de l'array és l'identificador de cada pantà. 0 = no comprat.
        public int[] nivellsDePanta;
        public double[] capsesDePanta;
        public BarreraGuardada[] barreres;

        public int nivellDeTren = 1;
        public double carregaDeTren;

        public double doblersALEstacio;

        public int nivellDeTenda = 1;
        public double carregaDelTransportista;

        public EncarregatGuardat[] encarregats;
        public int[] encarregatsCompratsPerTipus;   // un per TipusDeLloc

        // Cada país té la seva moneda i el seu rellotge: mentre ets en un altre
        // (o amb el joc tancat) aquest continua produint com a offline.
        public double doblers;
        public long marcaDeTempsUtc;
        public RecompensaOffline offlinePendent;
        // L'idle del país quan se'n va sortir: el mapa ensenya el que ha
        // guanyat des d'aleshores sense haver de carregar-lo.
        public double idlePerSegon;

        // El prestigi: quantes estrelles té (0-5) i el preu del seu últim
        // pantà (el del prestigi en depèn i es pot calcular sense l'escena).
        public int estrelles;
        public double preuDelDarrerPanta;

        // La cuina del territori: inventari, comandes, cua i control dels pantans.
        public DadesDeCuina cuina;
    }

    // Camps públics i no propietats: JsonUtility només serialitza camps.
    //
    // 4: una entrada per zona. Les versions 3 i anteriors tenien una sola
    //    zona en camps plans; MigracioDePartida les converteix en la zona 0.
    [Serializable]
    public class DadesDePartida
    {
        public const int VersioActual = 5;

        public int versio = VersioActual;
        public long marcaDeTempsUtc;

        // Globals: valen per a totes les zones.
        // Ja no s'hi guarden els doblers (són de cada país, a ZonaGuardada):
        // es manté per llegir les partides d'abans, que en carregar-se els
        // passen a la zona 0.
        public double doblers;
        // Les partides d'abans no el tenen i JsonUtility el deixa a 0, que és
        // el que toca: no cal pujar de versió.
        public int gemes;

        // Quants països de pantans hi ha oberts, en ordre (el primer sempre).
        public int paisosDesbloquejats = 1;

        // 5: cada país té territoris (les zones són territoris, país × 10 +
        // territori) i la moneda és del país: una cartera per país.
        public List<double> doblersDelsPaisos = new List<double>();
        // Quants territoris té oberts cada país (els que no hi són: 1).
        public List<int> territorisDesbloquejats = new List<int>();

        public double Cartera(int pais) => pais >= 0 && pais < doblersDelsPaisos.Count ? doblersDelsPaisos[pais] : 0;

        public void PosarCartera(int pais, double doblers)
        {
            if (pais < 0) return;
            while (doblersDelsPaisos.Count <= pais) doblersDelsPaisos.Add(0);
            doblersDelsPaisos[pais] = doblers;
        }

        public int TerritorisOberts(int pais) =>
            pais >= 0 && pais < territorisDesbloquejats.Count ? System.Math.Max(1, territorisDesbloquejats[pais]) : 1;

        public void PosarTerritorisOberts(int pais, int n)
        {
            if (pais < 0) return;
            while (territorisDesbloquejats.Count <= pais) territorisDesbloquejats.Add(1);
            territorisDesbloquejats[pais] = n;
        }

        // El que es va guanyar fora i encara no s'ha acceptat al panell.
        public RecompensaOffline offlinePendent;
        public int pasDeLaGuia;
        // La guia del panell del pantà i dels clients (en desbloquejar la cuina).
        public bool guiaDeLaCuinaFeta;
        // Les mosques caçades van soles al rebost (sense bombolla), si hi caben.
        public bool autoRecollir;
        public bool guiaDelPaFeta;
        // El primer client ja s'ha mirat (la guia l'ensenya en arribar).
        public bool primerClientVist;
        // La guia de la casella "Recollir sol" (surt amb el sisè pantà).
        public bool guiaDelAutoRecollirFeta;
        // Els botons del HUD que ja s'han ensenyat (bits de GameManager.BotoDelHUD): no tornen a amagar-se.
        public int botonsDelHUD;

        // La botiga: compres, calendari, pase, multiplicadors i permanents.
        // Les partides d'abans no en tenen i comencen de zero.
        public DadesDeBotiga botiga;

        // L'arena (lluitadors, bosses, tickets) i la recerca (punts i nivells).
        // Fora de les zones: el prestigi no els toca.
        public DadesDArena arena;
        public DadesDeRecerca recerca;

        // La zona on era el jugador l'últim cop, per tornar-hi en obrir.
        public int zonaActual;
        public ZonaGuardada[] zones;

        // La zona n, creant-la (i les anteriors) si encara no existeix.
        public ZonaGuardada Zona(int n)
        {
            if (n < 0) n = 0;
            if (zones == null) zones = new ZonaGuardada[0];
            if (n >= zones.Length)
            {
                var noves = new ZonaGuardada[n + 1];
                Array.Copy(zones, noves, zones.Length);
                zones = noves;
            }
            if (zones[n] == null) zones[n] = new ZonaGuardada();
            return zones[n];
        }

        // S'hi ha jugat mai? Una zona que només existeix perquè n'hi ha una
        // de posterior a l'array no compta.
        //
        // Es mira la llargada i no només si és null: JsonUtility guarda els
        // arrays null com a [], així que una zona de farciment, després de
        // guardar i carregar, tindria un array buit i semblaria jugada. Una
        // zona de debò sempre té un nivell per cada pantà de l'escena.
        public bool TeZona(int n) =>
            zones != null && n >= 0 && n < zones.Length && zones[n] != null &&
            zones[n].nivellsDePanta != null && zones[n].nivellsDePanta.Length > 0;
    }

    // La forma del guardat fins a la versió 3, quan només hi havia una zona.
    // Només es fa servir per llegir partides velles.
    [Serializable]
    public class DadesDePartidaV3
    {
        public int versio;
        public long marcaDeTempsUtc;
        public double doblers;
        public int[] nivellsDePanta;
        public double[] capsesDePanta;
        public BarreraGuardada[] barreres;
        public int nivellDeTren = 1;
        public double carregaDeTren;
        public double doblersALEstacio;
        public int nivellDeTenda = 1;
        public double carregaDelTransportista;
        public EncarregatGuardat[] encarregats;
        public int encarregatsComprats;              // v2: comptador global, ja no es fa servir
        public int[] encarregatsCompratsPerTipus;    // v3
        public int pasDeLaGuia;
    }
}
