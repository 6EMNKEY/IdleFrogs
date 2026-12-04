using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Les comandes del territori: servir-les (si tens el que demanen) o
    // rebutjar-les (en tarda més a venir una altra). Amb poca cosa a
    // l'inventari, tria; si te'n sobra, serveix el que vingui.
    public class PanellDeComandes : MonoBehaviour
    {
        public static PanellDeComandes Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private Button botoTancar;
        [SerializeField] private RectTransform contingut;
        [SerializeField] private TargetaDeComanda plantilla;
        [Tooltip("Obre la cuina")]
        [SerializeField] private Button botoCuina;
        [Tooltip("\"123/300\"")]
        [SerializeField] private TMP_Text textInventari;

        private readonly List<TargetaDeComanda> _targetes = new List<TargetaDeComanda>();
        private int _seleccionada = -1;

        public bool EstaObert => arrel != null && arrel.activeSelf;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (plantilla != null) plantilla.gameObject.SetActive(false);
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            if (botoCuina != null) botoCuina.onClick.AddListener(() =>
            {
                Tancar();
                if (PanellDeCuina.Instancia != null) PanellDeCuina.Instancia.Obrir();
            });
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            if (Instancia == this) Instancia = null;
        }

        // seleccionada: la del client que s'ha tocat (es ressalta).
        public void Obrir(int seleccionada = -1)
        {
            if (GestorDeLaCuina.Instancia == null || !GestorDeLaCuina.Instancia.Activa) return;
            _seleccionada = seleccionada;
            GestorDAudio.Sonar(So.Obrir);
            if (arrel != null) { arrel.SetActive(true); arrel.transform.SetAsLastSibling(); }
            GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            GestorDeLaCuina.Instancia.EnCanvi += Refrescar;
            Refrescar();
        }

        public void Tancar()
        {
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
        }

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (!EstaObert || g == null) return;
            IReadOnlyList<ComandaGuardada> comandes = g.Comandes;
            while (_targetes.Count < comandes.Count)
            {
                TargetaDeComanda t = Instantiate(plantilla, contingut);
                TargetaDeComanda aquesta = t;
                if (t.BotoServir != null) t.BotoServir.onClick.AddListener(() => Servir(aquesta));
                if (t.BotoRebutjar != null) t.BotoRebutjar.onClick.AddListener(() => Rebutjar(aquesta));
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
            if (textInventari != null) textInventari.text = Textos.F("cuina.inventari", g.Total, g.Capacitat);
        }

        private void Servir(TargetaDeComanda t)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null) return;
            if (!g.PotServir(t.Index))
            {
                GestorDAudio.Sonar(So.Error);
                return;
            }
            Vector2 punt = EfecteDeRecompensa.PuntDePantalla((RectTransform)t.BotoServir.transform);
            double diners = g.Servir(t.Index);
            if (diners <= 0) return;
            GestorDAudio.Sonar(So.Recompensa);
            if (EfecteDeRecompensa.Instancia != null) EfecteDeRecompensa.Instancia.Llancar(TipusDeMoneda.Doblers, punt, diners);
        }

        private void Rebutjar(TargetaDeComanda t)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (g == null) return;
            FinestraDeConfirmacio.Preguntar(Textos.T("comandes.rebutjar"), Textos.T("comandes.rebutjar_text"), () =>
            {
                if (g.Rebutjar(t.Index)) GestorDAudio.Sonar(So.Cancellar);
            });
        }
    }
}
