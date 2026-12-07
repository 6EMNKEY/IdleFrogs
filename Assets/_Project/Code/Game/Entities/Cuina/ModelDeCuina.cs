using System;
using System.Collections.Generic;

namespace IdleFrogs.Game
{
    // El que cal saber d'ingredients, plats i rangs, sense ScriptableObjects:
    // es pot provar sense Unity.
    public readonly struct DefIngredient
    {
        public readonly string id;
        public readonly int territori;
        public readonly int pantaMinim;
        public readonly double segons;     // de caça, amb el control al mig (0 = el de per defecte)
        public DefIngredient(string id, int territori, int pantaMinim, double segons = 0)
        {
            this.id = id; this.territori = territori; this.pantaMinim = pantaMinim; this.segons = segons;
        }
    }

    public class DefPlat
    {
        public readonly string id;
        public readonly List<(string id, int quantitat)> ingredients;
        public readonly float segonsDeCuina;
        public DefPlat(string id, List<(string, int)> ingredients, float segonsDeCuina)
        {
            this.id = id;
            this.ingredients = ingredients ?? new List<(string, int)>();
            this.segonsDeCuina = segonsDeCuina;
        }
    }

    public readonly struct DefRang
    {
        public readonly string nom;
        public readonly double multiplicador;
        public readonly float pes;
        public DefRang(string nom, double multiplicador, float pes) { this.nom = nom; this.multiplicador = multiplicador; this.pes = pes; }
    }

    public class ParametresDeCuina
    {
        public double segonsPerIngredient = 40;     // si un ingredient no en diu
        // Quantes en demana una línia, segons quants pantans comprats poden
        // caçar aquella mosca: de les fàcils (ràpides), fins a 2, 3 o 4 per
        // pantà segons el tram on és el jugador (el darrer valor, als trams
        // següents); de les difícils, fins a 5 en total (i no més que pantans).
        public double segonsMaximsDeFacil = 300;
        public int[] quantitatPerPantaFacilPerTram = { 2, 3, 4 };
        public int quantitatMaxima = 40;            // d'una fàcil, com a màxim
        public int quantitatMaximaDificil = 5;
        // Dels plats, per feina (segons d'una granota) entre aquests dos, fins a 3.
        public double segonsMinimsPerLinia = 240;
        public double segonsMaximsPerLinia = 900;
        public int quantitatMaximaDePlat = 3;
        public int cuaMaxima = 100;
        // A partir de quants pantans comprats arriba cada client (el 1r, el 2n...):
        // més al principi i menys al final; 9 al final del territori.
        public int[] pantansPerClient = { 1, 2, 4, 6, 8, 11, 14, 18, 23 };
        public int liniesMaximes = 3;
        public float probabilitatDePlat = 0.3f;
        // k: cada segon de feina d'una granota paga tants segons del que fa una granota.
        public double segonsDeProduccioPerSegonDeFeina = 1.5;
        public double primaDePlat = 2;              // un plat paga més que els seus ingredients
        // El rebost: comença petit i s'amplia amb diners.
        public int rebostInicial = 100;
        public int rebostPerNivell = 25;
        public int nivellsDelRebost = 0;            // 0: no s'amplia
        public double segonsDIngressosPerAmpliar = 600;   // la primera ampliació
        public double creixementDelPreuDelRebost = 1.5;
    }

    public class ReceptariDeCuina
    {
        public readonly List<DefIngredient> ingredients;
        public readonly List<DefPlat> plats;
        public readonly List<DefRang> rangs;
        public readonly ParametresDeCuina p;

        public ReceptariDeCuina(List<DefIngredient> ingredients, List<DefPlat> plats, List<DefRang> rangs, ParametresDeCuina p)
        {
            this.ingredients = ingredients ?? new List<DefIngredient>();
            this.plats = plats ?? new List<DefPlat>();
            this.rangs = rangs ?? new List<DefRang>();
            this.p = p ?? new ParametresDeCuina();
        }

