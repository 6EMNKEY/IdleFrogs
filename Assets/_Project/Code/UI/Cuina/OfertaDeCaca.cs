using System;
using System.Collections.Generic;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Tocar una granota que caça (o la seva barra): acabar-la ara, amb gemes
    // (el que costaria aquell temps, al preu de la botiga) o, si és poc, amb
    // un anunci. La finestra de confirmació, amb la icona de la mosca.
    public static class OfertaDeCaca
    {
        public static void Oferir(Panta panta, int k)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || panta == null) return;
            string id = panta.MoscaDeLaGranota(k);
            if (id == null || panta.TeBombolla(k)) return;
            double falten = panta.SegonsQueFalten(k);
            if (falten <= 0) return;

            double valor = g.ValorDeLaCaca(panta.Index, k, id);
            GestorDeBotiga botiga = GestorDeBotiga.Instancia;
            int gemes = botiga != null ? botiga.GemesPer(valor) : 0;
            Action ambAnunci = botiga != null && FinestraDeConfirmacio.PotOferirAnunci && botiga.EsPotAconseguirAmbAnunci(valor)
                ? () => botiga.VeureAnunci(vist =>
                {
                    if (!vist) { GestorDAudio.Sonar(So.Error); return; }
                    Acabar(panta, k, id);
                })
                : (Action)null;

            var icones = new List<IconaDeConfirmacio>
            {
                new IconaDeConfirmacio(IconesDeCuina.Sprite(id), IconesDeCuina.Color(id), FormatadorDeNombres.Temps(falten)),
            };
            FinestraDeConfirmacio.Preguntar(
                Textos.T("caca.titol"),
                Textos.F("caca.text", IconesDeCuina.Nom(id)),
                gemes > 0 ? () => PagarAmbGemes(panta, k, id, gemes) : (Action)null,
                textAcceptar: gemes > 0 ? FormatadorDeNombres.Doblers(gemes) + Icones.Gema : null,
                siAnunci: ambAnunci,
                icones: icones);
        }

        private static void PagarAmbGemes(Panta panta, int k, string id, int gemes)
        {
            CurrencyManager c = CurrencyManager.Instancia;
            if (c == null) return;
            // Mentre es pensava, potser ja l'ha caçada o ha canviat de mosca.
            if (panta.MoscaDeLaGranota(k) != id || panta.SegonsQueFalten(k) <= 0) return;
            if (!c.GastarGemes(gemes))
            {
                if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.ObrirA(SeccioDeBotiga.Gemes);
                return;
            }
            Acabar(panta, k, id);
        }

        private static void Acabar(Panta panta, int k, string id)
        {
            if (panta.MoscaDeLaGranota(k) != id) return;
            GestorDeLaCuina.Instancia?.AcabarLaCaca(panta.Index, k, id);
            GestorDAudio.Sonar(So.Recompensa);
        }
    }
}
