using UnityEngine;

namespace IdleFrogs.Game
{
    // Els països del mapa, en ordre. Cada país de pantans té territoris i
    // cada territori és una zona del guardat (Territoris). Els països es
    // desbloquegen en ordre, pagant amb la moneda del país on ets; els
    // territoris, arribant a la meitat de l'anterior.
    [DefaultExecutionOrder(-190)]
    public class GestorDePaisos : MonoBehaviour
    {
        public static GestorDePaisos Instancia { get; private set; }

        [Tooltip("En l'ordre del mapa. El primer de pantans és la zona 0 i ja ve obert")]
        [SerializeField] private PaisSO[] paisos;

        public event System.Action EnCanviDePaisos;

        // En l'ordre del mapa, amb la ciutat comercial si hi és.
        public System.Collections.Generic.IReadOnlyList<PaisSO> Paisos => paisos;

        private void Awake()
        {
            if (Instancia != null && Instancia != this)
            {
                Destroy(gameObject);
                return;
            }
            Instancia = this;
        }

        private void OnDestroy()
        {
            if (Instancia == this) Instancia = null;
        }

        // ---------------------------------------------------------------
        // Països, territoris i zones
        // ---------------------------------------------------------------

        // L'índex d'un país entre els de pantans (o -1 si és la ciutat
        // comercial o no hi és). La moneda, l'arena i els punts de recerca hi van.
        public int IndexDe(PaisSO pais)
        {
            if (pais == null || paisos == null || pais.esCiutatComercial) return -1;
            int i = 0;
            foreach (PaisSO p in paisos)
            {
                if (p == null || p.esCiutatComercial) continue;
                if (p == pais) return i;
                i++;
            }
            return -1;
        }

        public PaisSO PaisDeIndex(int index)
        {
            if (paisos == null || index < 0) return null;
            int i = 0;
            foreach (PaisSO p in paisos)
            {
                if (p == null || p.esCiutatComercial) continue;
                if (i == index) return p;
                i++;
            }
            return null;
        }

        // La zona del guardat d'un territori d'un país (-1 si no n'és).
        public int ZonaDe(PaisSO pais, int territori)
        {
            int i = IndexDe(pais);
            return i < 0 || territori < 0 || territori >= pais.territoris ? -1 : Territoris.Zona(i, territori);
        }

        // El país d'una zona (d'un territori).
        public PaisSO PaisDeLaZona(int zona) => PaisDeIndex(Territoris.PaisDe(zona));

        public PaisSO PaisActual => GameManager.Instancia != null ? PaisDeLaZona(GameManager.Instancia.Zona) : PaisDeIndex(0);

        public AspectePantaSO AspecteDelsPantans => PaisActual != null ? PaisActual.aspecteDelsPantans : null;

        // Un territori obert (i el seu país).
        public bool TerritoriObert(PaisSO pais, int territori) =>
            GameManager.Instancia != null && GameManager.Instancia.EsObert(ZonaDe(pais, territori));

        // El mapa i el que en depengui es repinten (s'ha obert un territori).
        public void AvisarCanvi() => EnCanviDePaisos?.Invoke();

        // ---------------------------------------------------------------
        // Desbloqueig
        // ---------------------------------------------------------------

        private int Desbloquejats => GameManager.Instancia != null ? GameManager.Instancia.PaisosDesbloquejats : 1;

        public bool EstaDesbloquejat(PaisSO pais)
        {
            if (pais == null) return false;
            if (pais.esCiutatComercial) return true;
            int i = IndexDe(pais);
            return i >= 0 && i < Desbloquejats;
        }

        // El següent que es pot comprar, o null si ja estan tots oberts.
        public PaisSO Seguent => PaisDeIndex(Desbloquejats);

        public bool EsElSeguent(PaisSO pais) => pais != null && pais == Seguent;

        public bool PucComprar(PaisSO pais) =>
            EsElSeguent(pais) && CurrencyManager.Instancia != null &&
            CurrencyManager.Instancia.doblersActuals >= pais.preuDeDesbloqueig;

        // ---------------------------------------------------------------
        // Territoris: es compren al mapa, en ordre, amb la moneda del país
        // (cal ser-hi: és la cartera que es fa servir). Mai amb gemes.
        // ---------------------------------------------------------------

        // El territori que es pot comprar d'un país desbloquejat (-1 si ja els té tots).
        public int SeguentTerritori(PaisSO pais)
        {
            if (pais == null || !EstaDesbloquejat(pais) || GameManager.Instancia == null) return -1;
            int t = GameManager.Instancia.TerritorisOberts(IndexDe(pais));
            return t < pais.territoris ? t : -1;
        }

        public double PreuDelTerritori(PaisSO pais, int t) => pais != null ? pais.PreuDelTerritori(t) : 0;

        public bool PucComprarTerritori(PaisSO pais, int t) =>
            t > 0 && t == SeguentTerritori(pais) && pais == PaisActual && CurrencyManager.Instancia != null &&
            CurrencyManager.Instancia.doblersActuals >= PreuDelTerritori(pais, t);

        public bool ComprarTerritori(PaisSO pais, int t)
        {
            if (t <= 0 || t != SeguentTerritori(pais) || pais != PaisActual || CurrencyManager.Instancia == null) return false;
            if (!CurrencyManager.Instancia.GastarDoblers(PreuDelTerritori(pais, t))) return false;
            bool fet = GameManager.Instancia.ObrirTerritori(IndexDe(pais), t);
            if (fet) { Analitica.Registrar("territori_comprat", ("pais", IndexDe(pais)), ("territori", t)); EnCanviDePaisos?.Invoke(); }
            return fet;
        }

        public bool Comprar(PaisSO pais)
        {
            if (!EsElSeguent(pais) || GameManager.Instancia == null || CurrencyManager.Instancia == null) return false;
            if (!CurrencyManager.Instancia.GastarDoblers(pais.preuDeDesbloqueig)) return false;

            GameManager.Instancia.DesbloquejarSeguentPais();
            EnCanviDePaisos?.Invoke();
            return true;
        }

        // Anar a un territori obert. Guarda i torna a carregar l'escena.
        public void Viatjar(PaisSO pais, int territori = 0)
        {
            int zona = ZonaDe(pais, territori);
            if (zona < 0 || !TerritoriObert(pais, territori) || GameManager.Instancia == null) return;
            Analitica.Registrar("viatge", ("de", GameManager.Instancia.Zona), ("a", zona));
            GameManager.Instancia.CanviarDeZona(zona);
        }
    }
}