        public bool EsIngredient(string id)
        {
            foreach (DefIngredient i in ingredients) if (i.id == id) return true;
            return false;
        }

        public DefPlat Plat(string id)
        {
            foreach (DefPlat d in plats) if (d.id == id) return d;
            return null;
        }

        // El que tarda una granota a caçar-lo amb el control al mig.
        public double SegonsDeCaca(string id)
        {
            foreach (DefIngredient i in ingredients)
                if (i.id == id) return i.segons > 0 ? i.segons : p.segonsPerIngredient;
            return p.segonsPerIngredient;
        }
    }

    // Les regles de la cuina: què es pot caçar a cada pantà, què està
    // desbloquejat, què val una comanda, com es generen i com avança la cua.
    public static class ModelDeCuina
    {
        // Un pantà (0 = el primer) d'un territori pot caçar aquest ingredient?
        public static bool Permes(DefIngredient i, int territori, int panta) =>
            territori > i.territori || (territori == i.territori && panta >= i.pantaMinim);

        // Es pot aconseguir amb els pantans comprats (es poden caçar a algun)?
        public static bool Desbloquejat(DefIngredient i, int territori, int pantansComprats) =>
            pantansComprats > 0 && Permes(i, territori, pantansComprats - 1);

        public static bool Desbloquejat(DefPlat plat, ReceptariDeCuina r, int territori, int comprats)
        {
            if (plat == null || plat.ingredients.Count == 0) return false;
            foreach ((string id, int _) in plat.ingredients)
            {
                bool trobat = false;
                foreach (DefIngredient i in r.ingredients)
                    if (i.id == id) { trobat = Desbloquejat(i, territori, comprats); break; }
                if (!trobat) return false;
            }
            return true;
        }

        // Els segons de feina que costa aconseguir una unitat: un ingredient,
        // el que tarda una granota a caçar-lo amb el control al mig; un plat,
        // els seus ingredients més el que tarda a cuinar-se.
        // Les gemes que val un temps de feina: per hores, arrodonit amunt, amb un mínim.
        public static int GemesDeTemps(double segons, double gemesPerHora, int minim)
        {
            if (!(segons > 0) || !(gemesPerHora > 0)) return 0;
            double g = Math.Ceiling(segons / 3600.0 * gemesPerHora);
            if (double.IsNaN(g) || g > int.MaxValue) return int.MaxValue;
            return Math.Max(minim, (int)g);
        }

        public static double SegonsDeFeina(ReceptariDeCuina r, string id)
        {
            if (r.EsIngredient(id)) return r.SegonsDeCaca(id);
            DefPlat plat = r.Plat(id);
            if (plat == null) return 0;
            double s = plat.segonsDeCuina;
            foreach ((string ing, int q) in plat.ingredients) s += q * r.SegonsDeCaca(ing);
            return s;
        }

        // Quants pantans comprats del territori poden caçar aquest ingredient.
        public static int PantansQueEnFan(DefIngredient i, int territori, int comprats)
        {
            int n = 0;
            for (int p = 0; p < comprats; p++) if (Permes(i, territori, p)) n++;
            return n;
        }

        // Quantes en demana una línia (tirada de 0 a 1). Com a Hay Day, de les
        // fàcils moltes i de les difícils i dels plats poques; i al principi,
        // amb un sol pantà que en fa, poques de totes:
        //   · fàcil (es caça en segonsMaximsDeFacil o menys): d'1 a 4 per pantà que en fa;
        //   · difícil: d'1 a 5, i no més que pantans que en fan;
        //   · plat: per feina, d'1 a 3.
        // Les fàcils, per pantà que en fa al tram 'tram' (0 = el primer).
        public static int QuantitatPerPantaFacil(ParametresDeCuina p, int tram)
        {
            int[] t = p.quantitatPerPantaFacilPerTram;
            if (t == null || t.Length == 0) return 1;
            return Math.Max(1, t[Math.Max(0, Math.Min(tram, t.Length - 1))]);
        }

