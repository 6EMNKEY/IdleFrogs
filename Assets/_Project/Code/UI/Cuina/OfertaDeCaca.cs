using System;
using System.Collections.Generic;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Tocar una granota que caça (o la seva barra): acabar-la ara, amb gemes
    // (segons el temps que li falta) o, si és poc, amb un anunci. La finestra
    // de confirmació, amb la icona de la mosca; el temps i el preu baixen
    // mentre és oberta.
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

            // La de la guia (la primera mosca de blat): gratis.
            bool gratis = GuiaDeLaCuina.PrimeraCacaGratis;
            double valor = g.ValorDeLaCaca(panta.Index, k, id);
            GestorDeBotiga botiga = GestorDeBotiga.Instancia;
            Action ambAnunci = !gratis && botiga != null && FinestraDeConfirmacio.PotOferirAnunci && botiga.EsPotAconseguirAmbAnunci(valor)
                ? () => botiga.VeureAnunci(vist =>
                {
                    if (!vist) { GestorDAudio.Sonar(So.Error); return; }
                    Acabar(panta, k, id, "video");
                })
                : (Action)null;

            var icones = new List<IconaDeConfirmacio>
            {
                new IconaDeConfirmacio(IconesDeCuina.Sprite(id), IconesDeCuina.Color(id), FormatadorDeNombres.Temps(falten), id),
            };
            int gemes = gratis ? 0 : g.GemesDeTemps(falten);
            FinestraDeConfirmacio.Preguntar(
                Textos.T("caca.titol"),
                Textos.F("caca.text", IconesDeCuina.Nom(id)),
                gratis ? () => Acabar(panta, k, id, "gratis") : gemes > 0 ? () => PagarAmbGemes(panta, k, id) : (Action)null,
                textAcceptar: gratis ? Textos.T("botiga.preu_gratis") : gemes > 0 ? EnGemes(gemes) : null,
                siAnunci: ambAnunci,
                icones: icones,
                refresc: () =>
                {
                    // Ja l'ha caçada (o ha canviat de mosca): no cal preguntar res.
                    if (panta == null || panta.MoscaDeLaGranota(k) != id || panta.TeBombolla(k)) return null;
                    double ara = panta.SegonsQueFalten(k);
                    if (ara <= 0) return null;
                    return new EstatDeConfirmacio
                    {
                        textAcceptar = gemes > 0 ? EnGemes(g.GemesDeTemps(ara)) : null,
                        textosDeLesIcones = new[] { FormatadorDeNombres.Temps(ara) },
                    };
                });
        }

        private static string EnGemes(int gemes) => FormatadorDeNombres.Doblers(gemes) + Icones.Gema;

        // Es cobra el que val ara, no el que deia quan es va obrir.
        private static void PagarAmbGemes(Panta panta, int k, string id)
        {
            CurrencyManager c = CurrencyManager.Instancia;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (c == null || g == null) return;
            // Mentre es pensava, potser ja l'ha caçada o ha canviat de mosca.
            if (panta.MoscaDeLaGranota(k) != id) return;
            double falten = panta.SegonsQueFalten(k);
            if (falten <= 0) return;
            if (!c.GastarGemes(g.GemesDeTemps(falten)))
            {
                if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.ObrirA(SeccioDeBotiga.Gemes);
                return;
            }
            Acabar(panta, k, id, "gemes");
        }

        private static void Acabar(Panta panta, int k, string id, string via)
        {
            if (panta.MoscaDeLaGranota(k) != id) return;
            Analitica.Registrar("caca_accelerada", ("id", id), ("via", via), ("segons", System.Math.Round(panta.SegonsQueFalten(k))));
            GestorDeLaCuina.Instancia?.AcabarLaCaca(panta.Index, k, id);
            GestorDAudio.Sonar(So.Recompensa);
        }
    }
}
