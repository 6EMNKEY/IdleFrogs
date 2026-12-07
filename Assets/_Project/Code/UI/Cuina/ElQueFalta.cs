using System;
using System.Collections.Generic;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // "Et falta això": quan vols servir una comanda i no tens tot el que
    // demana. Surt la finestra de confirmació amb les icones del que falta i
    // es pot completar pagant gemes (segons el temps de caçar i cuinar el
    // que falta) o, si és poca cosa, veient un anunci.
    public static class ElQueFalta
    {
        // enServir(diners): si s'ha completat i servit.
        public static void Oferir(int index, Action<double> enServir = null)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null) return;
            List<(string id, int falta)> falta = g.QueFalta(index);
            if (falta.Count == 0) return;
            long numero = g.Comandes[index].numero;

            var icones = new List<IconaDeConfirmacio>();
            foreach ((string id, int n) in falta)
                icones.Add(new IconaDeConfirmacio(IconesDeCuina.Sprite(id), IconesDeCuina.Color(id), $"x{n}", id));

            double valor = g.ValorDelQueFalta(index);
            GestorDeBotiga botiga = GestorDeBotiga.Instancia;
            int gemes = g.GemesDeTemps(g.SegonsDelQueFalta(index));
            Action ambAnunci = botiga != null && FinestraDeConfirmacio.PotOferirAnunci && botiga.EsPotAconseguirAmbAnunci(valor)
                ? () => botiga.VeureAnunci(vist =>
                {
                    if (!vist) { GestorDAudio.Sonar(So.Error); return; }
                    Completar(index, numero, enServir, "video");
                })
                : (Action)null;

            GestorDAudio.Sonar(So.Error);
            FinestraDeConfirmacio.Preguntar(
                Textos.T("comandes.falta_titol"),
                Textos.T("comandes.falta_text"),
                gemes > 0 ? () => PagarAmbGemes(index, numero, enServir) : (Action)null,
                textAcceptar: gemes > 0 ? FormatadorDeNombres.Doblers(gemes) + Icones.Gema : null,
                siAnunci: ambAnunci,
                icones: icones);
        }

        // Es cobra el que falta ara (potser les granotes n'han portat més mentre es pensava).
        private static void PagarAmbGemes(int index, long numero, Action<double> enServir)
        {
            CurrencyManager c = CurrencyManager.Instancia;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (c == null || g == null) return;
            // Si ja no és la mateixa comanda, no es cobra res.
            if (index < 0 || index >= g.Comandes.Count || g.Comandes[index].numero != numero) return;
            int gemes = g.GemesDeTemps(g.SegonsDelQueFalta(index));
            if (gemes > 0 && !c.GastarGemes(gemes))
            {
                if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.ObrirA(SeccioDeBotiga.Gemes);
                return;
            }
            Completar(index, numero, enServir, "gemes");
        }

        // Mentre es pensava (o mirava l'anunci) la comanda pot haver canviat.
        private static void Completar(int index, long numero, Action<double> enServir, string amb)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || index < 0 || index >= g.Comandes.Count || g.Comandes[index].numero != numero) return;
            double diners = g.ServirCompletant(index, amb);
            if (diners > 0) enServir?.Invoke(diners);
        }
    }
}