        public static int Quantitat(double tirada, ReceptariDeCuina r, string id, bool plat, int pantansQueEnFan, int tram = 0)
        {
            tirada = Math.Max(0, Math.Min(0.999999, tirada));
            if (plat)
            {
                double feina = SegonsDeFeina(r, id);
                if (feina <= 0) return 1;
                double w = r.p.segonsMinimsPerLinia + tirada * Math.Max(0, r.p.segonsMaximsPerLinia - r.p.segonsMinimsPerLinia);
                return Math.Max(1, Math.Min(Math.Max(1, r.p.quantitatMaximaDePlat), (int)Math.Round(w / feina)));
            }
            int n = Math.Max(1, pantansQueEnFan);
            bool facil = r.SegonsDeCaca(id) <= r.p.segonsMaximsDeFacil;
            int maxim = facil
                ? Math.Min(r.p.quantitatMaxima, QuantitatPerPantaFacil(r.p, tram) * n)
                : Math.Min(r.p.quantitatMaximaDificil, n);
            return 1 + (int)Math.Floor(tirada * Math.Max(1, maxim));
        }

        // El que paga una comanda, en segons del que fa una granota: la feina
        // (els plats, per la prima) per k i pel rang.
        public static double SegonsDeRecompensa(ReceptariDeCuina r, IList<LiniaDeComanda> linies, int rang)
        {
            double feina = 0;
            foreach (LiniaDeComanda l in linies)
                if (l != null) feina += l.quantitat * SegonsDeFeina(r, l.id) * (r.Plat(l.id) != null ? r.p.primaDePlat : 1);
            double mult = rang >= 0 && rang < r.rangs.Count ? r.rangs[rang].multiplicador : 1;
            return feina * r.p.segonsDeProduccioPerSegonDeFeina * mult;
        }

        // ---------------------------------------------------------------
        // El rebost
        // ---------------------------------------------------------------

        public static int Capacitat(ParametresDeCuina p, int nivell) =>
            p.rebostInicial + p.rebostPerNivell * Math.Max(0, Math.Min(nivell, p.nivellsDelRebost));

        // El preu d'ampliar-lo des d'aquest nivell: uns minuts d'ingressos (de
        // referència), cada nivell més cars. -1 si ja és al màxim.
        public static double PreuDAmpliar(ParametresDeCuina p, int nivell, double ingressosPerSegon)
        {
            if (nivell >= p.nivellsDelRebost) return -1;
            return Math.Max(1, ingressosPerSegon * p.segonsDIngressosPerAmpliar * Math.Pow(p.creixementDelPreuDelRebost, nivell));
        }

        // Quantes comandes alhora segons els pantans comprats del territori.
        public static int Simultanies(ParametresDeCuina p, int comprats)
        {
            int n = 0;
            if (p.pantansPerClient != null) foreach (int x in p.pantansPerClient) if (comprats >= x) n++;
            return Math.Max(1, n);
        }

