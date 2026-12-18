using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFrogs.Game
{
    public enum Idioma { English, Espanol, Catala }

    // Un text en els tres idiomes, per a les dades (el nom d'un país...).
    [Serializable]
    public struct TextTraduit
    {
        public string angles;
        public string castella;
        public string catala;

        // Si falta la traducció, l'anglès; si tampoc n'hi ha, el que hi hagi.
        public string Text
        {
            get
            {
                string t = Textos.Actual == Idioma.Espanol ? castella
                         : Textos.Actual == Idioma.Catala ? catala : angles;
                if (!string.IsNullOrEmpty(t)) return t;
                if (!string.IsNullOrEmpty(angles)) return angles;
                return !string.IsNullOrEmpty(catala) ? catala : castella ?? string.Empty;
            }
        }
    }

    // Tots els textos que el codi ensenya al jugador, en anglès (la base),
    // castellà i català. L'idioma es desa a PlayerPrefs: és de qui juga, no
    // de la partida, i no s'esborra en reiniciar.
    //
    // Els textos fixos de l'escena (UPGRADE, Hire Boss...) també surten
    // d'aquí, amb el component TextLocalitzat i la seva clau.
    public static class Textos
    {
        private const string ClauDePreferencies = "IdleFrogs.Idioma";
        private static bool _carregat;
        private static Idioma _actual = Idioma.English;

        public static event Action EnCanviDIdioma;

        public static Idioma Actual
        {
            get
            {
                if (!_carregat)
                {
                    _carregat = true;
                    int i = PlayerPrefs.GetInt(ClauDePreferencies, (int)Idioma.English);
                    _actual = Enum.IsDefined(typeof(Idioma), i) ? (Idioma)i : Idioma.English;
                }
                return _actual;
            }
        }

        // Com es diu cada idioma en el seu propi idioma (per al desplegable).
        public static readonly string[] NomsDelsIdiomes = { "English", "Español", "Català" };

        public static void Canviar(Idioma idioma)
        {
            if (_carregat && idioma == _actual) return;
            _carregat = true;
            _actual = idioma;
            PlayerPrefs.SetInt(ClauDePreferencies, (int)idioma);
            PlayerPrefs.Save();
            EnCanviDIdioma?.Invoke();
        }

        // Per als tests: canvia l'idioma sense desar-lo a les preferències.
        public static void EstablirPerAProves(Idioma idioma)
        {
            _carregat = true;
            _actual = idioma;
        }

        // El text d'una clau. Si la clau no existeix, la mateixa clau: es veu
        // de seguida que falta.
        public static string T(string clau)
        {
            if (clau != null && Taula.TryGetValue(clau, out string[] t))
            {
                string s = t[(int)Actual];
                return string.IsNullOrEmpty(s) ? t[0] : s;
            }
            return clau ?? string.Empty;
        }

        public static string F(string clau, params object[] valors) => string.Format(T(clau), valors);

        public static bool Existeix(string clau) => clau != null && Taula.ContainsKey(clau);
        public static IEnumerable<KeyValuePair<string, string[]>> Totes => Taula;

        //                                    English                     Español                       Català
        private static readonly Dictionary<string, string[]> Taula = new Dictionary<string, string[]>
        {
            // ---- Unitats ----
            ["unitat.panta"]          = new[] { "Swamp {0}",                "Pantano {0}",                "Pantà {0}" },
            ["unitat.tren"]           = new[] { "Train & station",          "Tren y estación",            "Tren i estació" },
            ["unitat.restaurant"]     = new[] { "Restaurant",               "Restaurante",                "Restaurant" },
            ["titol.panta"]           = new[] { "Swamp stats",              "Estadísticas del pantano",   "Estadístiques del pantà" },
            ["titol.tren"]            = new[] { "Train stats",              "Estadísticas del tren",      "Estadístiques del tren" },
            ["titol.restaurant"]      = new[] { "Restaurant stats",         "Estadísticas del restaurante", "Estadístiques del restaurant" },

            // ---- Estadístiques ----
            ["stat.produccio_total"]  = new[] { "Total production",         "Producción total",           "Producció total" },
            ["stat.transport_total"]  = new[] { "Total transport",          "Transporte total",           "Transport total" },
            ["stat.venda_total"]      = new[] { "Total sales",              "Ventas totales",             "Venda total" },
            ["stat.velocitat"]        = new[] { "Speed",                    "Velocidad",                  "Velocitat" },
            ["stat.granotes"]         = new[] { "Frogs",                    "Ranas",                      "Nombre de granotes" },
            ["stat.recollecio"]       = new[] { "Catching speed",           "Velocidad de captura",       "Velocitat recol·lecció" },
            ["stat.capacitat"]        = new[] { "Capacity",                 "Capacidad",                  "Capacitat" },
            ["stat.carrega"]          = new[] { "Loading & unloading",      "Carga y descarga",           "Càrrega i descàrrega" },
            ["stat.clients"]          = new[] { "Customers",                "Clientes",                   "Clients" },
            ["stat.per_client"]       = new[] { "Per customer",             "Por cliente",                "Per client" },
            ["stat.temps_menjar"]     = new[] { "Eating time",              "Tiempo de comida",           "Temps de menjar" },

            // ---- Panell de millora ----
            ["millora.diners"]        = new[] { "Cash: {0}",                "Dinero: {0}",                "Diners: {0}" },
            ["millora.max"]           = new[] { "MAX",                      "MÁX",                        "MÀX" },
            ["millora.nivell"]        = new[] { "Level {0}/{1}",            "Nivel {0}/{1}",              "Nivell {0}/{1}" },
            ["millora.boost"]         = new[] { "Boost at lvl {0}",         "Mejora al nivel {0}",        "Millora al nivell {0}" },
            ["millora.recompensa"]    = new[] { "Reward at lvl {0}",        "Recompensa al nivel {0}",    "Recompensa al nivell {0}" },
            ["millora.tots_boosts"]   = new[] { "All boosts reached",       "Todas las mejoras logradas", "Totes les millores assolides" },

            // ---- Encarregats ----
            ["enc.cap"]               = new[] { "No boss",                  "Sin encargado",              "Sense encarregat" },
            ["enc.durada"]            = new[] { "Effect: {0}",              "Efecto: {0}",                "Efecte: {0}" },
            ["enc.recarrega"]         = new[] { "Recharge: {0}",            "Recarga: {0}",               "Recàrrega: {0}" },
            ["enc.passiu"]            = new[] { "Passive: {0}",             "Pasiva: {0}",                "Passiva: {0}" },
            ["enc.actiu"]             = new[] { "Active: {0}",              "Activa: {0}",                "Activa: {0}" },
            ["enc.contractat"]        = new[] { "You hired {0} · {1}",      "Has contratado a {0} · {1}", "Has contractat {0} · {1}" },
            ["raresa.comu"]           = new[] { "Common",                   "Común",                      "Comú" },
            ["raresa.rar"]            = new[] { "Rare",                     "Raro",                       "Rar" },
            ["raresa.epic"]           = new[] { "Epic",                     "Épico",                      "Èpic" },
            ["raresa.llegendari"]     = new[] { "Legendary",                "Legendario",                 "Llegendari" },
            ["eix.velocitat"]         = new[] { "Speed",                    "Velocidad",                  "Velocitat" },
            ["eix.velocitat.curt"]    = new[] { "Spd",                      "Vel",                        "Vel" },
            ["eix.recollir"]          = new[] { "Catching speed",           "Velocidad de captura",       "Velocitat de recol·lecció" },
            ["eix.recollir.curt"]     = new[] { "Catch",                    "Captura",                    "Recol" },
            ["eix.carregar"]          = new[] { "Loading speed",            "Velocidad de carga",         "Velocitat de càrrega" },
            ["eix.carregar.curt"]     = new[] { "Load",                     "Carga",                      "Càrrega" },
            ["eix.menjar"]            = new[] { "Eating speed",             "Velocidad al comer",         "Velocitat de menjar" },
            ["eix.menjar.curt"]       = new[] { "Eat",                      "Comer",                      "Menjar" },
            ["eix.capacitat"]         = new[] { "Capacity",                 "Capacidad",                  "Capacitat" },
            ["eix.capacitat.curt"]    = new[] { "Cap",                      "Cap",                        "Cap" },
            ["eix.per_client"]        = new[] { "Cash per customer",        "Dinero por cliente",         "Diners per client" },
            ["eix.per_client.curt"]   = new[] { "Cust",                     "Cliente",                    "Client" },
            ["eix.cost"]              = new[] { "Upgrade cost",             "Coste de mejora",            "Cost de millora" },
            ["eix.cost.curt"]         = new[] { "cost",                     "coste",                      "cost" },

            // ---- Mapa ----
            ["mapa.ciutat"]           = new[] { "Market town",              "Ciudad comercial",           "Ciutat comercial" },
            ["mapa.missions"]         = new[] { "Daily missions",           "Misiones diarias",           "Missions diàries" },
            ["mapa.esdeveniments"]    = new[] { "Events",                   "Eventos",                    "Esdeveniments" },
            ["mapa.prestigi"]         = new[] { "Prestige",                 "Prestigio",                  "Prestigi" },
            ["mapa.inventari"] = new[] { "Inventory", "Inventario", "Inventari" },
            ["mapa.territori_abans"]  = new[] { "Buy {0} first", "Compra antes {0}", "Compra abans {0}" },
            ["mapa.territori_des_de"] = new[] { "Buy it from {0}: it's paid with its money", "Cómpralo desde {0}: se paga con su moneda", "Compra'l des de {0}: es paga amb la seva moneda" },
            ["panta.diners"] = new[] { "Money x{0}", "Dinero x{0}", "Diners x{0}" },
            ["panta.ingredients"] = new[] { "Ingredients x{0}", "Ingredientes x{0}", "Ingredients x{0}" },
            ["panta.sense_ingredients"] = new[] { "No ingredients", "Sin ingredientes", "Sense ingredients" },
            ["panta.des_del"] = new[] { "From swamp {0}", "Desde el pantano {0}", "Des del pantà {0}" },
            ["panta.diners_fila"] = new[] { "Money", "Dinero", "Diners" },
            ["panta.a_diners"] = new[] { "{0}/{1} frogs", "{0}/{1} ranas", "{0}/{1} granotes" },
            ["panta.sempre_diners"] = new[] { "Always money", "Siempre dinero", "Sempre diners" },
            ["panta.granotes"] = new[] { "Frogs", "Ranas", "Granotes" },
            ["panta.nivell_granota"] = new[] { "Level {0}", "Nivel {0}", "Nivell {0}" },
            ["panta.ajuda"] = new[] { "Drag a frog onto a row (or tap the frog, then the row)", "Arrastra una rana a una fila (o toca la rana y luego la fila)", "Arrossega una granota a una fila (o toca la granota i després la fila)" },
            ["panta.mes_diners"] = new[] { "More money", "Más dinero", "Més diners" },
            ["panta.mes_ingredients"] = new[] { "More ingredients", "Más ingredientes", "Més ingredients" },
            ["panta.mosques"] = new[] { "Flies to catch", "Moscas que caza", "Mosques que caça" },
            ["panta.mosques_n"] = new[] { "Flies to catch: {0}/{1} (1 per frog)", "Moscas que caza: {0}/{1} (1 por rana)", "Mosques que caça: {0}/{1} (1 per granota)" },
            ["panta.rebost_ple"] = new[] { "Pantry full", "Despensa llena", "Rebost ple" },
            ["cuina.titol"] = new[] { "Kitchen", "Cocina", "Cuina" },
            ["cuina.receptes"] = new[] { "Recipes", "Recetas", "Receptes" },
            ["cuina.cua_titol"] = new[] { "Cooking", "Cocinando", "Cuinant" },
            ["cuina.rebost"] = new[] { "Pantry", "Despensa", "Rebost" },
            ["cuina.cua"] = new[] { "Queue {0}/{1}", "Cola {0}/{1}", "Cua {0}/{1}" },
            ["cuina.inventari"] = new[] { "{0}/{1}", "{0}/{1}", "{0}/{1}" },
            ["cuina.per_comandes"] = new[] { "Cook for orders", "Cocinar pedidos", "Cuinar les comandes" },
            ["cuina.bloquejat"] = new[] { "Unlocks later", "Se desbloquea más adelante", "Es desbloqueja més endavant" },
            ["cuina.ja_es_cuina"] = new[] { "It's already cooking", "Ya se está cocinando", "Ja s'està cuinant" },
            ["cuina.cua_plena"] = new[] { "The queue is full", "La cola está llena", "La cua és plena" },
            ["cuina.falten"] = new[] { "Missing ingredients", "Faltan ingredientes", "Falten ingredients" },
            ["cuina.posats"] = new[] { "{0} dishes queued", "{0} platos en cola", "{0} plats a la cua" },
            ["cuina.res_per_cuinar"] = new[] { "Nothing to cook for the orders", "Nada que cocinar para los pedidos", "Res per cuinar per a les comandes" },
            ["cuina.arrossega"] = new[] { "Tap or drag a recipe here", "Toca o arrastra una receta aquí", "Toca o arrossega una recepta aquí" },
            ["comandes.titol"] = new[] { "Orders", "Pedidos", "Comandes" },
            ["comandes.servir"] = new[] { "Serve", "Servir", "Servir" },
            ["comandes.cuina"] = new[] { "Kitchen", "Cocina", "Cuina" },
            ["comandes.nova_en"] = new[] { "New order in {0}", "Nuevo pedido en {0}", "Nova comanda en {0}" },
            ["comandes.rebutjar"] = new[] { "Reject order", "Rechazar pedido", "Rebutjar la comanda" },
            ["comandes.falta_titol"] = new[] { "Missing items", "Te falta", "Et falta" },
            ["comandes.falta_text"] = new[] { "You need this to complete the order:", "Te falta esto para completar el pedido:", "Et falta això per completar la comanda:" },
            ["caca.titol"] = new[] { "Finish now", "Acabar ahora", "Acabar ara" },
            ["caca.text"] = new[] { "Your frog is catching a {0}. Finish it now?", "Tu rana está cazando una {0}. ¿Acabar ahora?", "La teva granota està caçant una {0}. Acabar-la ara?" },
            ["caca.auto"] = new[] { "Auto collect", "Recoger solo", "Recollir sol" },
            ["restaurant.titol"] = new[] { "Repair the restaurant", "Reparar el restaurante", "Reparar el restaurant" },
            ["restaurant.text"] = new[] { "Repair the restaurant for {0}? You'll be able to cook in its kitchen.", "¿Reparar el restaurante por {0}? Podrás cocinar en su cocina.", "Reparar el restaurant per {0}? Podràs cuinar a la seva cuina." },
            ["restaurant.cartell"] = new[] { "Repair\n{0}", "Reparar\n{0}", "Reparar\n{0}" },
            ["comandes.enviar"] = new[] { "Send", "Enviar", "Enviar" },
            ["comandes.descartar"] = new[] { "Discard", "Descartar", "Descartar" },
            ["comandes.rang"] = new[] { "Rank {0} · x{1}", "Rango {0} · x{1}", "Rang {0} · x{1}" },
            ["comandes.cap"] = new[] { "No order selected", "Ningún pedido seleccionado", "Cap comanda triada" },
            ["comandes.rebutjar_text"] = new[] { "Reject this order? The next one will take a while to arrive", "¿Rechazar este pedido? El siguiente tardará un rato en llegar", "Rebutjar aquesta comanda? La següent tardarà una estona a arribar" },
            ["rebost.ampliar"] = new[] { "+{0} · {1}", "+{0} · {1}", "+{0} · {1}" },
            ["rebost.ple_titol"] = new[] { "Pantry full", "Despensa llena", "Rebost ple" },
            ["rebost.ple_text"] = new[] { "Your frogs can't store anything else. Expand the pantry to {0} for {1}?", "Tus ranas ya no pueden guardar nada más. ¿Ampliar la despensa a {0} por {1}?", "Les granotes ja no poden guardar res més. Ampliar el rebost a {0} per {1}?" },
            ["rebost.maxim"] = new[] { "Max", "Máximo", "Màxim" },
            ["rebost.titol"] = new[] { "Expand pantry", "Ampliar la despensa", "Ampliar el rebost" },
            ["rebost.text"] = new[] { "Expand the pantry to {0} for {1}", "Ampliar la despensa a {0} por {1}", "Ampliar el rebost a {0} per {1}" },
            ["inventari.titol"] = new[] { "Inventory · {0}", "Inventario · {0}", "Inventari · {0}" },
            ["inventari.mosques"] = new[] { "Flies", "Moscas", "Mosques" },
            ["inventari.plats"] = new[] { "Food", "Comidas", "Menjar" },
            ["inventari.materials"] = new[] { "Materials", "Materiales", "Materials" },
            ["inventari.objectes"] = new[] { "Items", "Objetos", "Objectes" },
            ["inventari.buit_plats"] = new[] { "No food yet: cook it in the kitchen", "Aún no hay comida: cocínala en la cocina", "Encara no hi ha menjar: cuina'l a la cuina" },
            ["inventari.buit_materials"] = new[] { "No materials yet", "Aún no tienes materiales", "Encara no tens materials" },
            ["inventari.buit_objectes"] = new[] { "No items yet: look in the shop", "Aún no tienes objetos: mira en la tienda", "Encara no tens objectes: mira a la botiga" },
            ["inventari.multiplicador"] = new[] { "Income x{0} · {1}", "Ingresos x{0} · {1}", "Ingressos x{0} · {1}" },
            ["inventari.x2"] = new[] { "Income x2 (permanent)", "Ingresos x2 (permanente)", "Ingressos x2 (permanent)" },
            ["inventari.sense_anuncis"] = new[] { "No ads", "Sin anuncios", "Sense anuncis" },
            ["inventari.offline_x2"] = new[] { "Offline x2", "Offline x2", "Offline x2" },
            ["inventari.pase"] = new[] { "Pass · {0} days", "Pase · {0} días", "Passi · {0} dies" },
            ["inventari.buit"] = new[] { "Nothing yet: set your swamps to catch ingredients", "Aún nada: pon tus pantanos a cazar ingredientes", "Encara res: posa els pantans a caçar ingredients" },
            ["mapa.recerca"] = new[] { "Research", "Investigación", "Recerca" },
            ["mapa.arena"] = new[] { "Arena", "Arena", "Arena" },
            ["anunci.xn"] = new[] { "x{0} Video", "x{0} Vídeo", "x{0} Vídeo" },
            ["rec.ticket_comu"] = new[] { "{0} common tickets", "{0} tickets comunes", "{0} tickets comuns" },
            ["rec.ticket_premium"] = new[] { "{0} premium tickets", "{0} tickets prémium", "{0} tickets prèmium" },
            ["recerca.titol"] = new[] { "RESEARCH", "INVESTIGACIÓN", "RECERCA" },
            ["recerca.cal"] = new[] { "Requires: {0}", "Requiere: {0}", "Cal abans: {0}" },
            ["recerca.bloquejat"] = new[] { "Locked", "Bloqueado", "Bloquejat" },
            ["recerca.investigar"] = new[] { "Research", "Investigar", "Investigar" },
            ["recerca.maxim"] = new[] { "MAX", "MÁX", "MÀXIM" },
            ["arena.lluitadors"] = new[] { "Fighters", "Luchadores", "Lluitadors" },
            ["arena.gacha"] = new[] { "Summon", "Invocar", "Invocar" },
            ["arena.nivell"] = new[] { "Lv {0}", "Nv {0}", "Nv {0}" },
            ["arena.dany"] = new[] { "{0} dmg/s", "{0} daño/s", "{0} dany/s" },
            ["arena.al_panta"] = new[] { "In swamp {0}", "En el pantano {0}", "Al pantà {0}" },
            ["arena.maxim"] = new[] { "MAX", "MÁX", "MÀXIM" },
            ["arena.millorar"] = new[] { "Upgrade {0}", "Mejorar {0}", "Millorar {0}" },
            ["arena.regen"] = new[] { "Regen +{0}/s", "Regenera +{0}/s", "Regenera +{0}/s" },
            ["arena.mort"] = new[] { "Defeated!", "¡Derrotado!", "Derrotat!" },
            ["arena.sense_lluitador"] = new[] { "Place a fighter", "Pon un luchador", "Posa-hi un lluitador" },
            ["arena.impossible"] = new[] { "Can't win", "Imposible", "Impossible" },
            ["arena.mata_en"] = new[] { "Wins in {0}", "Gana en {0}", "Guanya en {0}" },
            ["arena.no_arriba"] = new[] { "Needs {0} (too slow)", "Necesita {0} (no llega)", "Necessita {0} (no hi arriba)" },
            ["arena.assignar"] = new[] { "Tap to assign", "Toca para asignar", "Toca per assignar" },
            ["arena.triar_per"] = new[] { "Choose for swamp {0}", "Elige para el pantano {0}", "Tria per al pantà {0}" },
            ["arena.buit"] = new[] { "No fighters yet: summon some!", "Aún no tienes: ¡invoca alguno!", "Encara no en tens: invoca'n!" },
            ["arena.treure"] = new[] { "Remove", "Quitar", "Treure" },
            ["arena.tickets_comuns"] = new[] { "Common tickets: {0}", "Tickets comunes: {0}", "Tickets comuns: {0}" },
            ["arena.tickets_premium"] = new[] { "Premium tickets: {0}", "Tickets prémium: {0}", "Tickets prèmium: {0}" },
            ["arena.sense_tickets"] = new[] { "Not enough tickets", "No tienes tickets suficientes", "No tens prou tickets" },
            ["arena.punts"] = new[] { "Research {0}", "Investigación {0}", "Recerca {0}" },
            ["arena.tickets"] = new[] { "Tickets {0} · {1}", "Tickets {0} · {1}", "Tickets {0} · {1}" },
            ["arena.cicle"] = new[] { "New bosses in {0}", "Bosses nuevos en {0}", "Bosses nous en {0}" },
            ["arena.refresc_gratis"] = new[] { "Free refresh ({0})", "Refresh gratis ({0})", "Refresc gratis ({0})" },
            ["arena.refresc_gemes"] = new[] { "Refresh {0}", "Refresh {0}", "Refrescar {0}" },
            ["arena.refrescar"] = new[] { "Refresh", "Refrescar", "Refrescar" },
            ["arena.refrescar_text"] = new[] { "New bosses now for {0}? Unfinished fights are lost", "¿Bosses nuevos ahora por {0}? Se pierde lo que quede a medias", "Bosses nous ara per {0}? Es perd el que quedi a mitges" },
            ["arena.boss_mort"] = new[] { "{0} defeated! +{1} research", "¡{0} derrotado! +{1} investigación", "{0} derrotat! +{1} recerca" },
            ["arena.bloquejada"] = new[] { "Buy swamp {0} of a country to open its arena", "Compra el pantano {0} de un país para abrir su arena", "Compra el pantà {0} d'un país per obrir-ne l'arena" },
            ["prestigi.titol"] = new[] { "PRESTIGE", "PRESTIGIO", "PRESTIGI" },
            ["prestigi.millora"] = new[] { "PRESTIGE UPGRADE", "MEJORA DE PRESTIGIO", "MILLORA DE PRESTIGI" },
            ["prestigi.explicacio"] = new[] { "{0} will be restarted to boost its income permanently", "{0} se reiniciará para aumentar sus ingresos para siempre", "{0} es reiniciarà per augmentar-ne els ingressos per sempre" },
            ["prestigi.ingressos"] = new[] { "Income", "Ingresos", "Ingressos" },
            ["prestigi.gemes"] = new[] { "Gems", "Gemas", "Gemes" },
            ["prestigi.dificultat"] = new[] { "Difficulty", "Dificultad", "Dificultat" },
            ["prestigi.conserves"] = new[] { "You will keep:", "Conservarás:", "Conservaràs:" },
            ["prestigi.conserva"] = new[] { "Coins · Gems · Other countries", "Monedas · Gemas · Otros países", "Monedes · Gemes · Altres països" },
            ["prestigi.boto"] = new[] { "Prestige", "Prestigio", "Prestigi" },
            ["prestigi.maxim"] = new[] { "Max prestige", "Prestigio máximo", "Prestigi màxim" },
            ["prestigi.sense_preu"] = new[] { "Play this country first", "Juega antes en este país", "Juga primer en aquest país" },
            ["prestigi.tens"] = new[] { "You have {0}", "Tienes {0}", "Tens {0}" },
            ["conf.prestigi.titol"] = new[] { "Prestige", "Prestigio", "Prestigi" },
            ["conf.prestigi.text"] = new[] { "Restart {0} for {1}? It will earn {2} forever", "¿Reiniciar {0} por {1}? Ganará {2} para siempre", "Reiniciar {0} per {1}? Guanyarà {2} per sempre" },
            ["mapa.aviat"]            = new[] { "Coming soon",              "Próximamente",               "Aviat" },
            ["mapa.recollir"]         = new[] { "Collect",                  "Recoger",                    "Recollir" },
            ["mapa.recollit"]         = new[] { "Collected {0}",            "Has recogido {0}",           "Has recollit {0}" },
            ["mapa.tornar"]           = new[] { "Back",                     "Volver",                     "Tornar" },
            ["mapa.abans"]            = new[] { "Unlock {0} first",         "Desbloquea {0} antes",       "Desbloqueja {0} abans" },
            ["mapa.anterior"]         = new[] { "the previous one",         "el anterior",                "l'anterior" },
            ["mapa.falten"]           = new[] { "You need {0} more",        "Te faltan {0}",              "Et falten {0}" },

            // ---- Món ----
            ["mon.nivell"]            = new[] { "Lvl {0}",                  "Nv. {0}",                    "Nivell {0}" },
            ["mon.desbloquejar"]      = new[] { "Unlock",                   "Desbloquear",                "Desbloquejar" },
            ["mon.comprar"]           = new[] { "Buy\n{0}",                 "Comprar\n{0}",               "Comprar\n{0}" },

            // ---- Guia inicial ----
            ["guia.comprar"]          = new[] { "Buy your first swamp.", "Compra tu primer pantano.", "Compra el teu primer pantà." },
            ["guia.granota"]          = new[] { "Tap a frog.", "Toca una rana.", "Toca una granota." },
            ["guia.tren"]             = new[] { "Tap the train.", "Toca el tren.", "Toca el tren." },
            ["guia.client"]           = new[] { "Tap a customer.", "Toca un cliente.", "Toca un client." },
            ["guia.estalvia"]         = new[] { "{1}\n{0}", "{1}\n{0}", "{1}\n{0}" },
            ["guia.millora"]          = new[] { "Upgrade swamp 1.", "Mejora el pantano 1.", "Millora el pantà 1." },
            ["guia.millora.espera"]   = new[] { "Tap Upgrade.", "Pulsa Mejorar.", "Prem Millorar." },
            ["guia.nivell"]           = new[] { "Upgrade swamp 1 to level {0}.", "Mejora el pantano 1 al nivel {0}.", "Millora el pantà 1 fins al nivell {0}." },
            ["guia.nivell.espera"]    = new[] { "Hold Upgrade.", "Mantén pulsado Mejorar.", "Mantén premut Millorar." },
            ["guia.contractar"]       = new[] { "Hire a manager.", "Contrata un encargado.", "Contracta un encarregat." },
            ["guia.contractar.espera"]= new[] { "Tap Hire.", "Pulsa Contratar.", "Prem Contractar." },
            ["guia.assignar"]         = new[] { "Assign your manager.", "Asigna tu encargado.", "Assigna el teu encarregat." },
            ["guia.assignar.espera"]  = new[] { "Pick your manager and tap Assign.", "Elige tu encargado y pulsa Asignar.", "Tria el teu encarregat i prem Assignar." },
            ["guia.client_nou"]       = new[] { "A customer has arrived! Tap them to see what they want.", "¡Ha llegado un cliente! Tócalo a ver qué pide.", "Ha arribat un client! Toca'l a veure què vol." },
            ["guia.cuina.primer_client"] = new[] { "Tap the customer.", "Toca al cliente.", "Toca el client." },
            ["guia.cuina.ocupades"]   = new[] { "Upgrade swamp 2 to level 10.", "Mejora el pantano 2 al nivel 10.", "Millora el pantà 2 fins al nivell 10." },
            ["guia.pa.client"]        = new[] { "Serve bread to this customer.", "Sirve pan a este cliente.", "Serveix pa a aquest client." },
            ["guia.pa.reparar"]       = new[] { "Repair the restaurant ({0}).", "Repara el restaurante ({0}).", "Repara el restaurant ({0})." },
            ["guia.pa.cuinar"]        = new[] { "Open the kitchen.", "Abre la cocina.", "Obre la cuina." },
            ["guia.pa.receptes"]      = new[] { "Drag the bread to the queue to cook it.", "Arrastra el pan a la cola para cocinarlo.", "Arrossega el pa a la cua per cuinar-lo." },
            ["guia.pa.cuinant"]       = new[] { "The bread is cooking. Close the kitchen when it's ready.", "El pan se está cocinando. Cierra la cocina cuando esté listo.", "El pa s'està cuinant. Tanca la cuina quan estigui llest." },
            ["guia.pa.servir"]        = new[] { "Serve the bread to the customer.", "Sirve el pan al cliente.", "Serveix el pa al client." },
            ["guia.pa.final"]         = new[] { "Mission complete! Dishes pay more than flies.", "¡Misión cumplida! Los platos pagan más que las moscas.", "Missió complerta! Els plats paguen més que les mosques." },
            ["guia.cuina.panta"] = new[] { "Catch a corn fly: open the swamp.", "Captura una mosca de maíz: abre el pantano.", "Caça una mosca de blat: obre el pantà." },
            ["guia.cuina.control"] = new[] { "Drag a frog onto the corn fly.", "Arrastra una rana a la mosca de maíz.", "Arrossega una granota a la mosca de blat." },
            ["guia.cuina.granota"] = new[] { "Tap the hunting frog.", "Toca la rana que caza.", "Toca la granota que caça." },
            ["guia.cuina.acabar"] = new[] { "Finish it now: this one is free.", "Acábala ahora: esta es gratis.", "Acaba-la ara: aquesta és gratis." },
            ["guia.cuina.bombolla"] = new[] { "Tap the bubble to keep the fly.", "Toca la burbuja para guardar la mosca.", "Toca la bombolla per guardar la mosca." },
            ["guia.cuina.tancar"]     = new[] { "Close the panel.", "Cierra el panel.", "Tanca el panell." },
            ["guia.cuina.espera"]     = new[] { "Wait for a customer.", "Espera a un cliente.", "Espera un client." },
            ["guia.cuina.client"]     = new[] { "Tap the customer.", "Toca al cliente.", "Toca el client." },
            ["guia.cuina.ventall"]    = new[] { "Drag the order onto the customer.", "Arrastra el pedido hasta el cliente.", "Arrossega la comanda fins al client." },
            ["guia.cuina.portant"]    = new[] { "Done! The frog is taking it to the basket.", "¡Hecho! La rana la lleva a la cesta.", "Fet! La granota la porta a la cistella." },
            ["guia.auto"]             = new[] { "New! Turn on Auto collect: caught flies will go straight to the pantry.", "¡Nuevo! Activa Recoger solo: las moscas cazadas irán directas a la despensa.", "Nou! Activa Recollir sol: les mosques caçades aniran directes al rebost." },
            ["cuina.rebost_ple_titol"] = new[] { "Pantry full", "Despensa llena", "Rebost ple" },
            ["cuina.es_perdran"]      = new[] { "If you cancel it, these ingredients will be lost:", "Si lo cancelas, se perderán estos ingredientes:", "Si el cancel·les, es perdran aquests ingredients:" },
            ["privacitat.titol"]      = new[] { "Before you play", "Antes de jugar", "Abans de jugar" },
            ["privacitat.text"]       = new[] {
                "This is a test version. To improve the game we store, under an anonymous ID, your game and what you do in it (buttons, progress, errors). If you link Apple or Google, also your email. Purchases and videos are handled by Apple, Google and the ad network. You can ask us to delete your data from Settings → Feedback.",
                "Esta es una versión de prueba. Para mejorar el juego guardamos, con un identificador anónimo, tu partida y lo que haces en ella (botones, progreso, errores). Si vinculas Apple o Google, también tu correo. Las compras y los vídeos los gestionan Apple, Google y la red de anuncios. Puedes pedir que borremos tus datos desde Ajustes → Opinión.",
                "Aquesta és una versió de proves. Per millorar el joc guardem, amb un identificador anònim, la teva partida i el que hi fas (botons, progrés, errors). Si vincules Apple o Google, també el teu correu. Les compres i els vídeos els gestionen Apple, Google i la xarxa d'anuncis. Pots demanar que esborrem les teves dades des d'Ajustos → Opinió." },
            ["privacitat.acceptar"]   = new[] { "Accept", "Aceptar", "Acceptar" },
            ["privacitat.llegir"]     = new[] { "Privacy policy", "Política de privacidad", "Política de privacitat" },
            ["comentari.boto"]        = new[] { "Feedback", "Opinión", "Opinió" },
            ["comentari.titol"]       = new[] { "Tell us", "Cuéntanos", "Explica'ns" },
            ["comentari.pista"]       = new[] { "What happened? What would you change? Anything helps.", "¿Qué te ha pasado? ¿Qué cambiarías? Todo ayuda.", "Què t'ha passat? Què canviaries? Tot ajuda." },
            ["comentari.enviar"]      = new[] { "Send", "Enviar", "Enviar" },
            ["comentari.enviat"]      = new[] { "Thanks! We've got it.", "¡Gracias! Lo hemos recibido.", "Gràcies! L'hem rebut." },
            ["comentari.error"]       = new[] { "It couldn't be sent. Try again.", "No se ha podido enviar. Vuelve a intentarlo.", "No s'ha pogut enviar. Torna-ho a provar." },
            ["comentari.buit"]        = new[] { "Write something first.", "Escribe algo primero.", "Escriu alguna cosa primer." },
            ["compte.boto"]           = new[] { "Account", "Cuenta", "Compte" },
            ["compte.titol"]          = new[] { "Account", "Cuenta", "Compte" },
            ["compte.anonim"]         = new[] { "Your game is only on this phone. Link it so you don't lose it.", "Tu partida solo está en este móvil. Vincúlala para no perderla.", "La partida només és en aquest mòbil. Vincula-la per no perdre-la." },
            ["compte.vinculat_amb"]   = new[] { "Linked with {0}: your game is saved in the cloud.", "Vinculada con {0}: tu partida se guarda en la nube.", "Vinculada amb {0}: la partida es guarda al núvol." },
            ["compte.sense_servidor"] = new[] { "No connection to the server.", "Sin conexión con el servidor.", "Sense connexió amb el servidor." },
            ["compte.vincular_apple"] = new[] { "Link with Apple", "Vincular con Apple", "Vincular amb Apple" },
            ["compte.vincular_google"] = new[] { "Link with Google", "Vincular con Google", "Vincular amb Google" },
            ["compte.vinculat_apple"] = new[] { "Apple linked", "Apple vinculado", "Apple vinculat" },
            ["compte.vinculat_google"] = new[] { "Google linked", "Google vinculado", "Google vinculat" },
            ["compte.entrar_titol"]   = new[] { "Already playing on another phone?", "¿Ya juegas en otro móvil?", "Ja jugues en un altre mòbil?" },
            ["compte.entrar_apple"]   = new[] { "Sign in with Apple", "Entrar con Apple", "Entrar amb Apple" },
            ["compte.entrar_google"]  = new[] { "Sign in with Google", "Entrar con Google", "Entrar amb Google" },
            ["compte.error"]          = new[] { "Couldn't connect. Try again.", "No se ha podido conectar. Vuelve a intentarlo.", "No s'ha pogut connectar. Torna-ho a provar." },
            ["compte.ja_vinculat"]    = new[] { "That account already has another game. Use Sign in to play it.", "Esa cuenta ya tiene otra partida. Usa Entrar para jugarla.", "Aquest compte ja té una altra partida. Fes servir Entrar per jugar-hi." },
            ["compte.vinculat"]       = new[] { "Game linked!", "¡Partida vinculada!", "Partida vinculada!" },
            ["compte.sense_partida"]  = new[] { "That account had no saved game: this phone's game is now saved in it.", "Esa cuenta no tenía partida guardada: ahora se guarda en ella la de este móvil.", "Aquest compte no tenia cap partida: ara s'hi guarda la d'aquest mòbil." },
            ["compte.tancar_sessio"]  = new[] { "Sign out", "Cerrar sesión", "Tancar la sessió" },
            ["compte.tancar_titol"]   = new[] { "Sign out?", "¿Cerrar sesión?", "Vols tancar la sessió?" },
            ["compte.tancar_text"]    = new[] { "Your game stays saved in your account. This phone will start a new game; to get yours back, use Sign in.", "Tu partida queda guardada en tu cuenta. En este móvil empezarás una partida nueva; para volver a la tuya, usa Entrar.", "La partida queda guardada al teu compte. En aquest mòbil començaràs una partida nova; per tornar a la teva, fes servir Entrar." },
            ["compte.eliminar"]       = new[] { "Delete account", "Eliminar cuenta", "Eliminar el compte" },
            ["compte.eliminar_titol"] = new[] { "Delete your account?", "¿Eliminar tu cuenta?", "Vols eliminar el compte?" },
            ["compte.eliminar_text"]  = new[] { "Your account, your cloud game and your game data will be deleted. This can't be undone. Permanent purchases can be recovered with Restore purchases.", "Se borrarán tu cuenta, tu partida en la nube y tus datos del juego. No se puede deshacer. Las compras permanentes se recuperan con Restaurar compras.", "S'esborraran el compte, la partida al núvol i les dades del joc. No es pot desfer. Les compres permanents es recuperen amb Restaurar compres." },
            ["compte.eliminat"]       = new[] { "Account deleted.", "Cuenta eliminada.", "Compte eliminat." },
            ["compte.error_eliminar"] = new[] { "Couldn't delete the account. Try again.", "No se ha podido eliminar la cuenta. Vuelve a intentarlo.", "No s'ha pogut eliminar el compte. Torna-ho a provar." },
            ["compte.nuvol_titol"]    = new[] { "Game in the cloud", "Partida en la nube", "Partida al núvol" },
            ["compte.nuvol_text"]     = new[] { "There's already a game in the cloud. Do you want to load it?", "Ya hay una partida en la nube. ¿Quieres cargarla?", "Ja hi ha una partida al núvol. La vols carregar?" },
            ["compte.nuvol_si"]       = new[] { "Accept", "Aceptar", "Acceptar" },
            ["compte.nuvol_no"]       = new[] { "No", "No", "No" },
            ["compte.segur_titol"]    = new[] { "Are you sure?", "¿Seguro?", "Segur?" },
            ["compte.segur_text"]     = new[] { "All the progress on this phone will be lost.", "Todo el contenido de este móvil se perderá.", "Tot el contingut d'aquest mòbil es perdrà." },
            ["compte.expulsat_titol"] = new[] { "Playing on another device", "Jugando en otro dispositivo", "Jugant en un altre dispositiu" },
            ["compte.expulsat_text"]  = new[] { "Your game has been opened on another device. Progress here is no longer saved.", "Tu partida se ha abierto en otro dispositivo. Aquí ya no se guarda el progreso.", "La teva partida s'ha obert en un altre dispositiu. Aquí ja no es desa el progrés." },
            ["compte.jugar_aqui"]     = new[] { "Play here", "Jugar aquí", "Jugar aquí" },
            ["compte.recuperant"]     = new[] { "Loading…", "Cargando…", "Carregant…" },
            ["carrega.titol"]         = new[] { "Idle Frogs", "Idle Frogs", "Idle Frogs" },
            ["carrega.privacitat"]    = new[] { "Privacy…", "Privacidad…", "Privacitat…" },
            ["carrega.connectant"]    = new[] { "Connecting…", "Conectando…", "Connectant…" },
            ["carrega.versio"]        = new[] { "Checking for updates…", "Buscando actualizaciones…", "Buscant actualitzacions…" },
            ["carrega.hora"]          = new[] { "Setting the clock…", "Poniendo el reloj en hora…", "Posant el rellotge en hora…" },
            ["carrega.partida"]       = new[] { "Loading your game…", "Cargando tu partida…", "Carregant la partida…" },
            ["carrega.esdeveniments"] = new[] { "Loading events…", "Cargando eventos…", "Carregant esdeveniments…" },
            ["carrega.mon"]           = new[] { "Waking up the frogs…", "Despertando a las ranas…", "Despertant les granotes…" },
            ["carrega.actualitza"]    = new[] { "A new version is available. Update the game to keep playing.", "Hay una versión nueva. Actualiza el juego para seguir jugando.", "Hi ha una versió nova. Actualitza el joc per continuar jugant." },
            ["carrega.boto_actualitzar"] = new[] { "Update", "Actualizar", "Actualitzar" },
            ["carrega.consell.0"]     = new[] { "Tip: frogs keep working while you're away.", "Consejo: las ranas siguen trabajando mientras no estás.", "Consell: les granotes treballen mentre no hi ets." },
            ["carrega.consell.1"]     = new[] { "Tip: drag frogs to a fly to fill orders.", "Consejo: arrastra ranas a una mosca para hacer pedidos.", "Consell: arrossega granotes a una mosca per fer comandes." },
            ["carrega.consell.2"]     = new[] { "Tip: higher-rank orders give better rewards.", "Consejo: los pedidos de rango alto dan mejores premios.", "Consell: les comandes de rang alt donen millors premis." },
            ["carrega.consell.3"]     = new[] { "Tip: new territories unlock halfway through the current one.", "Consejo: los territorios nuevos se abren a mitad del actual.", "Consell: els territoris nous s'obren a mig camí de l'actual." },
            ["carrega.consell.4"]     = new[] { "Tip: link your account to keep your game safe in the cloud.", "Consejo: vincula tu cuenta para guardar la partida en la nube.", "Consell: vincula el compte per guardar la partida al núvol." },
            ["carrega.consell.5"]     = new[] { "Tip: managers collect for you.", "Consejo: los encargados recogen por ti.", "Consell: els encarregats recullen per tu." },
            ["carrega.consell.6"]     = new[] { "Tip: check the calendar every day for gifts.", "Consejo: mira el calendario cada día para recoger regalos.", "Consell: mira el calendari cada dia per recollir regals." },
            ["carrega.consell.7"]     = new[] { "Tip: prestige to grow faster.", "Consejo: el prestigio te hace crecer más rápido.", "Consell: el prestigi et fa créixer més de pressa." },
            ["cadena.titol"]          = new[] { "Production", "Producción", "Producció" },
            ["cadena.pantans"]        = new[] { "Swamps", "Pantanos", "Pantans" },
            ["cadena.tren"]           = new[] { "Train", "Tren", "Tren" },
            ["cadena.nota"]           = new[] { "Swamps make money and the train carries it: the lower one (!) holds you back. In blue, a manager's skill is boosting it.", "Los pantanos hacen dinero y el tren lo transporta: el más bajo (!) es el que te frena. En azul, una habilidad de encargado lo está subiendo.", "Els pantans fan diners i el tren els porta: el més baix (!) és el que et frena. En blau, una habilitat d'encarregat l'està pujant." },
            ["guia.cuina.or"]         = new[] { "Remember: swamps make no gold without frogs to do it. Open the swamp.", "Recuerda: los pantanos no producen oro si no hay ranas para hacerlo. Abre el pantano.", "Recorda: els pantans no fan or si no hi ha granotes per fer-lo. Obre el pantà." },
            ["guia.cuina.or_control"] = new[] { "Put the frog back on gold.", "Devuelve la rana al oro.", "Torna la granota a l'or." },
            ["guia.cuina.final"]      = new[] { "Mission complete! Keep serving customers.", "¡Misión cumplida! Sigue sirviendo clientes.", "Missió complerta! Continua servint clients." },
            ["guia.habilitat"]        = new[] { "Activate your manager's skill.", "Activa la habilidad de tu encargado.", "Activa l'habilitat del teu encarregat." },
            ["guia.habilitat.espera"] = new[] { "Tap the skill button.", "Pulsa el botón de habilidad.", "Prem el botó de l'habilitat." },
            ["guia.nivell10"]         = new[] { "Upgrade swamp 1 to level 10.", "Mejora el pantano 1 al nivel 10.", "Millora el pantà 1 fins al nivell 10." },
            ["guia.segon"]            = new[] { "Buy swamp 2.", "Compra el pantano 2.", "Compra el pantà 2." },
            ["guia.botiga"]           = new[] { "Collect your daily reward.", "Recoge tu recompensa diaria.", "Recull la teva recompensa diària." },
            ["guia.botiga.espera"]    = new[] { "Open the free gift and claim today's reward.", "Abre el regalo gratis y recoge la de hoy.", "Obre el regal gratis i recull la d'avui." },
            ["guia.final"]            = new[] { "Missions complete!", "¡Misiones completadas!", "Missions completades!" },

            // ---- Configuració ----
            ["config.titol"]          = new[] { "Settings",                 "Ajustes",                    "Configuració" },
            ["config.idioma"]         = new[] { "Language",                 "Idioma",                     "Idioma" },
            // ---- Botiga ----
            ["botiga.titol"] = new[] { "Shop", "Tienda", "Botiga" },
            ["botiga.ofertes"] = new[] { "Offers", "Ofertas", "Ofertes" },
            ["botiga.pase"] = new[] { "Pass", "Pase", "Passi" },
            ["botiga.gratis"] = new[] { "Free", "Gratis", "Gratis" },
            ["botiga.gemes"] = new[] { "Gems", "Gemas", "Gemes" },
            ["botiga.millores"] = new[] { "Boosts", "Mejoras", "Millores" },
            ["botiga.preu_gratis"] = new[] { "Free", "Gratis", "Gratis" },
            ["botiga.anunci"] = new[] { "Watch ad", "Ver anuncio", "Veure anunci" },
            ["anunci.x2"] = new[] { "x2 Video", "x2 Vídeo", "x2 Vídeo" },
            ["offline.titol"]    = new[] { "You're back!", "¡Has vuelto!", "Has tornat!" },
            ["offline.subtitol"] = new[] { "Total money earned", "Dinero total ganado", "Diners totals guanyats" },
            ["offline.x2_gemes"] = new[] { "x2 {0}", "x2 {0}", "x2 {0}" },
            ["anunci.barrera"] = new[] { "Video -{0} ({1})", "Vídeo -{0} ({1})", "Vídeo -{0} ({1})" },
            ["barrera.acabar_titol"] = new[] { "Finish now", "Terminar ahora", "Acabar ara" },
            ["barrera.acabar_text"] = new[] { "Open the barrier now for {0}?", "¿Abrir la barrera ahora por {0}?", "Obrir la barrera ara per {0}?" },
            ["mosca.titol"] = new[] { "Golden fly!", "¡Mosca dorada!", "Mosca daurada!" },
            ["mosca.text"] = new[] { "Watch an ad to get {0} ({1}h of production)", "Mira un anuncio y consigue {0} ({1} h de producción)", "Mira un anunci i aconsegueix {0} ({1} h de producció)" },
            ["botiga.queden"] = new[] { "{0} left", "Quedan {0}", "En queden {0}" },
            ["botiga.torna"] = new[] { "Back in {0}", "Vuelve en {0}", "Torna en {0}" },
            ["botiga.acaba"] = new[] { "Ends in {0}", "Acaba en {0}", "S'acaba en {0}" },
            ["botiga.comprat"] = new[] { "Owned", "Comprado", "Comprat" },
            ["botiga.esgotat"] = new[] { "Sold out", "Agotado", "Esgotat" },
            ["botiga.caducat"] = new[] { "Expired", "Caducada", "Caducada" },
            ["botiga.x2_primera"] = new[] { "x2 first purchase", "x2 primera compra", "x2 primera compra" },
            ["botiga.a_latzar"] = new[] { "A random prize", "Un premio al azar", "Un premi a l'atzar" },
            ["botiga.recollir"] = new[] { "Claim", "Recoger", "Recollir" },
            ["botiga.recollir_gemes"] = new[] { "Claim {0}", "Recoger {0}", "Recollir {0}" },
            ["botiga.dema"] = new[] { "Come back tomorrow", "Vuelve mañana", "Torna demà" },
            ["botiga.dies_pase"] = new[] { "{0} days left", "Quedan {0} días", "Queden {0} dies" },
            ["botiga.calendari"] = new[] { "Daily reward", "Recompensa diaria", "Recompensa diària" },
            ["botiga.benvinguda"] = new[] { "Welcome month", "Mes de bienvenida", "Mes de benvinguda" },
            ["botiga.dia"] = new[] { "Day {0}/{1}", "Día {0}/{1}", "Dia {0}/{1}" },
            ["objecte.mosca"] = new[] { "Your frogs catch it in {0}. From swamp {1}.", "Tus ranas la cazan en {0}. Desde el pantano {1}.", "Les granotes la cacen en {0}. Des del pantà {1}." },
            ["objecte.mosca_territori"] = new[] { "Your frogs catch it in {0}. Territory {2}, from swamp {1}.", "Tus ranas la cazan en {0}. Territorio {2}, desde el pantano {1}.", "Les granotes la cacen en {0}. Territori {2}, des del pantà {1}." },
            ["objecte.plat"] = new[] { "Cooked in the restaurant in {0}: {1}.", "Se cocina en el restaurante en {0}: {1}.", "Es cuina al restaurant en {0}: {1}." },
            ["calendari.dia"] = new[] { "Day {0}", "Día {0}", "Dia {0}" },
            ["botiga.rebut"] = new[] { "You got {0}", "Has recibido {0}", "Has rebut {0}" },
            ["botiga.no_compra"] = new[] { "Purchase not completed", "No se ha completado la compra", "No s'ha completat la compra" },
            ["botiga.info.atzar"]     = new[] { "One of these, at random:", "Uno de estos, al azar:",     "Un d'aquests, a l'atzar:" },
            ["botiga.info.inclou"]    = new[] { "Includes:",                "Incluye:",                   "Inclou:" },
            ["botiga.info.una_vegada"]= new[] { "Can only be bought once.", "Solo se puede comprar una vez.", "Només es pot comprar una vegada." },
            ["botiga.info.limit"]     = new[] { "Can be bought {0} times.", "Se puede comprar {0} veces.", "Es pot comprar {0} vegades." },
            ["botiga.info.limit_dia"] = new[] { "{0} times a day.",         "{0} veces al día.",          "{0} vegades al dia." },
            ["botiga.info.cada"]      = new[] { "Available every {0}.",     "Disponible cada {0}.",       "Disponible cada {0}." },
            ["botiga.info.oferta"]    = new[] { "Offer for {0} from the first time you see it.", "Oferta durante {0} desde la primera vez que la ves.", "Oferta durant {0} des de la primera vegada que la veus." },
            ["botiga.info.primera"]   = new[] { "Your first purchase gives double gems.", "La primera compra da el doble de gemas.", "La primera compra dona el doble de gemes." },
            ["botiga.info.permanent"] = new[] { "Forever, in every country.", "Para siempre, en todos los países.", "Per sempre, a tots els països." },
            ["botiga.info.pase"]      = new[] { "Claim the daily gems in the shop. Days you don't claim are lost.", "Recoge las gemas de cada día en la tienda. Los días sin recoger se pierden.", "Recull les gemes de cada dia a la botiga. Els dies sense recollir es perden." },
            ["botiga.info.cofre"]     = new[] { "A manager of one of these rarities:", "Un encargado de una de estas rarezas:", "Un encarregat d'una d'aquestes rareses:" },
            ["rec.explica.Gemes"] = new[] { "the premium currency: buy boosts, managers and offers in the shop.", "la moneda premium: compra mejoras, encargados y ofertas en la tienda.", "la moneda prèmium: compra millores, encarregats i ofertes a la botiga." },
            ["rec.explica.Doblers"] = new[] { "coins of the country you're in, to upgrade swamps.", "monedas del país donde estás, para mejorar pantanos.", "monedes del país on ets, per millorar pantans." },
            ["rec.explica.TempsDIngressos"] = new[] { "you get instantly the coins your swamps would earn in that time (it grows as you progress).", "recibes al momento las monedas que ganarían tus pantanos en ese tiempo (crece a medida que avanzas).", "reps al moment les monedes que guanyarien els pantans en aquest temps (creix a mesura que avances)." },
            ["rec.explica.Multiplicador"] = new[] { "multiplies all your income while it lasts, even when you're away.", "multiplica todos tus ingresos mientras dura, también cuando no estás.", "multiplica tots els ingressos mentre dura, també quan no hi ets." },
            ["rec.explica.Encarregat"] = new[] { "a manager that collects and boosts a swamp for you.", "un encargado que recoge y potencia un pantano por ti.", "un encarregat que recull i potencia un pantà per tu." },
            ["rec.explica.Cofre"] = new[] { "contains one manager; its rarity is chosen at random with the odds shown.", "contiene un encargado; su rareza sale al azar con las probabilidades indicadas.", "conté un encarregat; la raresa surt a l'atzar amb les probabilitats indicades." },
            ["rec.explica.perm.X2Ingressos"] = new[] { "doubles all your income, in every country, forever.", "duplica todos tus ingresos, en todos los países, para siempre.", "duplica tots els ingressos, a tots els països, per sempre." },
            ["rec.explica.perm.SenseAnuncis"] = new[] { "you get every video reward without watching the ad.", "recibes todas las recompensas de vídeo sin ver el anuncio.", "reps totes les recompenses de vídeo sense veure l'anunci." },
            ["rec.explica.perm.OfflineX2"] = new[] { "doubles what you earn while you're away.", "duplica lo que ganas mientras no juegas.", "duplica el que guanyes mentre no jugues." },
            ["rec.explica.PaseMensual"] = new[] { "pay once and claim gems every day in the shop.", "pagas una vez y recoges gemas cada día en la tienda.", "pagues una vegada i reculls gemes cada dia a la botiga." },
            ["rec.explica.TicketComu"] = new[] { "to enter the arena (ranks D–A).", "para entrar en la arena (rangos D–A).", "per entrar a l'arena (rangs D–A)." },
            ["rec.explica.TicketPremium"] = new[] { "to enter the arena at any rank (D–SSS).", "para entrar en la arena en cualquier rango (D–SSS).", "per entrar a l'arena a qualsevol rang (D–SSS)." },
            ["rec.explica.PuntsDeRecerca"] = new[] { "to unlock nodes of the research tree.", "para desbloquear nodos del árbol de investigación.", "per desbloquejar nodes de l'arbre de recerca." },
            ["objecte.pocio"] = new[] { "x{0} potion ({1})", "Poción x{0} ({1})", "Poció x{0} ({1})" },
            ["objecte.sac"] = new[] { "Gold sack ({0})", "Saquito de oro ({0})", "Sac d'or ({0})" },
            ["objecte.explica.pocio"] = new[] { "Goes to your inventory. Drink it whenever you want: all your income x{0} for {1}, even while you're away.", "Va a tu inventario. Bébela cuando quieras: todos tus ingresos x{0} durante {1}, también mientras no juegas.", "Va a l'inventari. Beu-te-la quan vulguis: tots els ingressos x{0} durant {1}, també mentre no jugues." },
            ["objecte.explica.sac"] = new[] { "Goes to your inventory. Open it whenever you want: you get at once the coins your swamps earn in {0} (the further you go, the more it gives).", "Va a tu inventario. Ábrelo cuando quieras: recibes al momento las monedas que ganan tus pantanos en {0} (cuanto más avances, más da).", "Va a l'inventari. Obre'l quan vulguis: reps al moment les monedes que guanyen els pantans en {0} (com més avancis, més dona)." },
            ["objecte.usar_titol"] = new[] { "Use {0}?", "¿Usar {0}?", "Fer servir {0}?" },
            ["objecte.usar"] = new[] { "Use", "Usar", "Fer servir" },
            ["objecte.tens"] = new[] { "You have {0}.", "Tienes {0}.", "En tens {0}." },
            ["rec.gemes"] = new[] { "{0}{1}", "{0}{1}", "{0}{1}" },
            ["rec.ingressos"] = new[] { "{0} of income", "{0} de ingresos", "{0} d'ingressos" },
            ["rec.multiplicador"] = new[] { "x{0} for {1}", "x{0} durante {1}", "x{0} durant {1}" },
            ["rec.encarregat"] = new[] { "{0} manager", "Encargado {0}", "Encarregat {0}" },
            ["rec.cofre"] = new[] { "Manager chest", "Cofre de encargado", "Cofre d'encarregat" },
            ["rec.probabilitats"] = new[] { "Common {0}% · Rare {1}% · Epic {2}% · Legendary {3}%", "Común {0}% · Raro {1}% · Épico {2}% · Legendario {3}%", "Comú {0}% · Rar {1}% · Èpic {2}% · Llegendari {3}%" },
            ["rec.perm.x2"] = new[] { "x2 income forever", "x2 ingresos para siempre", "x2 ingressos per sempre" },
            ["rec.perm.anuncis"] = new[] { "Rewards without ads", "Recompensas sin anuncios", "Recompenses sense anuncis" },
            ["rec.perm.offline"] = new[] { "x2 offline earnings", "x2 ganancias offline", "x2 guanys offline" },
            ["rec.pase"] = new[] { "{0}{1} every day for {2} days", "{0}{1} cada día durante {2} días", "{0}{1} cada dia durant {2} dies" },
            ["config.musica"]         = new[] { "Music",                    "Música",                     "Música" },
            ["config.efectes"]        = new[] { "Sound effects",            "Efectos de sonido",          "Efectes de so" },
            ["config.privacitat"] = new[] { "Privacy policy", "Política de privacidad", "Política de privacitat" },
            ["anunci.no_disponible"] = new[] { "No video available right now. Try again in a few seconds.", "Ahora no hay ningún vídeo disponible. Prueba en unos segundos.", "Ara no hi ha cap vídeo disponible. Prova-ho d'aquí a uns segons." },
            ["config.privacitat_anuncis"] = new[] { "Ad privacy", "Privacidad de anuncios", "Privacitat dels anuncis" },
            ["config.credits"] = new[] { "Credits", "Créditos", "Crèdits" },
            ["config.credits_text"] = new[] { "idleFrogs\n\nMade by the idleFrogs team\n\nThanks for playing!", "idleFrogs\n\nHecho por el equipo de idleFrogs\n\n¡Gracias por jugar!", "idleFrogs\n\nFet per l'equip d'idleFrogs\n\nGràcies per jugar!" },
            ["config.versio"] = new[] { "Version {0}", "Versión {0}", "Versió {0}" },
            ["config.so"] = new[] { "Sound", "Sonido", "So" },
            ["config.restaurar"] = new[] { "Restore purchases", "Restaurar compras", "Restaurar compres" },
            ["config.restaurats"] = new[] { "Purchases restored: {0}", "Compras restauradas: {0}", "Compres restaurades: {0}" },

            // ---- Textos fixos de l'escena (TextLocalitzat) ----
            ["ui.upgrade"]            = new[] { "UPGRADE",                  "MEJORAR",                    "MILLORAR" },
            ["ui.millora"]            = new[] { "Upgrade",                  "Mejorar",                    "Millorar" },
            ["ui.bosses"]             = new[] { "Bosses",                   "Encargados",                 "Encarregats" },
            ["ui.boss_actual"]        = new[] { "Current boss:",            "Encargado actual:",          "Encarregat actual:" },
            ["ui.no_assignats"]       = new[] { "Unassigned managers",      "Encargados sin asignar",     "Encarregats no assignats" },
            ["ui.contractar"]         = new[] { "Hire Boss",                "Contratar",                  "Contractar" },
            ["ui.assignar"]           = new[] { "ASSIGN SELECTED BOSS",     "ASIGNAR ENCARGADO",          "ASSIGNAR ENCARREGAT" },
            ["ui.treure"]             = new[] { "UNASSIGN",                 "QUITAR",                     "TREURE" },
            ["ui.offline"]            = new[] { "Offline Progress!!",       "¡¡Progreso offline!!",       "Progrés offline!!" },
            ["ui.guanyat"]            = new[] { "Total money earned",       "Dinero total ganado",        "Diners totals guanyats" },
            ["ui.acceptar"]           = new[] { "ACCEPT",                   "ACEPTAR",                    "ACCEPTAR" },
            ["ui.comprar"]            = new[] { "Buy",                      "Comprar",                    "Comprar" },
            ["ui.si"]                 = new[] { "Yes",                      "Sí",                         "Sí" },
            ["ui.cancellar"]          = new[] { "Cancel",                   "Cancelar",                   "Cancel·lar" },
            ["ui.reiniciar"]          = new[] { "Restart game",             "Reiniciar partida",          "Reiniciar partida" },
            // ---- Confirmacions ----
            ["conf.pais.titol"] = new[] { "Unlock", "Desbloquear", "Desbloquejar" },
            ["conf.pais.text"] = new[] { "Unlock {0} for {1}", "Desbloquear {0} por {1}", "Desbloquejar {0} per {1}" },
            ["conf.vendre.titol"] = new[] { "Sell", "Vender", "Vendre" },
            ["conf.vendre.text"] = new[] { "Sell {0} for {1}", "Vender {0} por {1}", "Vendre {0} per {1}" },
            ["conf.reiniciar.titol"] = new[] { "Restart", "Reiniciar", "Reiniciar" },
            ["conf.reiniciar.text"] = new[] { "Warning: you'll lose ALL your progress (countries, managers, gems, research...). This can't be undone.", "Aviso: perderás TODO tu progreso (países, encargados, gemas, investigación...). No se puede deshacer.", "Avís: perdràs TOT el progrés (països, encarregats, gemes, recerca...). No es pot desfer." },
            ["conf.reiniciar.continuar"] = new[] { "Continue", "Continuar", "Continuar" },
            ["conf.reiniciar.segur_titol"] = new[] { "Delete the game", "Borrar la partida", "Esborrar la partida" },
            ["conf.reiniciar.segur_text"] = new[] { "To confirm, type:", "Para confirmarlo, escribe:", "Per confirmar-ho, escriu:" },
            ["conf.reiniciar.frase"] = new[] { "I confirm deleting the game", "confirmo borrar el juego", "confirmo esborrar el joc" },
            ["conf.reiniciar.esborrar"] = new[] { "Delete", "Borrar", "Esborrar" },
            ["conf.escriu_aqui"] = new[] { "Type here…", "Escribe aquí…", "Escriu aquí…" },
            ["conf.millorar.titol"] = new[] { "Upgrade", "Mejorar", "Millorar" },
            ["conf.millorar.text"] = new[] { "Upgrade {0} for {1}", "Mejorar {0} por {1}", "Millorar {0} per {1}" },
            ["conf.comprar.titol"] = new[] { "Buy", "Comprar", "Comprar" },
            ["conf.comprar.text"] = new[] { "Buy {0} for {1}", "Comprar {0} por {1}", "Comprar {0} per {1}" },
            ["conf.contractar.titol"] = new[] { "Hire", "Contratar", "Contractar" },
            ["conf.contractar.text"] = new[] { "Hire a manager for {0}", "Contratar un encargado por {0}", "Contractar un encarregat per {0}" },
            ["conf.falten"]           = new[] { "You need {0} more",        "Te faltan {0}",              "Et falten {0}" },
            ["conf.barrera.text"] = new[] { "Unlock the barrier for {0}", "Desbloquear la barrera por {0}", "Desbloquejar la barrera per {0}" },
            ["ui.saltar"]             = new[] { "Skip",                     "Saltar",                     "Saltar" },
            ["ui.mapa"]               = new[] { "Map",                      "Mapa",                       "Mapa" },
        };
    }
}
