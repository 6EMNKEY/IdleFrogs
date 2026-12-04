using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El panell d'un pantà: el control de diners a ingredients (al màxim de
    // diners, x2 i cap ingredient; al màxim d'ingredients, la meitat de temps
    // per mosca i cap diner) i quines mosques caça: tantes com granotes té (si
    // n'hi ha de permeses), cadascuna amb el seu temps; les dels pantans més
    // endins es desbloquegen més tard.
    public class PanellDelPanta : MonoBehaviour
    {
        public static PanellDelPanta Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private TMP_Text textTitol;
        [SerializeField] private Button botoTancar;

        [Header("Diners ↔ ingredients")]
        [SerializeField] private Slider control;
        [Tooltip("\"Diners x1,0\"")]
        [SerializeField] private TMP_Text textDiners;
        [Tooltip("\"Ingredients x1,0\"")]
        [SerializeField] private TMP_Text textIngredients;

        [Header("Mosques que caça")]
        [Tooltip("\"Mosques que caça: 2/3 (1 per granota)\"")]
        [SerializeField] private TMP_Text textMosques;
        [SerializeField] private RectTransform contingut;
        [Tooltip("El botó de mostra, apagat")]
        [SerializeField] private BotoDIngredient plantilla;

        private Panta _panta;
        private readonly List<BotoDIngredient> _botons = new List<BotoDIngredient>();

        public bool EstaObert => arrel != null && arrel.activeSelf;
        public Panta Panta => _panta;
        // Per a la guia: on són les peces.
        public RectTransform Control => control != null ? (RectTransform)control.transform : null;
        public RectTransform Mosques => contingut != null ? (RectTransform)contingut.parent.parent : null;
        public RectTransform Tancament => botoTancar != null ? (RectTransform)botoTancar.transform : null;
        public static event System.Action EnMoureElControl;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (plantilla != null) plantilla.gameObject.SetActive(false);
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            if (control != null)
            {
                // Per trams: 0, 0,25, 0,5, 0,75 i 1.
                control.minValue = 0; control.maxValue = ModelDeCuina.TramsDelControl;
                control.wholeNumbers = true;
                control.onValueChanged.AddListener(v =>
                {
                    if (_panta != null && GestorDeLaCuina.Instancia != null)
                        GestorDeLaCuina.Instancia.CanviarControl(_panta.Index, v / ModelDeCuina.TramsDelControl);
                    GestorDAudio.Sonar(So.Toc);
                    EnMoureElControl?.Invoke();
                    Refrescar();
                });
            }
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            if (Instancia == this) Instancia = null;
        }

        public void Obrir(Panta panta)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (panta == null || g == null) return;
            _panta = panta;
            GestorDAudio.Sonar(So.Obrir);
            if (arrel != null) { arrel.SetActive(true); arrel.transform.SetAsLastSibling(); }
            if (textTitol != null) textTitol.text = panta.NomVisible;
            if (control != null)
                control.SetValueWithoutNotify(Mathf.Round(ModelDeCuina.ArrodonirControl(g.Control(panta.Index).ingredients) * ModelDeCuina.TramsDelControl));
            // Les barres de progrés avancen mentre és obert.
            g.EnCanvi -= Refrescar;
            g.EnCanvi += Refrescar;
            Refrescar();
        }

        public void Tancar()
        {
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            _panta = null;
        }

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (_panta == null || g == null) return;
            List<IngredientSO> tots = g.DelTerritori();
            while (_botons.Count < tots.Count)
            {
                BotoDIngredient b = Instantiate(plantilla, contingut);
                b.gameObject.SetActive(true);
                b.EnTocar += Alternar;
                _botons.Add(b);
            }
            int maxim = Maxim(g);
            g.Retallar(_panta.Index, maxim);
            ControlDePanta c = g.Control(_panta.Index);
            ReceptariDeCuina r = g.Receptari;
            float s = c.ingredients;
            for (int i = 0; i < _botons.Count; i++)
            {
                bool hi = i < tots.Count;
                _botons[i].gameObject.SetActive(hi);
                if (!hi) continue;
                IngredientSO ing = tots[i];
                bool permes = ModelDeCuina.Permes(ing.Def, g.Territori, _panta.Index);
                double base_ = r != null ? r.SegonsDeCaca(ing.id) : ing.segonsDeCaca;
                // Amb el control a tot diners no se'n caça cap (-1: una X).
                double segons = s > 0.001f ? base_ / (2 * s) : -1;
                _botons[i].Omplir(ing, permes, c.seleccionats.Contains(ing.id), segons, _panta.ProgresDeLaMosca(ing.id), g.Ple);
            }
            if (textMosques != null) textMosques.text = Textos.F("panta.mosques_n", c.seleccionats.Count, maxim);
            RefrescarTextos();
        }

        private int Maxim(GestorDeLaCuina g) => g.MaximDeMosques(_panta.Index, Mathf.Max(1, _panta.GranotesActives));

        private void RefrescarTextos()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            CuinaConfigSO config = CuinaConfigSO.Actual;
            if (_panta == null || g == null || config == null) return;
            float s = g.Control(_panta.Index).ingredients;
            // Respecte al mig: tot diners x2, tot ingredients x0.
            if (textDiners != null) textDiners.text = Textos.F("panta.diners", FormatadorDeNombres.Factor(2 * (1 - s)));
            if (textIngredients != null)
                textIngredients.text = s <= 0.001f ? Textos.T("panta.sense_ingredients")
                    : Textos.F("panta.ingredients", FormatadorDeNombres.Factor(2 * s));
        }

        private void Alternar(BotoDIngredient b)
        {
            if (_panta == null || GestorDeLaCuina.Instancia == null || b.Ingredient == null) return;
            bool fet = GestorDeLaCuina.Instancia.AlternarIngredient(_panta.Index, b.Ingredient.id, Maxim(GestorDeLaCuina.Instancia));
            GestorDAudio.Sonar(fet ? So.Toc : So.Error);
            Refrescar();
        }
    }
}
