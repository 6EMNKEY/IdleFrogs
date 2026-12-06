using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Un plat al catàleg de la cuina: què porta (la icona de cada cosa amb
    // "tens/cal" a baix a la dreta) i el temps. Tocar-lo el posa a la cua; també es pot arrossegar a la cua.
    // Arrossegar amunt i avall fa córrer el catàleg (el ScrollRect).
    public class TargetaDeRecepta : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Button boto;
        [SerializeField] private Image icona;
        [SerializeField] private TMP_Text textNom;
        [Tooltip("On van les icones dels ingredients")]
        [SerializeField] private RectTransform ingredients;
        [Tooltip("Una icona amb el seu número (\"2/3\") a baix a la dreta, apagada")]
        [SerializeField] private Image plantillaDIngredient;
        [SerializeField] private Color colorSiNHiHa = new Color(0.18f, 0.49f, 0.2f);
        [SerializeField] private Color colorSiFalta = new Color(0.78f, 0.16f, 0.16f);
        [SerializeField] private TMP_Text textTemps;
        [Tooltip("\"Es desbloqueja més endavant\"")]
        [SerializeField] private TMP_Text textBloqueig;
        [SerializeField] private Image fons;
        [SerializeField] private Color colorNormal = new Color(0.95f, 0.9f, 0.8f);
        [SerializeField] private Color colorSensePerFer = new Color(0.8f, 0.75f, 0.7f);
        [SerializeField] private Color colorBloquejat = new Color(0.5f, 0.5f, 0.5f);

        public PlatSO Plat { get; private set; }
        private readonly List<Image> _ingredients = new List<Image>();
        private PanellDeCuina _panell;
        private ScrollRect _scroll;
        private bool _arrossegant, _delScroll;

        private void Awake()
        {
            if (boto != null) boto.onClick.AddListener(() => { if (_panell != null && !_arrossegant) _panell.Encuar(Plat); });
            _scroll = GetComponentInParent<ScrollRect>();
            if (plantillaDIngredient != null) plantillaDIngredient.gameObject.SetActive(false);
        }

        public void Omplir(PlatSO plat, PanellDeCuina panell)
        {
            Plat = plat;
            _panell = panell;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool obert = g != null && g.PlatDesbloquejat(plat);
            bool pot = obert && g.TeElsIngredients(plat);

            IconesDeCuina.Posar(icona, plat.id);
            InfoDObjecte.Posar(gameObject, plat.id);
            if (textNom != null) textNom.text = plat.NomVisible;
            if (textTemps != null) textTemps.text = FormatadorDeNombres.TempsCurt(plat.segonsDeCuina);
            if (textBloqueig != null) textBloqueig.text = obert ? string.Empty : Textos.T("cuina.bloquejat");
            if (fons != null) fons.color = !obert ? colorBloquejat : pot ? colorNormal : colorSensePerFer;
            // Bloquejat, només l'avís (les icones, a sota, quedarien tapades).
            if (ingredients != null) ingredients.gameObject.SetActive(obert);
            if (ingredients == null || plantillaDIngredient == null || !obert) return;
            int n = 0;
            foreach (QuantitatDIngredient q in plat.ingredients)
            {
                if (q?.ingredient == null) continue;
                if (_ingredients.Count <= n) _ingredients.Add(Instantiate(plantillaDIngredient, ingredients));
                Image img = _ingredients[n++];
                img.gameObject.SetActive(true);
                IconesDeCuina.Posar(img, q.ingredient.id);
                img.raycastTarget = true;
                InfoDObjecte.Posar(img.gameObject, q.ingredient.id);
                int tinc = g != null ? g.Quantitat(q.ingredient.id) : 0;
                TMP_Text t = img.GetComponentInChildren<TMP_Text>(true);
                if (t != null)
                {
                    t.text = $"{Mathf.Min(tinc, q.quantitat)}/{q.quantitat}";
                    t.color = tinc >= q.quantitat ? colorSiNHiHa : colorSiFalta;
                }
            }
            for (int i = n; i < _ingredients.Count; i++) _ingredients[i].gameObject.SetActive(false);
        }

        // Arrossegar: de costat és portar-lo a la cua; amunt i avall, el scroll.
        public void OnBeginDrag(PointerEventData e)
        {
            _delScroll = Mathf.Abs(e.delta.y) > Mathf.Abs(e.delta.x);
            if (_delScroll)
            {
                if (_scroll != null) _scroll.OnBeginDrag(e);
                return;
            }
            _arrossegant = true;
            if (_panell != null) _panell.ComencarArrossegament(Plat, e.position);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_delScroll) { if (_scroll != null) _scroll.OnDrag(e); return; }
            if (_panell != null) _panell.MoureArrossegament(e.position);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_delScroll) { if (_scroll != null) _scroll.OnEndDrag(e); _delScroll = false; return; }
            if (_panell != null) _panell.AcabarArrossegament(Plat, e.position);
            // El clic que ve darrere de l'arrossegament no ha de tornar a encuar.
            Invoke(nameof(Deixar), 0.05f);
        }

        private void Deixar() => _arrossegant = false;
    }
}
