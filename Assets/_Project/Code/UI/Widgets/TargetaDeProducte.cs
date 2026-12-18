using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una targeta de la botiga. La mateixa per a tots els productes: el que
    // canvia és el ProducteDeBotiga que se li dona. Totes les peces són
    // opcionals; el panell la crea, la col·loca i la repinta cada segon.
    //
    // Un producte senzill (una sola cosa) només diu què dona ("500 💎") i el
    // preu. Un de complex (més d'una cosa, a l'atzar, cofre, pase, oferta)
    // diu el nom. Tots porten el "?", que obre una bombolla amb tot el que
    // dona el pack, les condicions i per a què serveix cada cosa.
    public class TargetaDeProducte : MonoBehaviour
    {
        [Header("Contingut")]
        [SerializeField] private Image icona;
        [SerializeField] private TMP_Text nom;
        [Tooltip("Què dona: \"500 💎\", \"x2 durant 4h\"... Només als productes senzills")]
        [SerializeField] private TMP_Text contingut;
        [Tooltip("El botó \"?\": obre la bombolla que explica el pack (IdleFrogs → Botiga → Botó ? a les targetes)")]
        [SerializeField] private Button botoInfo;

        [Header("Comprar")]
        [SerializeField] private Button boto;
        [Tooltip("El preu, \"Gratis\", \"Veure anunci\", el compte enrere o \"Comprat\"")]
        [SerializeField] private TMP_Text preu;
        [Tooltip("Opcional: x2 veient un anunci. Només surt als productes amb Doble Amb Anunci (el regal) " +
                 "quan es poden recollir")]
        [SerializeField] private Button botoX2Anunci;
        [Tooltip("Opcional: el text del botó x2. Buit: el primer TMP de dins del botó")]
        [SerializeField] private TMP_Text textX2Anunci;

        [Header("Extres")]
        [Tooltip("El cartellet de dalt (\"Popular\", \"x2 primera compra\"). S'amaga si no n'hi ha")]
        [SerializeField] private GameObject arrelDeLEtiqueta;
        [SerializeField] private TMP_Text etiqueta;
        [Tooltip("\"En queden 3\" o \"Queden 12 dies\"")]
        [SerializeField] private TMP_Text textLimit;
        [Tooltip("\"S'acaba en 2d 4h\"")]
        [SerializeField] private TMP_Text textTemps;

        private ProducteDeBotiga _producte;
        private PanellDeBotiga _panell;

        public ProducteDeBotiga Producte => _producte;

        private void Awake()
        {
            if (boto != null) boto.onClick.AddListener(Comprar);
            if (botoInfo != null) botoInfo.onClick.AddListener(Informacio);
            if (botoX2Anunci != null)
            {
                botoX2Anunci.onClick.AddListener(ComprarDoble);
                if (textX2Anunci == null) textX2Anunci = botoX2Anunci.GetComponentInChildren<TMP_Text>(true);
            }
        }

        // El panell (i) també ho fa servir.
        public bool PotComprar => boto != null && boto.interactable;
        public string TextDelBoto => preu != null ? preu.text : string.Empty;

        private void Informacio()
        {
            if (_producte == null) return;
            GestorDAudio.Sonar(So.Toc);
            BombollaDInformacio.Mostrar(TextosDeBotiga.Nom(_producte), TextosDeBotiga.Explicacio(_producte),
                                        (RectTransform)botoInfo.transform);
        }

        public void Omplir(ProducteDeBotiga producte, PanellDeBotiga panell)
        {
            _producte = producte;
            _panell = panell;
            if (icona != null)
            {
                icona.sprite = producte != null ? producte.icona : null;
                icona.enabled = icona.sprite != null;
            }
            Refrescar();
        }

        private bool EsElPase
        {
            get
            {
                if (_producte == null) return false;
                foreach (Recompensa r in _producte.recompenses)
                    if (r != null && r.tipus == TipusDeRecompensa.PaseMensual) return true;
                return false;
            }
        }

        public void Refrescar()
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (_producte == null || g == null) return;

            // El regal: obre el calendari. Diu el dia i el que dona avui; es pot
            // obrir sempre, també per veure què ve demà.
            if (_producte.obreElCalendari)
            {
                MostrarX2(false);
                bool pot = g.PotRecollirElCalendari;
                (int n, int de) = g.NumeroDelCalendari;
                DiaDelCalendari avui = g.DiaDelCalendari;
                Posar(nom, de > 0 ? Textos.F("botiga.dia", n, de) : TextosDeBotiga.Nom(_producte));
                Posar(contingut, avui != null ? TextosDeBotiga.Descripcio(avui.recompenses, " + ") : null);
                if (botoInfo != null && botoInfo.gameObject.activeSelf) botoInfo.gameObject.SetActive(false);
                Posar(preu, pot ? Textos.T("botiga.recollir")
                                : Textos.F("botiga.torna", FormatadorDeNombres.TempsCurt(g.SegonsFinsDisponible(_producte))));
                if (boto != null) boto.interactable = true;
                Posar(textLimit, null);
                Posar(textTemps, null);
                Etiqueta(_producte.etiqueta.Text);
                return;
            }

            // Senzill: què dona i prou. Complex: el nom i el botó (i).
            bool complex = _producte.TeInformacio;
            Posar(nom, complex ? TextosDeBotiga.Nom(_producte) : null);
            Posar(contingut, complex ? null : TextosDeBotiga.Contingut(_producte));
            if (botoInfo != null && !botoInfo.gameObject.activeSelf) botoInfo.gameObject.SetActive(true);

            // El pase comprat: la targeta passa a ser la de recollir el del dia.
            if (EsElPase && g.PaseActiu)
            {
                MostrarX2(false);
                string gemes = FormatadorDeNombres.Doblers(g.GemesDelPasePerDia) + Icones.Gema;
                Posar(preu, g.PotRecollirElPase ? Textos.F("botiga.recollir_gemes", gemes) : Textos.T("botiga.dema"));
                if (boto != null) boto.interactable = g.PotRecollirElPase;
                Posar(textLimit, Textos.F("botiga.dies_pase", g.DiesDelPase));
                Posar(textTemps, null);
                Etiqueta(null);
                return;
            }

            EstatDeProducte estat = g.Estat(_producte);
            Posar(preu, TextDelPreu(g, estat));
            if (boto != null) boto.interactable = estat == EstatDeProducte.Disponible;
            MostrarX2(_producte.dobleAmbAnunci && _producte.pagament == TipusDePagament.Gratis &&
                      estat == EstatDeProducte.Disponible);

            int restants = g.Restants(_producte);
            Posar(textLimit, restants >= 0 && estat != EstatDeProducte.Esgotat ? Textos.F("botiga.queden", restants) : null);

            double oferta = g.SegonsDOferta(_producte);
            Posar(textTemps, oferta > 0 && estat != EstatDeProducte.Esgotat
                ? Textos.F("botiga.acaba", FormatadorDeNombres.TempsCurt(oferta)) : null);

            string text = _producte.etiqueta.Text;
            if (_producte.doblePrimeraCompra && g.Vegades(_producte) == 0) text = Textos.T("botiga.x2_primera");
            Etiqueta(text);
        }

        private string TextDelPreu(GestorDeBotiga g, EstatDeProducte estat)
        {
            switch (estat)
            {
                case EstatDeProducte.Esgotat:
                    return Textos.T(_producte.EsPermanent || _producte.limit == 1 ? "botiga.comprat" : "botiga.esgotat");
                case EstatDeProducte.Caducat:
                    return Textos.T("botiga.caducat");
                case EstatDeProducte.Esperant:
                    return Textos.F("botiga.torna", FormatadorDeNombres.TempsCurt(g.SegonsFinsDisponible(_producte)));
            }

            switch (_producte.pagament)
            {
                case TipusDePagament.Gratis: return Textos.T("botiga.preu_gratis");
                case TipusDePagament.Anunci: return Textos.T(g.SenseAnuncis ? "botiga.preu_gratis" : "botiga.anunci");
                case TipusDePagament.Gemes: return FormatadorDeNombres.Doblers(_producte.preuEnGemes) + Icones.Gema;
                default: return g.PreuReal(_producte);
            }
        }

        private void MostrarX2(bool visible)
        {
            if (botoX2Anunci == null) return;
            if (botoX2Anunci.gameObject.activeSelf != visible) botoX2Anunci.gameObject.SetActive(visible);
            if (visible && textX2Anunci != null) textX2Anunci.text = Textos.F("anunci.xn",
                FormatadorDeNombres.Factor(GestorDeBotiga.Instancia != null ? GestorDeBotiga.Instancia.FactorDelVideoDeRegal : 2));
        }

        private void ComprarDoble()
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null || _producte == null) return;
            g.ComprarDoblantAmbAnunci(_producte, donades =>
            {
                if (_panell != null) _panell.Rebut(donades, (RectTransform)transform, true);
            });
        }

        private void Etiqueta(string text)
        {
            bool hi = !string.IsNullOrEmpty(text);
            if (arrelDeLEtiqueta != null && arrelDeLEtiqueta.activeSelf != hi) arrelDeLEtiqueta.SetActive(hi);
            if (etiqueta != null) etiqueta.text = hi ? text : string.Empty;
        }

        private static void Posar(TMP_Text t, string text)
        {
            if (t == null) return;
            bool hi = !string.IsNullOrEmpty(text);
            if (t.gameObject.activeSelf != hi) t.gameObject.SetActive(hi);
            if (hi) t.text = text;
        }

        public void Comprar()
        {
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null || _producte == null) return;

            if (_producte.obreElCalendari)
            {
                if (PanellDelCalendari.Instancia != null) PanellDelCalendari.Instancia.Obrir((RectTransform)transform);
                else Debug.LogWarning("TargetaDeProducte: no hi ha cap PanellDelCalendari (munta la cuina a UIGlobal)");
                return;
            }

            if (EsElPase && g.PaseActiu)
            {
                int gemes = g.RecollirElPase();
                if (gemes > 0 && _panell != null)
                    _panell.Rebut(new List<Recompensa> { new Recompensa { tipus = TipusDeRecompensa.Gemes, quantitat = gemes } },
                                  (RectTransform)transform, false);
                return;
            }

            bool primera = _producte.doblePrimeraCompra && g.Vegades(_producte) == 0;
            g.Comprar(_producte, donades =>
            {
                if (_panell != null) _panell.Rebut(donades, (RectTransform)transform, primera);
            });
        }
    }
}
