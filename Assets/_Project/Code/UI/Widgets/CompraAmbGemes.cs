using System;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Comprar amb monedes quan no n'hi ha prou: en comptes de no fer res,
    // surt la finestra de confirmació amb el que falta i el botó d'acceptar
    // amb les gemes que costa (al preu de la botiga: 1 h d'ingressos = 60).
    // Si tampoc hi ha gemes, acceptar obre la botiga a Gemes. I si el que
    // falta són pocs minuts d'ingressos, un tercer botó ho dona per un anunci.
    public static class CompraAmbGemes
    {
        // comprar: la compra de debò, que gasta 'preu' monedes. Es crida tal
        // qual si n'hi ha prou, o després de posar-hi el que falta amb gemes.
        // titol: l'acció ("Millorar"); explicacio: la frase sencera amb el
        // preu en gemes que li passem ("Millorar Pantà 3 per 25 gemes").
        // ambGemes = false: si no arriben les monedes, només s'avisa (sense
        // oferir de pagar-ho amb gemes). avisar = false: i ni això, només el
        // so d'error (el botó ja es veu apagat).
        public static void Intentar(double preu, string titol, Func<string, string> explicacio, Action comprar,
                                    bool ambGemes = true, bool avisar = true)
        {
            CurrencyManager c = CurrencyManager.Instancia;
            if (c == null || comprar == null) return;
            if (c.doblersActuals >= preu)
            {
                comprar();
                return;
            }

            double falta = preu - c.doblersActuals;
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            int gemes = ambGemes && g != null ? g.GemesPer(falta) : 0;
            // Com les gemes: on no se'n poden posar, tampoc anunci (x10, el segon pantà...).
            Action ambAnunci = ambGemes && g != null && FinestraDeConfirmacio.PotOferirAnunci && g.EsPotAconseguirAmbAnunci(falta)
                ? () => AconseguirAmbAnunci(preu, comprar)
                : (Action)null;
            if (gemes <= 0)
            {
                // No es pot pagar amb gemes (sense ritme o massa car): només s'avisa.
                GestorDAudio.Sonar(So.Error);
                if (!avisar && ambAnunci == null) return;
                FinestraDeConfirmacio.Preguntar(titol, Textos.F("conf.falten", FormatadorDeNombres.Doblers(falta) + Icones.Moneda), null,
                                                siAnunci: ambAnunci);
                return;
            }

            string enGemes = FormatadorDeNombres.Doblers(gemes) + Icones.Gema;
            FinestraDeConfirmacio.Preguntar(
                titol,
                explicacio != null ? explicacio(enGemes) : enGemes,
                () => PagarAmbGemes(preu, gemes, comprar),
                textAcceptar: enGemes,
                siAnunci: ambAnunci);
        }

        // Veure l'anunci dona el que falta i fa la compra.
        private static void AconseguirAmbAnunci(double preu, Action comprar)
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null) return;
            g.VeureAnunci(vist =>
            {
                CurrencyManager c = CurrencyManager.Instancia;
                if (!vist || c == null) { GestorDAudio.Sonar(So.Error); return; }
                if (c.doblersActuals < preu) c.AfegirDoblers(preu - c.doblersActuals + preu * 1e-9);
                comprar();
            });
        }

        private static void PagarAmbGemes(double preu, int gemes, Action comprar)
        {
            CurrencyManager c = CurrencyManager.Instancia;
            if (c == null) return;

            // Entre preguntar i acceptar els diners poden haver pujat.
            if (c.doblersActuals >= preu) { comprar(); return; }

            if (!c.GastarGemes(gemes))
            {
                if (PanellDeBotiga.Instancia != null) PanellDeBotiga.Instancia.ObrirA(SeccioDeBotiga.Gemes);
                return;
            }
            // Una mica de marge: amb decimals, posar just el que falta podria quedar curt.
            c.AfegirDoblers(preu - c.doblersActuals + preu * 1e-9);
            comprar();
        }

        // Un botó que sempre es pot tocar però es veu apagat (el seu Disabled
        // Color) quan no arriben les monedes.
        public static void Pintar(Button boto, bool arriba)
        {
            if (boto == null) return;
            ColorBlock colors = boto.colors;
            Color x = arriba ? Color.white : colors.disabledColor;
            colors.normalColor = x;
            colors.highlightedColor = x;
            colors.selectedColor = x;
            colors.pressedColor = new Color(x.r * 0.85f, x.g * 0.85f, x.b * 0.85f, x.a);
            boto.colors = colors;
        }
    }
}
