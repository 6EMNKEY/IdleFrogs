using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una mosca al panell del pantà: tocar-la l'activa o la treu. Diu el que
    // tarda a caçar-se (amb el control d'ara) i, si s'està caçant, on va la
    // granota que la porta més avançada. Les que aquest pantà encara no pot
    // caçar surten fosques amb "Des del pantà N".
    public class BotoDIngredient : MonoBehaviour
    {
        [SerializeField] private Button boto;
        [SerializeField] private Image icona;
        [Tooltip("Es veu quan està triada")]
        [SerializeField] private GameObject marca;
        [SerializeField] private TMP_Text textNom;
        [Tooltip("\"Des del pantà 3\"")]
        [SerializeField] private TMP_Text textBloqueig;
        [Tooltip("El que tarda a caçar-se: \"3m\"")]
        [SerializeField] private TMP_Text textTemps;
        [Tooltip("La barra de baix (el fons); s'amaga si no es caça")]
        [SerializeField] private GameObject barra;
        [Tooltip("L'emplenat de la barra: se li mou l'ancoratge de la dreta")]
        [SerializeField] private RectTransform progres;
        [SerializeField] private Image fons;
        [SerializeField] private Color colorTriat = new Color(0.55f, 0.85f, 0.45f);
        [SerializeField] private Color colorNormal = new Color(0.9f, 0.85f, 0.75f);
        [SerializeField] private Color colorBloquejat = new Color(0.45f, 0.45f, 0.45f);

        public IngredientSO Ingredient { get; private set; }
        public event System.Action<BotoDIngredient> EnTocar;

        private void Awake()
        {
            if (boto != null) boto.onClick.AddListener(() => EnTocar?.Invoke(this));
        }

        // segons: el que tarda amb el control d'ara (-1: no se'n caça, tot
        // diners; surt una X vermella). avanc: de 0 a 1 (-1 si no
        // la caça cap granota). rebostPle: la té a punt però no hi cap.
        public void Omplir(IngredientSO ing, bool permes, bool triat, double segons, double avanc, bool rebostPle)
        {
            Ingredient = ing;
            IconesDeCuina.Posar(icona, ing.id);
            if (icona != null && !permes) icona.color = new Color(icona.color.r, icona.color.g, icona.color.b, 0.35f);
            if (textNom != null) textNom.text = ing.NomVisible;

            string avis = !permes ? Textos.F("panta.des_del", ing.pantaMinim + 1)
                        : triat && avanc >= 1 && rebostPle ? Textos.T("panta.rebost_ple")
                        : string.Empty;
            if (textBloqueig != null) textBloqueig.text = avis;
            if (textTemps != null)
                textTemps.text = !string.IsNullOrEmpty(avis) ? string.Empty
                    : segons < 0 ? "<color=#C62828>X</color>"
                    : FormatadorDeNombres.TempsCurt(segons);

            bool caca = permes && triat && avanc >= 0;
            if (barra != null) barra.SetActive(caca);
            if (progres != null && caca)
            {
                progres.anchorMin = new Vector2(0f, progres.anchorMin.y);
                progres.anchorMax = new Vector2(Mathf.Clamp01((float)avanc), progres.anchorMax.y);
            }

            if (marca != null) marca.SetActive(permes && triat);
            if (fons != null) fons.color = !permes ? colorBloquejat : triat ? colorTriat : colorNormal;
            if (boto != null) boto.interactable = permes;
        }
    }
}
