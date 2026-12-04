using UnityEngine;

namespace IdleFrogs.Game
{
    // Una mosca ingredient (no dona diners: va a l'inventari del territori i
    // serveix per a les comandes i per cuinar). Les caça una granota quan el
    // seu pantà té el control cap als ingredients.
    [CreateAssetMenu(fileName = "Ingredient", menuName = "IdleFrogs/Cuina/Ingredient")]
    public class IngredientSO : ScriptableObject
    {
        [Tooltip("Estable: el guardat hi apunta. No el canviïs un cop publicat")]
        public string id;
        public TextTraduit nom;
        public Sprite icona;
        [Tooltip("Per als quadrats de mostra i la bombolla")]
        public Color color = Color.white;

        [Header("On es pot caçar")]
        [Tooltip("El territori (0 = el primer) on apareix. Als següents, a qualsevol pantà")]
        [Min(0)] public int territori;
        [Tooltip("Al seu territori, a partir de quin pantà (0 = el primer) es pot caçar")]
        [Min(0)] public int pantaMinim;

        public string NomVisible
        {
            get
            {
                string t = nom.Text;
                return string.IsNullOrEmpty(t) ? name : t;
            }
        }

        public DefIngredient Def => new DefIngredient(id, territori, pantaMinim);
    }
}
