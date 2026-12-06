using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // Una casella: només la icona i, a la cantonada de baix a la dreta, el
    // número. Un plat a la cua (amb la barra de progrés el primer; tocar-lo
    // el treu i torna els ingredients) o una cosa de l'inventari (quantes en
    // tens). Mantenir-la premuda diu què és (InfoDObjecte).
    public class CasellaDeCuina : MonoBehaviour
    {
        [SerializeField] private Button boto;
        [SerializeField] private Image icona;
        [SerializeField] private TMP_Text text;
        [Tooltip("Opcional: la barra que s'omple (se li canvia l'amplada amb l'àncora)")]
        [SerializeField] private RectTransform progres;

        public int Index { get; set; }
        public Button Boto => boto;

        // Una cosa que no és de la cuina (un objecte de la botiga): el dibuix o, sense, un quadrat del color.
        public void OmplirAmb(Sprite dibuix, Color color, string numero)
        {
            if (icona != null)
            {
                icona.sprite = dibuix;
                icona.color = dibuix != null ? Color.white : color;
                icona.preserveAspect = true;
            }
            if (text != null) text.text = numero ?? string.Empty;
            if (progres != null) progres.gameObject.SetActive(false);
        }

        public void Omplir(string id, string numero, double progresDe0a1 = -1)
        {
            IconesDeCuina.Posar(icona, id);
            InfoDObjecte.Posar(gameObject, id);
            if (text != null) text.text = numero ?? string.Empty;
            if (progres != null)
            {
                bool hi = progresDe0a1 >= 0;
                progres.gameObject.SetActive(hi);
                if (hi) progres.anchorMax = new Vector2(Mathf.Clamp01((float)progresDe0a1), progres.anchorMax.y);
            }
        }
    }
}
