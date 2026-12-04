using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una mosca al panell del pantà: tocar-la l'activa o la treu. Les que
    // aquest pantà encara no pot caçar surten fosques amb "Pantà N".
    public class BotoDIngredient : MonoBehaviour
    {
        [SerializeField] private Button boto;
        [SerializeField] private Image icona;
        [Tooltip("Es veu quan està triada")]
        [SerializeField] private GameObject marca;
        [SerializeField] private TMP_Text textNom;
        [Tooltip("\"Des del pantà 3\"")]
        [SerializeField] private TMP_Text textBloqueig;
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

        public void Omplir(IngredientSO ing, bool permes, bool triat)
        {
            Ingredient = ing;
            IconesDeCuina.Posar(icona, ing.id);
            if (icona != null && !permes) icona.color = new Color(icona.color.r, icona.color.g, icona.color.b, 0.35f);
            if (textNom != null) textNom.text = ing.NomVisible;
            if (textBloqueig != null) textBloqueig.text = permes ? string.Empty : Textos.F("panta.des_del", ing.pantaMinim + 1);
            if (marca != null) marca.SetActive(permes && triat);
            if (fons != null) fons.color = !permes ? colorBloquejat : triat ? colorTriat : colorNormal;
            if (boto != null) boto.interactable = permes;
        }
    }
}