        // Una comanda nova amb el que es pot aconseguir al territori. Null si
        // encara no hi ha res desbloquejat.
        // capacitat: el rebost. Una comanda que no hi cap no es podria servir
        // mai: les línies més grans s'escurcen fins que hi cap.
        public static ComandaGuardada Generar(Random atzar, ReceptariDeCuina r, int territori, int comprats,
                                              int capacitat = int.MaxValue, int tram = 0, bool ambPlats = true)
        {
            var ingredients = new List<string>();
            foreach (DefIngredient i in r.ingredients) if (Desbloquejat(i, territori, comprats)) ingredients.Add(i.id);
            var plats = new List<string>();
            if (ambPlats) foreach (DefPlat d in r.plats) if (Desbloquejat(d, r, territori, comprats)) plats.Add(d.id);
            if (ingredients.Count == 0) return null;

            var c = new ComandaGuardada { activa = true };
            // Més sovint poques línies que moltes.
            int linies = 1 + (int)Math.Floor(Math.Pow(atzar.NextDouble(), 1.6) * r.p.liniesMaximes);
            linies = Math.Min(linies, ingredients.Count + plats.Count);
            var usats = new HashSet<string>();
            for (int n = 0; n < linies * 4 && c.linies.Count < linies; n++)
            {
                bool plat = plats.Count > 0 && atzar.NextDouble() < r.p.probabilitatDePlat;
                List<string> d = plat ? plats : ingredients;
                string id = d[atzar.Next(d.Count)];
                if (!usats.Add(id)) continue;
                int fan = 0;
                if (!plat) foreach (DefIngredient i in r.ingredients) if (i.id == id) { fan = PantansQueEnFan(i, territori, comprats); break; }
                c.linies.Add(new LiniaDeComanda { id = id, quantitat = Quantitat(atzar.NextDouble(), r, id, plat, fan, tram) });
            }

            var pesos = new float[r.rangs.Count];
            for (int i = 0; i < pesos.Length; i++) pesos[i] = r.rangs[i].pes;
            c.rang = pesos.Length > 0 ? ModelDeLArena.TriarPerPes(pesos, atzar.NextDouble()) : 0;
            int total = 0;
            foreach (LiniaDeComanda l in c.linies) total += l.quantitat;
            while (total > Math.Max(c.linies.Count, capacitat))
            {
                LiniaDeComanda gran = c.linies[0];
                foreach (LiniaDeComanda l in c.linies) if (l.quantitat > gran.quantitat) gran = l;
                gran.quantitat--;
                total--;
            }
            c.segonsDeRecompensa = SegonsDeRecompensa(r, c.linies, c.rang);
            return c;
        }

        // ---------------------------------------------------------------
        // La caça: cada granota fa diners o caça una mosca ingredient
        // ---------------------------------------------------------------

        // A què es dedica la granota k: "" = diners.
        public static string Assignacio(ControlDePanta c, int k) =>
            c == null || c.granotes == null || k < 0 || k >= c.granotes.Count || c.granotes[k] == null ? string.Empty : c.granotes[k];

        // Posa la granota k a fer diners ("") o a caçar una mosca.
        public static void Assignar(ControlDePanta c, int k, string id)
        {
            if (c == null || k < 0) return;
            c.granotes ??= new List<string>();
            while (c.granotes.Count <= k) c.granotes.Add(string.Empty);
            // Canviar de feina torna a començar la caça (el que ja ha portat, es queda).
            if (c.granotes[k] != (id ?? string.Empty)) Aturar(c, k);
            c.granotes[k] = id ?? string.Empty;
        }

        // Una partida d'abans (control i mosques triades): les granotes caçaven
        // les triades per torns si el control no era a tot diners. Un sol cop.
        public static void Migrar(ControlDePanta c, int granotes)
        {
            if (c == null || (c.granotes != null && c.granotes.Count > 0)) return;
            c.granotes ??= new List<string>();
            bool caçaven = c.ingredients > 0f && c.seleccionats != null && c.seleccionats.Count > 0;
            for (int k = 0; k < granotes; k++)
                c.granotes.Add(caçaven ? c.seleccionats[k % c.seleccionats.Count] : string.Empty);
            c.ingredients = 0f;
        }

        // Fracció de mosca per segon d'una granota que la caça: una cada segonsDeCaca.
        public static double Ritme(double segonsDeCaca) => segonsDeCaca <= 0 ? 0 : 1 / segonsDeCaca;

        // ---------------------------------------------------------------
        // La caça, per rellotge: la granota es queda al nenúfar el temps de la
        // mosca (corre també amb el joc tancat); la porta a la cistella i queda
        // en una bombolla fins que es recull. Com a molt una per granota: amb
        // la bombolla plena, espera.
        // ---------------------------------------------------------------

        private static void Preparar(ControlDePanta c, int k)
        {
            c.iniciUtc ??= new List<long>();
            c.pendents ??= new List<string>();
            while (c.iniciUtc.Count <= k) c.iniciUtc.Add(0);
            while (c.pendents.Count <= k) c.pendents.Add(string.Empty);
        }

