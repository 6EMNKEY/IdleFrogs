using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFrogs.Game
{
    // Un rang de comanda (F, E, D, C, B, A, S): multiplica la recompensa.
    [Serializable]
    public class RangDeComanda
    {
        public string nom = "F";
        public Color color = Color.gray;
        [Min(0)] public double multiplicador = 1;
        [Tooltip("Com de sovint surt (pes)")]
        [Min(0)] public float pes = 1;
        [Tooltip("La medalla (el dibuix amb la lletra). Buida: un cercle del color, amb la lletra a sobre")]
        public Sprite medalla;
    }

    // La cuina i les comandes: ingredients, plats, el control diners ↔
    // ingredients dels pantans, l'inventari, la cua i les comandes de cada
    // territori. Va a Resources/Cuina.
    // Una comanda fixa de la guia del principi. 'doblers': no surt fins que
    // en tens tants (la del pa, a prop dels 80M).
    [System.Serializable]
    public class ComandaDeLaGuia
    {
        public string id;
        [Min(1)] public int quantitat = 1;
        [Min(0)] public double doblers;
    }

    [CreateAssetMenu(fileName = "Cuina", menuName = "IdleFrogs/Cuina/Config")]
    public class CuinaConfigSO : ScriptableObject
    {
        [Tooltip("Apagat: el joc d'abans (el restaurant ven, sense ingredients ni comandes)")]
        public bool activa = true;

        public List<IngredientSO> ingredients = new List<IngredientSO>();
        public List<PlatSO> plats = new List<PlatSO>();

        [Header("Pantans: el control de diners a ingredients")]
        [Tooltip("Només per a un ingredient sense temps propi: cada ingredient diu el seu (segonsDeCaca). " +
                 "Al màxim d'ingredients, la meitat; al màxim de diners, cap")]
        [Min(1)] public double segonsPerIngredient = 40;
        [Tooltip("El que fan de diners els pantans amb el control al mig, respecte al joc d'abans. " +
                 "Al màxim de diners, el doble; al màxim d'ingredients, res. Per baixar el ritme, baixa'l")]
        [Range(0.05f, 1f)] public double factorDeDinersAlMig = 0.4;

        [Header("Acabar amb gemes")]
        [Tooltip("El que costa en gemes una hora de feina que falta: acabar una caça ara o " +
                 "completar una comanda (el temps de caçar i cuinar el que hi falta)")]
        [Min(0)] public double gemesPerHoraDeFeina = 60;
        [Tooltip("Per poc temps que falti, no costa menys")]
        [Min(1)] public int minimDeGemesDeFeina = 1;

        [Header("La guia del principi (primer territori)")]
        [Tooltip("Els clients arriben quan el tren és a aquest nivell (0 = qualsevol) i tens aquests diners")]
        [Min(0)] public int nivellDelTrenPerLesComandes = 0;
        [Min(0)] public double doblersPerLesComandes = 900;
        [Tooltip("Les comandes fixes: les primeres de blat i, a la fi, la del pa")]
        public ComandaDeLaGuia[] comandesDeLaGuia =
        {
            new ComandaDeLaGuia { id = "ing_blat", quantitat = 1 },
            new ComandaDeLaGuia { id = "ing_blat", quantitat = 2 },
            new ComandaDeLaGuia { id = "ing_blat", quantitat = 2 },
            new ComandaDeLaGuia { id = "plat_pa", quantitat = 1, doblers = 80e6 },
        };
        [Tooltip("Reparar el restaurant (fins llavors no es cuina ni es demanen plats)")]
        [Min(0)] public double preuDelRestaurant = 100e6;

        [Header("Granotes")]
        [Tooltip("Les primeres granotes de cada pantà fan sempre diners (no es poden posar a caçar). " +
                 "0 = totes es poden moure lliurement, i el panell del pantà s'obre des del nivell 1")]
        [Min(0)] public int granotesSempreADiners = 0;
        [Tooltip("La casella \"Recollir sol\" surt (amb la seva guia) en comprar aquest pantà")]
        [Min(1)] public int pantansPerAlAutoRecollir = 6;

        [Header("Rebost (per territori)")]
        [Tooltip("Places del rebost. No s'amplia amb diners (nivellsDelRebost = 0): ha de ser un problema més endavant")]
        [Min(1)] public int capacitatDelInventari = 100;
        [Tooltip("Places més per cada ampliació")]
        [Min(1)] public int rebostPerNivell = 25;
        [Min(0)] public int nivellsDelRebost = 0;
        [Tooltip("La primera ampliació costa tants segons d'ingressos (de referència)")]
        [Min(0)] public double segonsDIngressosPerAmpliar = 600;
        [Tooltip("Cada ampliació, tantes vegades més cara")]
        [Min(1)] public double creixementDelPreuDelRebost = 1.5;

        [Header("Cuina")]
        [Min(1)] public int cuaMaxima = 100;

        [Header("Comandes (per territori)")]
        [Tooltip("Quants clients alhora: a partir de quants pantans comprats arriba cada un (el 1r, el 2n...). " +
                 "Al primer territori la cuina s'obre amb el segon pantà: amb 2, ja n'hi ha 2. Tants números, tants clients com a màxim")]
        public int[] pantansPerClient = { 1, 2, 4, 6, 8, 11, 14, 18, 23 };
        [Tooltip("El que tarda a omplir-se un lloc de comanda nou (en desbloquejar-ne més). Després de servir-ne una, la següent arriba de seguida")]
        [Min(0)] public float segonsPerNovaComanda = 45;
        [Tooltip("El que tarda a arribar-ne una de nova després de rebutjar-ne una")]
        [Min(0)] public float segonsDespresDeRebutjar = 120;
        [Range(1, 4)] public int liniesMaximes = 3;
        [Tooltip("Una mosca és fàcil si es caça en aquests segons o menys (al mig). " +
                 "De les fàcils se'n demanen moltes; de les difícils, poques")]
        [Min(1)] public double segonsMaximsDeFacil = 300;
        [Tooltip("D'una fàcil, una línia en demana d'1 a això per cada pantà comprat que la pot caçar, " +
                 "segons el tram on és el jugador (1r, 2n, 3r...; als trams següents, el darrer)")]
        public int[] quantitatPerPantaFacilPerTram = { 2, 3, 4 };
        [Tooltip("D'una fàcil, mai més d'això en una línia")]
        [Range(1, 100)] public int quantitatMaxima = 40;
        [Tooltip("D'una difícil, d'1 a això, i no més que pantans que la poden caçar")]
        [Range(1, 20)] public int quantitatMaximaDificil = 5;
        [Tooltip("Dels plats, la feina d'una línia (segons d'una granota) a l'atzar entre el mínim i el màxim, fins a quantitatMaximaDePlat")]
        [Min(0)] public double segonsMinimsPerLinia = 240;
        [Min(0)] public double segonsMaximsPerLinia = 900;
        [Range(1, 10)] public int quantitatMaximaDePlat = 3;
        [Tooltip("Probabilitat que una línia sigui un plat (si n'hi ha de desbloquejats)")]
        [Range(0f, 1f)] public float probabilitatDePlat = 0.3f;
        [Tooltip("k: cada segon de feina d'una granota (el que costa el que demana) paga tants segons del " +
                 "que fa una granota a tot diners. Amb k = 1,5, qui fa bé les comandes va x1,4 (simulador_cuina.py)")]
        [Min(0)] public double segonsDeProduccioPerSegonDeFeina = 1.5;
        [Tooltip("Un plat paga la seva feina (ingredients i cuina) per això: cuinar ha de sortir a compte")]
        [Min(1)] public double primaDePlat = 2;
        public RangDeComanda[] rangs =
        {
            new RangDeComanda { nom = "F", color = new Color(0.55f, 0.55f, 0.55f), multiplicador = 0.6, pes = 22 },
            new RangDeComanda { nom = "E", color = new Color(0.45f, 0.7f, 0.4f), multiplicador = 0.8, pes = 24 },
            new RangDeComanda { nom = "D", color = new Color(0.3f, 0.75f, 0.75f), multiplicador = 1, pes = 22 },
            new RangDeComanda { nom = "C", color = new Color(0.3f, 0.5f, 0.9f), multiplicador = 1.3, pes = 15 },
            new RangDeComanda { nom = "B", color = new Color(0.6f, 0.35f, 0.85f), multiplicador = 1.7, pes = 9 },
            new RangDeComanda { nom = "A", color = new Color(0.95f, 0.55f, 0.15f), multiplicador = 2.3, pes = 6 },
            new RangDeComanda { nom = "S", color = new Color(0.9f, 0.15f, 0.2f), multiplicador = 3.5, pes = 2 },
        };

        [Header("Clients")]
        [Tooltip("Els noms inventats dels clients de les notes de comandes. Cada comanda en té sempre el mateix")]
        public string[] nomsDeClients =
        {
            "Don Croac", "Lola Charca", "Pepe Nenúfar", "Tía Renata", "Kiko Saltarín",
            "Toni Tritón", "Marga Musgo", "Rufo Barro", "Lula Libélula", "Bruno Charco",
            "Coco Cieno", "Pipa Verde", "Abuela Junco", "Señor Lirio", "Nina Gota",
            "Paco Pantano", "Rita Rana", "Fermín Fango", "Olga Orilla", "Dante Sapo",
        };

        // El nom del client d'una comanda (pel seu número: sempre el mateix).
        public string NomDelClient(long numero)
        {
            if (nomsDeClients == null || nomsDeClients.Length == 0) return string.Empty;
            ulong h = unchecked((ulong)numero * 2654435761UL + 0x9E3779B9UL);
            return nomsDeClients[(int)(h % (ulong)nomsDeClients.Length)];
        }

        [Header("Fora del joc")]
        [Tooltip("Fora del joc (idle) només es guanyen diners, com si tots els pantans fessin tot diners. " +
                 "Marca-ho perquè els pantans amb encarregat també cacin ingredients (a fraccioOffline)")]
        public bool ingredientsFora;
        [Tooltip("Els pantans amb encarregat caçen ingredients amb el joc tancat, a aquesta fracció del ritme")]
        [Range(0f, 1f)] public double fraccioOffline = 0.5;

        // ---------------------------------------------------------------

        public IngredientSO Ingredient(string id)
        {
            foreach (IngredientSO i in ingredients) if (i != null && i.id == id) return i;
            return null;
        }

        public PlatSO Plat(string id)
        {
            foreach (PlatSO p in plats) if (p != null && p.id == id) return p;
            return null;
        }

        public Sprite Icona(string id) => Ingredient(id)?.icona ?? Plat(id)?.icona;

        public string Nom(string id)
        {
            IngredientSO i = Ingredient(id);
            if (i != null) return i.NomVisible;
            PlatSO p = Plat(id);
            return p != null ? p.NomVisible : id;
        }

        public Color Color(string id)
        {
            IngredientSO i = Ingredient(id);
            if (i != null) return i.color;
            PlatSO p = Plat(id);
            return p != null ? p.color : UnityEngine.Color.white;
        }

        public ReceptariDeCuina Receptari
        {
            get
            {
                var ing = new List<DefIngredient>();
                foreach (IngredientSO i in ingredients) if (i != null) ing.Add(i.Def);
                var pl = new List<DefPlat>();
                foreach (PlatSO p in plats) if (p != null) pl.Add(p.Def);
                var r = new List<DefRang>();
                foreach (RangDeComanda g in rangs) if (g != null) r.Add(new DefRang(g.nom, g.multiplicador, g.pes));
                return new ReceptariDeCuina(ing, pl, r, new ParametresDeCuina
                {
                    segonsPerIngredient = segonsPerIngredient,
                    rebostInicial = capacitatDelInventari,
                    rebostPerNivell = rebostPerNivell,
                    nivellsDelRebost = nivellsDelRebost,
                    segonsDIngressosPerAmpliar = segonsDIngressosPerAmpliar,
                    creixementDelPreuDelRebost = creixementDelPreuDelRebost,
                    primaDePlat = primaDePlat,
                    segonsMinimsPerLinia = segonsMinimsPerLinia,
                    quantitatMaximaDePlat = quantitatMaximaDePlat,
                    segonsMaximsDeFacil = segonsMaximsDeFacil,
                    quantitatPerPantaFacilPerTram = quantitatPerPantaFacilPerTram,
                    quantitatMaximaDificil = quantitatMaximaDificil,
                    cuaMaxima = cuaMaxima,
                    pantansPerClient = pantansPerClient,
                    liniesMaximes = liniesMaximes,
                    quantitatMaxima = quantitatMaxima,
                    segonsMaximsPerLinia = segonsMaximsPerLinia,
                    probabilitatDePlat = probabilitatDePlat,
                    segonsDeProduccioPerSegonDeFeina = segonsDeProduccioPerSegonDeFeina,
                });
            }
        }

        private static CuinaConfigSO _carregat;
        private static bool _buscat;

        public static CuinaConfigSO Actual
        {
            get
            {
                if (!_buscat)
                {
                    _buscat = true;
                    _carregat = Resources.Load<CuinaConfigSO>("Cuina");
                }
                return _carregat;
            }
        }

        // Sense Domain Reload, l'estàtic sobreviu entre Plays: es torna a buscar a cada Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reiniciar() { _buscat = false; _carregat = null; }
    }
}
