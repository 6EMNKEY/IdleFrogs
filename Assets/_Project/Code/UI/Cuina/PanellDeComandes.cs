using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Les comandes del territori, com un tauler de notes: a l'esquerra, una
    // nota per comanda (què paga, el rang i si ja la pots enviar); a la
    // dreta, la triada: el client, què paga, el rang, què demana amb el que
    // en tens, i els botons de descartar (en tarda més a venir una altra) i
    // d'enviar.
    public class PanellDeComandes : MonoBehaviour
    {
        public static PanellDeComandes Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoTancar;

        [Header("Les notes")]
        [SerializeField] private RectTransform contingut;
        [SerializeField] private TargetaDeComanda plantilla;

        [Header("El detall de la triada")]
        [Tooltip("El client que la porta")]
        [SerializeField] private Image retrat;
        [Tooltip("Opcional: el nom del client de la comanda triada")]
        [SerializeField] private TMP_Text textNomDelClient;
        [SerializeField] private TMP_Text textRecompensa;
        [SerializeField] private Image insignia;
        [SerializeField] private TMP_Text textRang;
        [Tooltip("\"Rang A · x2,3\"")]
        [SerializeField] private TMP_Text textMultiplicador;
        [SerializeField] private RectTransform linies;
        [SerializeField] private CasellaDeCuina plantillaDeLinia;
        [SerializeField] private Button botoEnviar;
        [SerializeField] private Button botoDescartar;
        [Tooltip("Sense cap comanda triada (o el lloc espera la següent)")]
        [SerializeField] private TMP_Text textBuit;

        [Header("A baix")]
        [Tooltip("Ja no es fa servir (el panell no porta a la cuina): s'amaga")]
        [SerializeField] private Button botoCuina;
        [Tooltip("\"123/300\"")]
        [SerializeField] private TMP_Text textInventari;

        private readonly List<TargetaDeComanda> _targetes = new List<TargetaDeComanda>();
        private readonly List<CasellaDeCuina> _linies = new List<CasellaDeCuina>();
        private Sprite _insigniaPerDefecte;
        private int _seleccionada = -1;

        public bool EstaObert => arrel != null && arrel.activeSelf;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (plantilla != null) plantilla.gameObject.SetActive(false);
            if (plantillaDeLinia != null) plantillaDeLinia.gameObject.SetActive(false);
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            if (botoEnviar != null) botoEnviar.onClick.AddListener(Enviar);
            if (botoDescartar != null) botoDescartar.onClick.AddListener(Descartar);
            if (botoCuina != null) botoCuina.gameObject.SetActive(false);
            if (insignia != null) _insigniaPerDefecte = insignia.sprite;
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            if (Instancia == this) Instancia = null;
        }

        // seleccionada: la que es mostra al detall (-1: la primera que hi hagi).
        public void Obrir(int seleccionada = -1)
        {
            if (GestorDeLaCuina.Instancia == null || !GestorDeLaCuina.Instancia.ComandesObertes) return;
            if (VentallDeComanda.Instancia != null) VentallDeComanda.Instancia.Tancar();
            _seleccionada = seleccionada;
            GestorDAudio.Sonar(So.Obrir);
            if (arrel != null) { arrel.SetActive(true); arrel.transform.SetAsLastSibling(); }
            GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            GestorDeLaCuina.Instancia.EnCanvi += Refrescar;
            Refrescar();
            Analitica.Panell("Comandes", true);
        }

        public void Tancar()
        {
            Analitica.Panell("Comandes", false);
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
        }

        private static bool Activa(GestorDeLaCuina g, int i) =>
            i >= 0 && i < g.Comandes.Count && g.Comandes[i] != null && g.Comandes[i].activa;

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (!EstaObert || g == null) return;
            IReadOnlyList<ComandaGuardada> comandes = g.Comandes;

            // Si la triada ja no hi és (enviada o descartada), la primera que hi hagi.
            if (!Activa(g, _seleccionada))
            {
                _seleccionada = -1;
                for (int i = 0; i < comandes.Count; i++) if (Activa(g, i)) { _seleccionada = i; break; }
            }

            while (_targetes.Count < comandes.Count)
            {
                TargetaDeComanda t = Instantiate(plantilla, contingut);
                TargetaDeComanda aquesta = t;
                if (t.Boto != null) t.Boto.onClick.AddListener(() =>
                {
                    aquesta.Balancejar();
                    Triar(aquesta.Index);
                });
                _targetes.Add(t);
            }
            for (int i = 0; i < _targetes.Count; i++)
            {
                bool hi = i < comandes.Count;
                _targetes[i].gameObject.SetActive(hi);
                if (!hi) continue;
                _targetes[i].Index = i;
                _targetes[i].Omplir(comandes[i], i == _seleccionada);
            }

            RefrescarDetall(g);
            if (textInventari != null) textInventari.text = Textos.F("cuina.inventari", g.Total, g.Capacitat);
        }

        private void RefrescarDetall(GestorDeLaCuina g)
        {
            bool hi = Activa(g, _seleccionada);
            ComandaGuardada c = hi ? g.Comandes[_seleccionada] : null;

            if (textBuit != null)
            {
                textBuit.gameObject.SetActive(!hi);
                textBuit.text = Textos.T("comandes.cap");
            }
            if (retrat != null)
            {
                retrat.gameObject.SetActive(hi);
                Sprite s = hi && TaulellDeComandes.Instancia != null ? TaulellDeComandes.Instancia.DibuixPer(c.numero) : null;
                retrat.sprite = s != null ? s : FormesDeMostra.Cercle;
                retrat.preserveAspect = true;
            }
            if (textRecompensa != null)
                textRecompensa.text = hi ? $"{FormatadorDeNombres.Doblers(g.Recompensa(c))} {Icones.Moneda}" : string.Empty;
            if (textNomDelClient != null) textNomDelClient.text = hi ? IconesDeCuina.NomDelClient(c.numero) : string.Empty;
            if (insignia != null) insignia.gameObject.SetActive(hi);
            if (hi) IconesDeCuina.PosarRang(insignia, textRang, c.rang, _insigniaPerDefecte);
            else if (textRang != null) textRang.text = string.Empty;
            if (textMultiplicador != null)
            {
                CuinaConfigSO config = CuinaConfigSO.Actual;
                double mult = hi && config != null && c.rang >= 0 && c.rang < config.rangs.Length ? config.rangs[c.rang].multiplicador : 1;
                textMultiplicador.text = hi ? Textos.F("comandes.rang", IconesDeCuina.NomDelRang(c.rang), FormatadorDeNombres.Factor(mult)) : string.Empty;
            }

            int n = hi ? c.linies.Count : 0;
            while (_linies.Count < n) _linies.Add(Instantiate(plantillaDeLinia, linies));
            for (int i = 0; i < _linies.Count; i++)
            {
                bool l = i < n;
                _linies[i].gameObject.SetActive(l);
                if (!l) continue;
                LiniaDeComanda li = c.linies[i];
                int tinc = g.Quantitat(li.id);
                string color = tinc >= li.quantitat ? "#2E7D32" : "#C62828";
                _linies[i].Omplir(li.id, $"<color={color}>{tinc}/{li.quantitat}</color>");
            }

            if (botoEnviar != null)
            {
                botoEnviar.gameObject.SetActive(hi);
                if (hi) CompraAmbGemes.Pintar(botoEnviar, g.PotServir(_seleccionada));
            }
            if (botoDescartar != null) botoDescartar.gameObject.SetActive(hi);
        }

        private void Triar(int i)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || !Activa(g, i)) return;
            _seleccionada = i;
            GestorDAudio.Sonar(So.Toc);
            Refrescar();
        }

        private void Enviar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || !Activa(g, _seleccionada)) return;
            Vector2 punt = EfecteDeRecompensa.PuntDePantalla((RectTransform)botoEnviar.transform);
            // Si en falta alguna cosa: "Et falta això" (gemes o anunci).
            if (!g.PotServir(_seleccionada))
            {
                ElQueFalta.Oferir(_seleccionada, d => Cobrat(punt, d));
                return;
            }
            Cobrat(punt, g.Servir(_seleccionada));
        }

        private static void Cobrat(Vector2 punt, double diners)
        {
            if (diners <= 0) return;
            GestorDAudio.Sonar(So.Recompensa);
            if (EfecteDeRecompensa.Instancia != null) EfecteDeRecompensa.Instancia.Llancar(TipusDeMoneda.Doblers, punt, diners);
        }

        private void Descartar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null || !Activa(g, _seleccionada)) return;
            int i = _seleccionada;
            FinestraDeConfirmacio.Preguntar(Textos.T("comandes.rebutjar"), Textos.T("comandes.rebutjar_text"), () =>
            {
                if (g.Rebutjar(i)) GestorDAudio.Sonar(So.Cancellar);
            });
        }
    }
}