        public static bool Comencada(ControlDePanta c, int k) =>
            c?.iniciUtc != null && k >= 0 && k < c.iniciUtc.Count && c.iniciUtc[k] != 0;

        public static void Comencar(ControlDePanta c, int k, DateTime ara)
        {
            if (c == null || k < 0) return;
            Preparar(c, k);
            c.iniciUtc[k] = ara.ToBinary();
        }

        // Torna a no haver començat (canvia de mosca, o ja l'ha portat).
        public static void Aturar(ControlDePanta c, int k)
        {
            if (!Comencada(c, k)) return;
            c.iniciUtc[k] = 0;
        }

        // On va la granota k (0 a 1) amb una mosca de 'segons'.
        public static double Progres(ControlDePanta c, int k, double segons, DateTime ara)
        {
            if (!Comencada(c, k)) return 0;
            if (segons <= 0) return 1;
            double s = (ara - DateTime.FromBinary(c.iniciUtc[k])).TotalSeconds;
            return Math.Max(0, Math.Min(1, s / segons));
        }

        public static double SegonsQueFalten(ControlDePanta c, int k, double segons, DateTime ara) =>
            Comencada(c, k) ? Math.Max(0, segons * (1 - Progres(c, k, segons, ara))) : segons;

        // Atura el rellotge d'una caça: l'inici es mou endavant aquests segons.
        public static void Endarrerir(ControlDePanta c, int k, double segons)
        {
            if (!Comencada(c, k) || segons <= 0) return;
            c.iniciUtc[k] = DateTime.FromBinary(c.iniciUtc[k]).AddSeconds(segons).ToBinary();
        }

        // Fa córrer el rellotge d'una caça més de pressa: l'inici es mou enrere.
        public static void Avancar(ControlDePanta c, int k, double segons)
        {
            if (!Comencada(c, k) || segons <= 0) return;
            c.iniciUtc[k] = DateTime.FromBinary(c.iniciUtc[k]).AddSeconds(-segons).ToBinary();
        }

        // Acabar-la ara (anunci o gemes).
        public static void Acabar(ControlDePanta c, int k, double segons, DateTime ara)
        {
            if (c == null || k < 0) return;
            Preparar(c, k);
            c.iniciUtc[k] = ara.AddSeconds(-Math.Max(0, segons)).ToBinary();
        }

        // La bombolla de la granota k: el que ha portat i encara no s'ha recollit ("" = res).
        public static string Pendent(ControlDePanta c, int k) =>
            c?.pendents != null && k >= 0 && k < c.pendents.Count && c.pendents[k] != null ? c.pendents[k] : string.Empty;

        public static void PosarPendent(ControlDePanta c, int k, string id)
        {
            if (c == null || k < 0) return;
            Preparar(c, k);
            c.pendents[k] = id ?? string.Empty;
        }

        // Es pot servir amb el que hi ha a l'inventari?
        public static bool PotServir(DadesDeCuina d, ComandaGuardada c)
        {
            if (c == null || !c.activa) return false;
            foreach (LiniaDeComanda l in c.linies) if (l != null && d.Quantitat(l.id) < l.quantitat) return false;
            return true;
        }

        // Treu el que ja no existeix al joc (un ingredient o plat que s'ha tret o
        // substituït): del rebost, de la cua, de les granotes i les comandes
        // que en demanen (aquest lloc torna a esperar-ne una de nova).
        // Les coses que han canviat de nom (la mosca d'ou substitueix la
        // vermella; la torrada, la broqueta): el que en tenies passa a la nova.
        public static readonly Dictionary<string, string> NomsNous = new Dictionary<string, string>
        {
            ["ing_vermella"] = "ing_ou",
            ["plat_broqueta"] = "plat_torrada",
        };

