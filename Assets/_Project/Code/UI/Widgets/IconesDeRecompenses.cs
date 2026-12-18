using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El dibuix de cada recompensa (les caselles del calendari): gemes, monedes,
    // cofre... Les pocions i els sacs porten el seu (ObjecteDInventariSO.icona).
    // Resources/IconesDeRecompenses (IdleFrogs → Botiga → Pocions i sacs el crea).
    // Si una no té dibuix, la casella torna a posar-hi el text.
    [CreateAssetMenu(fileName = "IconesDeRecompenses", menuName = "IdleFrogs/Icones de recompenses")]
    public class IconesDeRecompenses : ScriptableObject
    {
        public Sprite gemes, doblers, cofre, encarregat, ticketComu, ticketPremium, puntsDeRecerca, permanent, pase;
        [Tooltip("Temps d'ingressos que no és un objecte: el sac segons els minuts")]
        public Sprite sacPetit, sacMitja, sacGran;
        [Tooltip("Fins a quants minuts és petit / mitjà")]
        public double minutsDelSacPetit = 15, minutsDelSacMitja = 120;

        private static IconesDeRecompenses _actual;
        private static bool _buscat;

        public static IconesDeRecompenses Actual
        {
            get
            {
                if (!_buscat) { _buscat = true; _actual = Resources.Load<IconesDeRecompenses>("IconesDeRecompenses"); }
                return _actual;
            }
        }

        public Sprite Sac(double minuts) => minuts <= minutsDelSacPetit ? sacPetit : minuts <= minutsDelSacMitja ? sacMitja : sacGran;

        public static Sprite Icona(Recompensa r)
        {
            if (r == null) return null;
            if (r.tipus == TipusDeRecompensa.Objecte) return r.objecte != null ? r.objecte.icona : null;
            if (r.tipus == TipusDeRecompensa.Multiplicador)
            {
                // La poció del mateix multiplicador.
                foreach (ObjecteDInventariSO o in ObjecteDInventariSO.Tots)
                    if (o.tipus == TipusDObjecte.Pocio && System.Math.Abs(o.multiplicador - r.multiplicador) < 0.001 && o.icona != null) return o.icona;
                return null;
            }
            IconesDeRecompenses i = Actual;
            if (i == null) return null;
            switch (r.tipus)
            {
                case TipusDeRecompensa.Gemes: return i.gemes;
                case TipusDeRecompensa.Doblers: return i.doblers;
                case TipusDeRecompensa.TempsDIngressos: return i.Sac(r.quantitat);
                case TipusDeRecompensa.Cofre: return i.cofre;
                case TipusDeRecompensa.Encarregat: return i.encarregat;
                case TipusDeRecompensa.TicketComu: return i.ticketComu;
                case TipusDeRecompensa.TicketPremium: return i.ticketPremium;
                case TipusDeRecompensa.PuntsDeRecerca: return i.puntsDeRecerca;
                case TipusDeRecompensa.Permanent: return i.permanent;
                case TipusDeRecompensa.PaseMensual: return i.pase;
            }
            return null;
        }

        // El numeret de la cantonada: quantes gemes, el temps de la poció o del sac...
        public static string Numero(Recompensa r)
        {
            if (r == null) return string.Empty;
            switch (r.tipus)
            {
                case TipusDeRecompensa.Gemes:
                case TipusDeRecompensa.TicketComu:
                case TipusDeRecompensa.TicketPremium:
                case TipusDeRecompensa.PuntsDeRecerca:
                case TipusDeRecompensa.Doblers:
                    return FormatadorDeNombres.Doblers(r.quantitat);
                case TipusDeRecompensa.TempsDIngressos:
                    return FormatadorDeNombres.TempsCurt(r.quantitat * 60);
                case TipusDeRecompensa.Multiplicador:
                    return FormatadorDeNombres.TempsCurt(r.minuts * 60);
                case TipusDeRecompensa.Objecte:
                    if (r.objecte == null) return string.Empty;
                    string t = FormatadorDeNombres.TempsCurt(r.objecte.minuts * 60);
                    return r.quantitat > 1 ? $"{t} ×{FormatadorDeNombres.Doblers(r.quantitat)}" : t;
            }
            return string.Empty;
        }
    }
}
