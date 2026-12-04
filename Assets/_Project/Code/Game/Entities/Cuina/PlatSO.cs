using System;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFrogs.Game
{
    [Serializable]
    public class QuantitatDIngredient
    {
        public IngredientSO ingredient;
        [Min(1)] public int quantitat = 1;
    }

    // Un plat que es cuina barrejant ingredients (a la cua de la cuina).
    [CreateAssetMenu(fileName = "Plat", menuName = "IdleFrogs/Cuina/Plat")]
    public class PlatSO : ScriptableObject
    {
        [Tooltip("Estable: el guardat hi apunta")]
        public string id;
        public TextTraduit nom;
        public Sprite icona;
        public Color color = Color.white;
        public List<QuantitatDIngredient> ingredients = new List<QuantitatDIngredient>();
        [Tooltip("El que tarda a fer-se a la cuina")]
        [Min(0.1f)] public float segonsDeCuina = 6f;

        public string NomVisible
        {
            get
            {
                string t = nom.Text;
                return string.IsNullOrEmpty(t) ? name : t;
            }
        }

        public DefPlat Def
        {
            get
            {
                var l = new List<(string, int)>();
                foreach (QuantitatDIngredient q in ingredients)
                    if (q != null && q.ingredient != null) l.Add((q.ingredient.id, q.quantitat));
                return new DefPlat(id, l, segonsDeCuina);
            }
        }
    }
}