        public static void Reanomenar(DadesDeCuina d, IDictionary<string, string> noms)
        {
            if (d == null || noms == null) return;
            string Nou(string id) => id != null && noms.TryGetValue(id, out string n) ? n : id;
            var velles = d.inventari.FindAll(q => q != null && q.id != null && noms.ContainsKey(q.id));
            d.inventari.RemoveAll(q => velles.Contains(q));
            foreach (QuantitatGuardada q in velles) d.Sumar(Nou(q.id), q.quantitat);
            for (int i = 0; i < d.cua.Count; i++) d.cua[i] = Nou(d.cua[i]);
            foreach (ControlDePanta c in d.pantans)
            {
                if (c == null) continue;
                if (c.granotes != null) for (int k = 0; k < c.granotes.Count; k++) c.granotes[k] = Nou(c.granotes[k]);
                if (c.pendents != null) for (int k = 0; k < c.pendents.Count; k++) c.pendents[k] = Nou(c.pendents[k]);
                if (c.seleccionats != null) for (int k = 0; k < c.seleccionats.Count; k++) c.seleccionats[k] = Nou(c.seleccionats[k]);
            }
            foreach (ComandaGuardada c in d.comandes)
                if (c?.linies != null)
                    foreach (LiniaDeComanda l in c.linies)
                        if (l != null) l.id = Nou(l.id);
        }

        public static void Netejar(DadesDeCuina d, ReceptariDeCuina r)
        {
            bool Existeix(string id) => !string.IsNullOrEmpty(id) && (r.EsIngredient(id) || r.Plat(id) != null);
            d.inventari.RemoveAll(q => q == null || !Existeix(q.id));
            d.cua.RemoveAll(id => !Existeix(id));
            foreach (ControlDePanta c in d.pantans)
                if (c?.granotes != null)
                    for (int k = 0; k < c.granotes.Count; k++)
                        if (!string.IsNullOrEmpty(c.granotes[k]) && !r.EsIngredient(c.granotes[k])) c.granotes[k] = string.Empty;
            foreach (ControlDePanta c in d.pantans)
                if (c?.pendents != null)
                    for (int k = 0; k < c.pendents.Count; k++)
                        if (!string.IsNullOrEmpty(c.pendents[k]) && !r.EsIngredient(c.pendents[k])) c.pendents[k] = string.Empty;
            foreach (ComandaGuardada c in d.comandes)
            {
                if (c == null || !c.activa || c.linies.TrueForAll(l => l != null && Existeix(l.id))) continue;
                c.activa = false;
                c.linies.Clear();
                c.properaUtc = 0;
            }
        }

        // El que falta per poder-la servir: (què, quants).
        public static List<(string id, int falta)> QueFalta(DadesDeCuina d, ComandaGuardada c)
        {
            var l = new List<(string, int)>();
            if (c == null) return l;
            foreach (LiniaDeComanda li in c.linies)
            {
                if (li == null) continue;
                int falta = li.quantitat - d.Quantitat(li.id);
                if (falta > 0) l.Add((li.id, falta));
            }
            return l;
        }

        // Els segons de feina que costaria aconseguir el que falta.
        public static double FeinaQueFalta(ReceptariDeCuina r, DadesDeCuina d, ComandaGuardada c)
        {
            double s = 0;
            foreach ((string id, int falta) in QueFalta(d, c)) s += falta * SegonsDeFeina(r, id);
            return s;
        }

        public static bool Servir(DadesDeCuina d, ComandaGuardada c)
        {
            if (!PotServir(d, c)) return false;
            foreach (LiniaDeComanda l in c.linies) if (l != null) d.Sumar(l.id, -l.quantitat);
            return true;
        }

        // Afegeix fins a omplir la capacitat. Torna quants hi han cabut.
        public static int Afegir(DadesDeCuina d, string id, int n, int capacitat)
        {
            int cap = Math.Max(0, Math.Min(n, capacitat - d.Total));
            if (cap > 0) d.Sumar(id, cap);
            return cap;
        }

        public static bool TeElsIngredients(DadesDeCuina d, DefPlat plat)
        {
            if (plat == null) return false;
            foreach ((string id, int q) in plat.ingredients) if (d.Quantitat(id) < q) return false;
            return true;
        }

