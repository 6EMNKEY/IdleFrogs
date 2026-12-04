using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El panell d'un pantà: el control de diners a ingredients (al màxim de
    // diners, x2 i cap ingredient; al màxim d'ingredients, la meitat de temps
    // per ingredient i cap diner) i quines mosques caça (una o més de les que
    // permet; les dels pantans més endins es desbloquegen més tard).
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
        [Tooltip("\"1 cada 40 s per granota\"")]
        [SerializeField] private TMP_Text textIngredients;

        [Header("Mosques que caça")]
        [SerializeField] private RectTransform contingut;
        [Tooltip("El botó de mostra, apagat")]
        [SerializeField] private BotoDIngredient plantilla;

        private Panta _panta;
        private readonly List<BotoDIngredient> _botons = new List<BotoDIngredient>();

        public bool EstaObert => arrel != null && arrel.activeSelf;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (plantilla != null) plantilla.gameObject.SetActive(false);
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
            if (control != null)
            {
                control.minValue = 0; control.maxValue = 1;
                control.onValueChanged.AddListener(v =>
                {
                    if (_panta != null && GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.CanviarControl(_panta.Index, v);
                    RefrescarTextos();
                });
            }
            if (arrel != null) arrel.SetActive(false);
        }

        private void OnDestroy()
        {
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
            if (control != null) control.SetValueWithoutNotify(g.Control(panta.Index).ingredients);
            Refrescar();
        }

        public void Tancar()
        {
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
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
            ControlDePanta c = g.Control(_panta.Index);
            for (int i = 0; i < _botons.Count; i++)
            {
                bool hi = i < tots.Count;
                _botons[i].gameObject.SetActive(hi);
                if (!hi) continue;
                IngredientSO ing = tots[i];
                bool permes = ModelDeCuina.Permes(ing.Def, g.Territori, _panta.Index);
                _botons[i].Omplir(ing, permes, c.seleccionats.Contains(ing.id));
            }
            RefrescarTextos();
        }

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
                    : Textos.F("panta.ingredients", FormatadorDeNombres.TempsCurt(config.segonsPerIngredient / (2 * s)));
        }

        private void Alternar(BotoDIngredient b)
        {
            if (_panta == null || GestorDeLaCuina.Instancia == null || b.Ingredient == null) return;
            bool fet = GestorDeLaCuina.Instancia.AlternarIngredient(_panta.Index, b.Ingredient.id);
            GestorDAudio.Sonar(fet ? So.Toc : So.Error);
            Refrescar();
        }
    }
}
