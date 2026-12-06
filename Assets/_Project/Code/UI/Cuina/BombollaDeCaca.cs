using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La bombolla d'una mosca caçada que espera a la cistella, al prefab del
    // pantà (Panta → Bombolla De Caca): s'hi pot moure, canviar el dibuix i
    // la mida de la icona. Tocar-la les recull (TocDeLaBombolla). Si n'hi ha
    // més d'una, CacesDelPanta en fa còpies cap a la dreta.
    public class BombollaDeCaca : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer fons;
        [SerializeField] private SpriteRenderer icona;
        [Tooltip("La icona: la part de l'alçada de la bombolla que ocupa")]
        [Range(0.2f, 1.2f)] [SerializeField] private float midaDeLaIcona = 0.8f;
        [Tooltip("Unitats del món entre una bombolla i la següent")]
        [Min(0f)] [SerializeField] private float separacio = 0.1f;
        [Tooltip("Quant puja i baixa, en unitats del món")]
        [Min(0f)] [SerializeField] private float bot = 0.05f;

        public float Pas => (fons != null ? fons.bounds.size.x : 1f) + separacio;
        public float Bot => bot;

        public void PosarIcona(string id)
        {
            if (icona == null) return;
            IconesDeCuina.Posar(icona, id);
            float alcada = fons != null && fons.sprite != null ? fons.sprite.bounds.size.y : 1f;
            float mida = icona.sprite != null ? Mathf.Max(icona.sprite.bounds.size.x, icona.sprite.bounds.size.y) : 1f;
            icona.transform.localScale = Vector3.one * (midaDeLaIcona * alcada / Mathf.Max(0.01f, mida));
        }
    }
}
