using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una fila del panell del pantà: "Diners" o una mosca (icona, nom, temps)
    // i, al costat, el forat on surten les granotes que s'hi dediquen. S'hi
    // deixa anar una granota (o es toca amb una de triada) per posar-la-hi.
    public class FilaDeMosca : MonoBehaviour, IDropHandler, IPointerClickHandler
    {
        [SerializeField] private Image fons;
        [SerializeField] private Image icona;
        [SerializeField] private TMP_Text textNom;
        [Tooltip("El temps de caça; o \"Des del pantà N\", o \"Rebost ple\"")]
        [SerializeField] private TMP_Text textTemps;
        [Tooltip("On surten les granotes dedicades a aquesta fila")]
        [SerializeField] private RectTransform forat;
        [Tooltip("Una granota petita al forat (es toca per triar-la), apagada")]
        [SerializeField] private Button plantillaDeMini;
        [Tooltip("La barra de la caça (on va la granota més avançada)")]
        [SerializeField] private GameObject barra;
        [SerializeField] private RectTransform progres;
        [SerializeField] private Color colorNormal = new Color(0.95f, 0.9f, 0.78f);
        [SerializeField] private Color colorDiners = new Color(1f, 0.93f, 0.6f);
        [SerializeField] private Color colorBloquejat = new Color(0.55f, 0.55f, 0.55f);

        private PanellDelPanta _panell;
        private readonly List<Button> _minis = new List<Button>();

        public string Id { get; private set; }     // "" = diners
        public bool Permes { get; private set; }
        public RectTransform Forat => forat;

        public void Inicialitzar(PanellDelPanta panell)
        {
            _panell = panell;
            if (plantillaDeMini != null) plantillaDeMini.gameObject.SetActive(false);
        }

        // id buit: la fila de diners (la icona la porta la plantilla).
        public void Omplir(string id, string nom, string temps, bool permes, double avanc)
        {
            Id = id ?? string.Empty;
            Permes = permes;
            bool diners = Id.Length == 0;
            if (!diners) IconesDeCuina.Posar(icona, Id);
            // Mantenir premuda la mosca diu què és (la de diners, res).
            if (icona != null) { icona.raycastTarget = !diners; InfoDObjecte.Posar(icona.gameObject, diners ? null : Id); }
            if (icona != null && !permes) icona.color = new Color(icona.color.r, icona.color.g, icona.color.b, 0.35f);
            if (textNom != null) textNom.text = nom;
            if (textTemps != null) textTemps.text = temps;
            if (fons != null) fons.color = !permes ? colorBloquejat : diners ? colorDiners : colorNormal;
            bool caca = permes && !diners && avanc >= 0;
            if (barra != null) barra.SetActive(caca);
            if (progres != null && caca) progres.anchorMax = new Vector2(Mathf.Clamp01((float)avanc), progres.anchorMax.y);
        }

        // Les granotes que hi ha en aquesta fila (els seus índexs i dibuixos).
        public void Granotes(List<int> quines, Panta panta, int triada)
        {
            while (_minis.Count < quines.Count)
            {
                Button b = Instantiate(plantillaDeMini, forat);
                _minis.Add(b);
            }
            for (int i = 0; i < _minis.Count; i++)
            {
                bool hi = i < quines.Count;
                _minis[i].gameObject.SetActive(hi);
                if (!hi) continue;
                int k = quines[i];
                Image img = _minis[i].image;
                Sprite s = panta != null ? panta.DibuixDeLaGranota(k) : null;
                if (img != null)
                {
                    img.sprite = s;
                    img.color = k == triada ? new Color(1f, 0.85f, 0.4f) : Color.white;
                    img.preserveAspect = true;
                }
                TMP_Text t = _minis[i].GetComponentInChildren<TMP_Text>(true);
                if (t != null) t.text = (k + 1).ToString();
                _minis[i].onClick.RemoveAllListeners();
                _minis[i].onClick.AddListener(() => _panell.Triar(k));
                // També s'arrossega d'aquesta fila a una altra.
                MiniDeGranota mini = _minis[i].GetComponent<MiniDeGranota>();
                if (mini == null) mini = _minis[i].gameObject.AddComponent<MiniDeGranota>();
                mini.Inicialitzar(_panell, k);
            }
        }

        public void OnDrop(PointerEventData e)
        {
            if (e.pointerDrag == null || _panell == null) return;
            // El fantasma fora ja: assignar refà les files i la mini que s'arrossegava
            // es pot apagar abans de rebre OnEndDrag.
            _panell.AcabarArrossegament();
            FitxaDeGranota f = e.pointerDrag.GetComponent<FitxaDeGranota>();
            if (f != null) { _panell.Assignar(f.Index, this); return; }
            MiniDeGranota m = e.pointerDrag.GetComponent<MiniDeGranota>();
            if (m != null && m.Index >= 0) _panell.Assignar(m.Index, this);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (_panell != null) _panell.TocarFila(this);
        }
    }
}