        // Posa un plat a la cua: se'n treuen ja els ingredients.
        public static bool Encuar(DadesDeCuina d, DefPlat plat, int cuaMaxima, DateTime ara)
        {
            if (plat == null || d.cua.Count >= cuaMaxima || !TeElsIngredients(d, plat)) return false;
            foreach ((string id, int q) in plat.ingredients) d.Sumar(id, -q);
            if (d.cua.Count == 0) d.iniciDeLaCuaUtc = ara.ToBinary();
            d.cua.Add(plat.id);
            return true;
        }

        // Treu un plat de la cua i torna els ingredients.
        // El primer (el que ja es cuina) no es pot treure: només els que esperen.
        // Treu el plat i de la cua i torna els ingredients al rebost, fins on
        // hi càpiguen (els que no, es perden: PerdutsEnDesencuar).
        public static bool Desencuar(DadesDeCuina d, ReceptariDeCuina r, int index, DateTime ara, int capacitat = int.MaxValue)
        {
            if (index <= 0 || index >= d.cua.Count) return false;
            DefPlat plat = r.Plat(d.cua[index]);
            if (plat != null)
            {
                int lloc = Math.Max(0, capacitat - d.Total);
                foreach ((string id, int q) in plat.ingredients)
                {
                    int cap = Math.Min(q, lloc);
                    lloc -= cap;
                    if (cap > 0) d.Sumar(id, cap);
                }
            }
            d.cua.RemoveAt(index);
            return true;
        }

        // El que es perdria en treure'l: els ingredients que no caben al rebost.
        public static List<(string id, int quants)> PerdutsEnDesencuar(DadesDeCuina d, ReceptariDeCuina r, int index, int capacitat)
        {
            var l = new List<(string, int)>();
            if (index <= 0 || index >= d.cua.Count) return l;
            DefPlat plat = r.Plat(d.cua[index]);
            if (plat == null) return l;
            int lloc = Math.Max(0, capacitat - d.Total);
            foreach ((string id, int q) in plat.ingredients)
            {
                int cap = Math.Min(q, lloc);
                lloc -= cap;
                if (q > cap) l.Add((id, q - cap));
            }
            return l;
        }

        // Els plats que ja haurien d'estar fets: van a l'inventari. Torna quants.
        public static int AvancarLaCua(DadesDeCuina d, ReceptariDeCuina r, DateTime ara)
        {
            int fets = 0;
            DateTime inici = d.iniciDeLaCuaUtc != 0 ? DateTime.FromBinary(d.iniciDeLaCuaUtc) : ara;
            while (d.cua.Count > 0)
            {
                DefPlat plat = r.Plat(d.cua[0]);
                double segons = plat != null ? plat.segonsDeCuina : 0;
                if ((ara - inici).TotalSeconds < segons) break;
                inici = inici.AddSeconds(segons);
                if (plat != null) d.Sumar(plat.id, 1);
                d.cua.RemoveAt(0);
                fets++;
            }
            d.iniciDeLaCuaUtc = (d.cua.Count > 0 ? inici : ara).ToBinary();
            return fets;
        }

        // Fins on va el primer plat de la cua (0 a 1).
        public static double ProgresDelPrimer(DadesDeCuina d, ReceptariDeCuina r, DateTime ara)
        {
            if (d.cua.Count == 0) return 0;
            DefPlat plat = r.Plat(d.cua[0]);
            if (plat == null || plat.segonsDeCuina <= 0) return 1;
            double s = (ara - DateTime.FromBinary(d.iniciDeLaCuaUtc)).TotalSeconds;
            return Math.Max(0, Math.Min(1, s / plat.segonsDeCuina));
        }

