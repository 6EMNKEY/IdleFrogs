using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El panell d'un pantà: a l'esquerra, "Diners" i les mosques del
    // territori (les que aquest pantà encara no pot caçar, fosques amb el
    // pantà on es desbloquegen); a la dreta, les granotes (de la 1 a la 5; les
    // que encara no té, grises amb el nivell). Arrossegues una granota a una
    // fila, o la toques i després toques la fila: a "Diners" fa diners; a una
    // mosca, la caça (una cada el seu temps) i no fa diners.
    public class PanellDelPanta : MonoBehaviour
    {
        public static PanellDelPanta Instancia { get; private set; }

        [SerializeField] private GameObject arrel;
        [SerializeField] private TMP_Text textTitol;
        [SerializeField] private Button botoTancar;

        [Header("Files (diners i mosques)")]
        [SerializeField] private RectTransform contingut;
        [Tooltip("La fila de mostra, apagada. La seva icona és la de diners")]
        [SerializeField] private FilaDeMosca plantillaDeFila;

        [Header("Granotes")]
        [SerializeField] private RectTransform columnaDeGranotes;
        [SerializeField] private FitxaDeGranota plantillaDeGranota;
        [Tooltip("La granota que segueix el dit mentre s'arrossega (sense raycast)")]
        [SerializeField] private Image fantasma;

        private Panta _panta;
        private int _triada = -1;
        private Sprite _iconaDeDiners;
        private Color _colorDeLIconaDeDiners = Color.white;
        private readonly List<FilaDeMosca> _files = new List<FilaDeMosca>();
        private readonly List<FitxaDeGranota> _granotes = new List<FitxaDeGranota>();
        private readonly List<int> _quines = new List<int>();

        public bool EstaObert => arrel != null && arrel.activeSelf;
        public Panta Panta => _panta;
        // Per a la guia: on són les peces.
        // La primera que es pot moure (la de després de les que fan sempre diners).
        public RectTransform PrimeraGranota
        {
            get
            {
                foreach (FitxaDeGranota f in _granotes)
                    if (f.gameObject.activeSelf && !f.Fixa && !f.Bloquejada) return (RectTransform)f.transform;
                return null;
            }
        }
        public RectTransform Mosques => contingut != null ? (RectTransform)contingut.parent.parent : null;
        // La fila dels diners (la guia hi torna la granota).
        public RectTransform FilaDeDiners
        {
            get
            {
                foreach (FilaDeMosca f in _files)
                    if (f != null && f.gameObject.activeSelf && f.Id.Length == 0) return (RectTransform)f.transform;
                return null;
            }
        }

        // La fila de la primera mosca que aquest pantà pot caçar (la guia hi porta la granota).
        public RectTransform FilaDeLaPrimeraMosca
        {
            get
            {
                foreach (FilaDeMosca f in _files)
                    if (f != null && f.gameObject.activeSelf && f.Permes && f.Id.Length > 0) return (RectTransform)f.transform;
                return null;
            }
        }
        public RectTransform Tancament => botoTancar != null ? (RectTransform)botoTancar.transform : null;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            if (plantillaDeFila != null)
            {
                Image ic = plantillaDeFila.transform.Find("Icona") != null ? plantillaDeFila.transform.Find("Icona").GetComponent<Image>() : null;
                if (ic != null) { _iconaDeDiners = ic.sprite; _colorDeLIconaDeDiners = ic.color; }
                plantillaDeFila.gameObject.SetActive(false);
            }
            if (plantillaDeGranota != null) plantillaDeGranota.gameObject.SetActive(false);
            if (fantasma != null) { fantasma.raycastTarget = false; fantasma.gameObject.SetActive(false); }
            if (botoTancar != null) botoTancar.onClick.AddListener(Tancar);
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
            _triada = -1;
            GestorDAudio.Sonar(So.Obrir);
            if (arrel != null) { arrel.SetActive(true); arrel.transform.SetAsLastSibling(); }
            if (textTitol != null) textTitol.text = panta.NomVisible;
            // Les barres avancen mentre és obert.
            g.EnCanvi -= Refrescar;
            g.EnCanvi += Refrescar;
            Refrescar();
            Analitica.Panell("Panta", true);
        }

        public void Tancar()
        {
            Analitica.Panell("Panta", false);
            if (arrel != null && arrel.activeSelf) GestorDAudio.Sonar(So.Tancar);
            if (arrel != null) arrel.SetActive(false);
            if (fantasma != null) fantasma.gameObject.SetActive(false);
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            _panta = null;
        }

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (_panta == null || g == null) return;
            List<IngredientSO> mosques = g.DelTerritori();
            int files = mosques.Count + 1;
            while (_files.Count < files)
            {
                FilaDeMosca f = Instantiate(plantillaDeFila, contingut);
                f.gameObject.SetActive(true);
                f.Inicialitzar(this);
                _files.Add(f);
            }
            int actives = _panta.GranotesActives;
            ReceptariDeCuina r = g.Receptari;

            for (int i = 0; i < _files.Count; i++)
            {
                FilaDeMosca f = _files[i];
                f.gameObject.SetActive(i < files);
                if (i >= files) continue;
                string id = i == 0 ? string.Empty : mosques[i - 1].id;

                // Les que de debò hi són: a diners, també les que tenien una mosca
                // que aquest pantà ja no pot caçar.
                _quines.Clear();
                for (int k = 0; k < actives; k++)
                    if ((_panta.MoscaDeLaGranota(k) ?? string.Empty) == id) _quines.Add(k);

                if (i == 0)
                {
                    f.Omplir(string.Empty, Textos.T("panta.diners_fila"), Textos.F("panta.a_diners", _quines.Count, actives), true, -1);
                    Image ic = f.transform.Find("Icona") != null ? f.transform.Find("Icona").GetComponent<Image>() : null;
                    if (ic != null) { ic.sprite = _iconaDeDiners; ic.color = _colorDeLIconaDeDiners; }
                }
                else
                {
                    IngredientSO ing = mosques[i - 1];
                    bool permes = ModelDeCuina.Permes(ing.Def, g.Territori, _panta.Index);
                    double avanc = _panta.ProgresDeLaMosca(ing.id);
                    string temps = !permes ? Textos.F("panta.des_del", ing.pantaMinim + 1)
                        : avanc >= 1 && g.Ple ? Textos.T("panta.rebost_ple")
                        : FormatadorDeNombres.TempsCurt(r != null ? r.SegonsDeCaca(ing.id) : ing.segonsDeCaca);
                    f.Omplir(ing.id, ing.NomVisible, temps, permes, avanc);
                }
                f.Granotes(_quines, _panta, _triada);
            }

            // Les granotes, totes les del pantà (les que no té, bloquejades).
            int n = _panta.NombreDeGranotes;
            while (_granotes.Count < n)
            {
                FitxaDeGranota fg = Instantiate(plantillaDeGranota, columnaDeGranotes);
                fg.gameObject.SetActive(true);
                fg.Inicialitzar(this, _granotes.Count);
                _granotes.Add(fg);
            }
            for (int k = 0; k < _granotes.Count; k++)
            {
                bool hi = k < n;
                _granotes[k].gameObject.SetActive(hi);
                if (!hi) continue;
                bool bloquejada = k >= actives;
                bool fixa = !bloquejada && _panta.EsSempreADiners(k);
                string estat;
                if (fixa) estat = Textos.T("panta.sempre_diners");
                else if (bloquejada)
                {
                    int nivell = _panta.NivellDeLaGranota(k);
                    estat = nivell > 0 ? Textos.F("panta.nivell_granota", nivell) : string.Empty;
                }
                else
                {
                    string id = _panta.MoscaDeLaGranota(k);
                    estat = id != null ? IconesDeCuina.Nom(id) : Textos.T("panta.diners_fila");
                }
                _granotes[k].Omplir(_panta.DibuixDeLaGranota(k), estat, bloquejada, k == _triada, fixa);
            }
        }

        // ---------------------------------------------------------------
        // Triar (tocar) i arrossegar
        // ---------------------------------------------------------------

        public void Triar(int k)
        {
            if (_panta != null && _panta.EsSempreADiners(k)) { GestorDAudio.Sonar(So.Error); return; }
            _triada = _triada == k ? -1 : k;
            GestorDAudio.Sonar(So.Toc);
            Refrescar();
        }

        // Una fila tocada: hi va la granota triada (si n'hi ha).
        public void TocarFila(FilaDeMosca f)
        {
            if (_triada < 0) return;
            Assignar(_triada, f);
        }

        public void Assignar(int k, FilaDeMosca f)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (_panta == null || g == null || f == null) return;
            if (!f.Permes || k >= _panta.GranotesActives || (_panta.EsSempreADiners(k) && f.Id.Length > 0))
            {
                GestorDAudio.Sonar(So.Error);
                return;
            }
            g.AssignarGranota(_panta.Index, k, f.Id);
            GestorDAudio.Sonar(So.Toc);
            _triada = -1;
            Refrescar();
        }

        public void ComencarArrossegar(FitxaDeGranota f, Vector2 pantalla) => ComencarArrossegar(f.Index, pantalla);

        // La granota k (des de la columna o des d'una fila): el seu dibuix segueix el dit.
        public void ComencarArrossegar(int k, Vector2 pantalla)
        {
            if (fantasma == null || _panta == null) return;
            fantasma.sprite = _panta.DibuixDeLaGranota(k);
            fantasma.preserveAspect = true;
            fantasma.gameObject.SetActive(true);
            fantasma.transform.SetAsLastSibling();
            MoureArrossegament(pantalla);
        }

        public void MoureArrossegament(Vector2 pantalla)
        {
            if (fantasma == null || !fantasma.gameObject.activeSelf) return;
            var pare = (RectTransform)fantasma.transform.parent;
            Canvas c = fantasma.canvas;
            Camera cam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(pare, pantalla, cam, out Vector2 local))
                fantasma.rectTransform.anchoredPosition = local;
        }

        public void AcabarArrossegament()
        {
            if (fantasma != null) fantasma.gameObject.SetActive(false);
        }
    }
}