        // Els plats que demanen les comandes actives i encara falten (restant
        // els que ja tens i els que ja són a la cua).
        public static List<string> PlatsQueFalten(DadesDeCuina d, ReceptariDeCuina r)
        {
            var calen = new Dictionary<string, int>();
            foreach (ComandaGuardada c in d.comandes)
            {
                if (c == null || !c.activa) continue;
                foreach (LiniaDeComanda l in c.linies)
                    if (l != null && r.Plat(l.id) != null)
                        calen[l.id] = (calen.TryGetValue(l.id, out int n) ? n : 0) + l.quantitat;
            }
            var falten = new List<string>();
            foreach (KeyValuePair<string, int> kv in calen)
            {
                int tinc = d.Quantitat(kv.Key);
                foreach (string s in d.cua) if (s == kv.Key) tinc++;
                for (int i = tinc; i < kv.Value; i++) falten.Add(kv.Key);
            }
            return falten;
        }

        // Cada lloc de comanda: si és buit i ja toca, una de nova; si n'hi ha
        // de més (no hauria de passar) o en falten, s'ajusta. Torna si ha canviat res.
        // tram: el del jugador al territori (el del darrer pantà comprat).
        // ---------------------------------------------------------------
        // Les comandes fixes de la guia: les primeres (blat x1, x2, x2) i la
        // del pa. Una de rebutjada torna a sortir; una de servida, no.
        // ---------------------------------------------------------------

        public class ComandaFixa
        {
            public string id;
            public int quantitat;
            public ComandaFixa(string id, int quantitat) { this.id = id; this.quantitat = quantitat; }
        }

        // La següent fixa que toca (índex a 'fixes'), o -1: la primera que ni
        // s'ha servit ni és ja a un lloc. 'disponibles': les que ja poden sortir.
        public static int SeguentFixa(DadesDeCuina d, IList<bool> disponibles)
        {
            for (int i = 0; i < disponibles.Count; i++)
            {
                if (!disponibles[i] || d.guiadesFetes.Contains(i + 1)) continue;
                bool hiEs = false;
                foreach (ComandaGuardada c in d.comandes) if (c != null && c.activa && c.guiada == i + 1) hiEs = true;
                if (!hiEs) return i;
            }
            return -1;
        }

        public static ComandaGuardada Fixa(ReceptariDeCuina r, int index, ComandaFixa f)
        {
            var c = new ComandaGuardada { activa = true, guiada = index + 1, rang = Math.Min(2, Math.Max(0, r.rangs.Count - 1)) };
            c.linies.Add(new LiniaDeComanda { id = f.id, quantitat = f.quantitat });
            c.segonsDeRecompensa = SegonsDeRecompensa(r, c.linies, c.rang);
            return c;
        }

        public static bool OmplirComandes(DadesDeCuina d, ReceptariDeCuina r, int territori, int comprats,
                                          DateTime ara, double segonsPerNova, Random atzar, int tram = 0,
                                          IList<ComandaFixa> fixes = null, IList<bool> fixesDisponibles = null, bool ambPlats = true)
        {
            bool canvi = false;
            int volen = Simultanies(r.p, comprats);
            while (d.comandes.Count < volen)
            {
                // Les places noves també tarden a omplir-se (la primera, no).
                d.comandes.Add(new ComandaGuardada
                {
                    activa = false,
                    properaUtc = (d.comandes.Count == 0 ? ara : ara.AddSeconds(segonsPerNova)).ToBinary(),
                });
                canvi = true;
            }
            foreach (ComandaGuardada c in d.comandes)
            {
                if (c == null || c.activa) continue;
                if (c.properaUtc != 0 && DateTime.FromBinary(c.properaUtc) > ara) continue;
                int fixa = fixes != null && fixesDisponibles != null ? SeguentFixa(d, fixesDisponibles) : -1;
                ComandaGuardada nova = fixa >= 0 ? Fixa(r, fixa, fixes[fixa])
                    : Generar(atzar, r, territori, comprats, Capacitat(r.p, d.nivellDelRebost), tram, ambPlats);
                if (nova == null) continue;
                c.activa = true;
                c.numero = ++d.numeroDeComanda;
                c.rang = nova.rang;
                c.linies = nova.linies;
                c.segonsDeRecompensa = nova.segonsDeRecompensa;
                c.guiada = nova.guiada;
                canvi = true;
            }
            return canvi;
        }
    }
}
