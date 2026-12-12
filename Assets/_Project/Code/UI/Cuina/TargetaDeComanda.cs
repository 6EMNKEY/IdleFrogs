using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Una nota del tauler de comandes: el client (un nom inventat), què paga i
    // el rang (F…S, la medalla si n'hi ha), amb una marca verda si ja la pots
    // enviar. Tocar-la la mostra al detall i la fa balancejar (BalanceigDeNota).
    // Si el lloc és buit, el temps que falta per a la següent.
    public class TargetaDeComanda : MonoBehaviour
    {
        [SerializeField] private Button boto;
        [SerializeField] private Image fons;
        [Tooltip("Es veu a la nota triada")]
        [SerializeField] private GameObject vora;
        [Tooltip("El nom del client (inventat: Resources/Cuina → Noms De Clients)")]
        [SerializeField] private TMP_Text textNom;
        [SerializeField] private TMP_Text textRecompensa;
        [SerializeField] private Image insignia;
        [SerializeField] private TMP_Text textRang;
        [Tooltip("La marca verda: es pot enviar")]
        [SerializeField] private GameObject marca;
        [Tooltip("\"Nova comanda en 0:45\"")]
        [SerializeField] private TMP_Text textEspera;
        [SerializeField] private Color colorNormal = new Color(1f, 0.96f, 0.7f);
        [SerializeField] private Color colorBuida = new Color(0.82f, 0.78f, 0.66f);
        [Tooltip("Opcional: el balanceig en tocar-la. Buit: el del mateix objecte, si n'hi ha")]
        [SerializeField] private BalanceigDeNota balanceig;
        // La insígnia (la medalla en surt i les notes del costat la taparien) es
        // dibuixa en una capa per sobre de totes les notes, dins del scroll
        // ("Insignies", al final del contingut), i segueix el seu lloc a la nota
        // (també quan es balanceja).
        private const string NomDeLaCapaDInsignies = "Insignies";

        public int Index { get; set; }
        public Button Boto => boto;

        private Sprite _insigniaPerDefecte;
        private RectTransform _llocDeLaInsignia;
        private bool _insigniaVisible;

        private void Awake()
        {
            if (insignia != null) _insigniaPerDefecte = insignia.sprite;
            if (balanceig == null) balanceig = GetComponent<BalanceigDeNota>();
        }

        // Al seu lloc de la nota en queda un de buit, idèntic (que gira amb la
        // nota); la insígnia passa a la capa de dalt de tot del contingut. Es fa
        // el primer cop que s'omple: la plantilla no s'omple mai, i si ho fes en
        // activar-se i la plantilla era activa, les còpies compartirien la seva.
        private void TreureLaInsignia()
        {
            if (insignia == null || transform.parent == null) return;
            RectTransform rt = insignia.rectTransform;
            var lloc = new GameObject("LlocDeLaInsignia", typeof(RectTransform)).GetComponent<RectTransform>();
            lloc.SetParent(rt.parent, false);
            lloc.SetSiblingIndex(rt.GetSiblingIndex());
            lloc.anchorMin = rt.anchorMin;
            lloc.anchorMax = rt.anchorMax;
            lloc.pivot = rt.pivot;
            lloc.anchoredPosition = rt.anchoredPosition;
            lloc.sizeDelta = rt.sizeDelta;
            lloc.localRotation = rt.localRotation;
            lloc.localScale = rt.localScale;
            _llocDeLaInsignia = lloc;

            rt.SetParent(CapaDInsignies(transform.parent), false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = lloc.pivot;
            // No ha de tapar el toc de la nota.
            foreach (UnityEngine.UI.Graphic g in insignia.GetComponentsInChildren<UnityEngine.UI.Graphic>(true)) g.raycastTarget = false;
            _insigniaVisible = insignia.gameObject.activeSelf;
        }

        private static RectTransform CapaDInsignies(Transform contingut)
        {
            Transform t = contingut.Find(NomDeLaCapaDInsignies);
            if (t == null)
            {
                var go = new GameObject(NomDeLaCapaDInsignies, typeof(RectTransform), typeof(LayoutElement));
                // Que la graella de les notes no la col·loqui.
                go.GetComponent<LayoutElement>().ignoreLayout = true;
                t = go.transform;
                t.SetParent(contingut, false);
                var r = (RectTransform)t;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            t.SetAsLastSibling();
            return (RectTransform)t;
        }

        private void LateUpdate() => SeguirElLloc();

        private void SeguirElLloc()
        {
            if (_llocDeLaInsignia == null || insignia == null) return;
            RectTransform rt = insignia.rectTransform;
            Transform capa = rt.parent;
            // Sempre l'última: les notes noves (que s'hi afegeixen al final) per sota.
            if (capa.GetSiblingIndex() != capa.parent.childCount - 1) capa.SetAsLastSibling();
            rt.position = _llocDeLaInsignia.position;
            rt.rotation = _llocDeLaInsignia.rotation;
            rt.sizeDelta = _llocDeLaInsignia.rect.size;
            Vector3 lloc = _llocDeLaInsignia.lossyScale, pare = capa.lossyScale;
            rt.localScale = new Vector3(lloc.x / Mathf.Max(1e-5f, pare.x), lloc.y / Mathf.Max(1e-5f, pare.y), 1f);
        }

        private void OnEnable()
        {
            if (_llocDeLaInsignia != null && insignia != null) insignia.gameObject.SetActive(_insigniaVisible);
        }

        private void OnDisable()
        {
            if (_llocDeLaInsignia != null && insignia != null) insignia.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_llocDeLaInsignia != null && insignia != null) Destroy(insignia.gameObject);
        }

        public void Balancejar()
        {
            if (balanceig != null) balanceig.Balancejar();
        }

        public void Omplir(ComandaGuardada c, bool triada)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool activa = c != null && c.activa;

            if (fons != null) fons.color = activa ? colorNormal : colorBuida;
            if (vora != null) vora.SetActive(triada && activa);
            if (textRecompensa != null)
                textRecompensa.text = activa && g != null ? $"{FormatadorDeNombres.Doblers(g.Recompensa(c))} {Icones.Moneda}" : string.Empty;
            if (textNom != null) textNom.text = activa ? IconesDeCuina.NomDelClient(c.numero) : string.Empty;
            if (_llocDeLaInsignia == null) TreureLaInsignia();
            _insigniaVisible = activa;
            if (insignia != null) insignia.gameObject.SetActive(activa);
            SeguirElLloc();
            if (activa) IconesDeCuina.PosarRang(insignia, textRang, c.rang, _insigniaPerDefecte);
            else if (textRang != null) textRang.text = string.Empty;
            if (marca != null) marca.SetActive(activa && g != null && g.PotServir(Index));
            if (textEspera != null)
                textEspera.text = activa || g == null ? string.Empty
                    : Textos.F("comandes.nova_en", FormatadorDeNombres.Temps(g.SegonsPerALaSeguent(c)));
            if (boto != null) boto.interactable = activa;
        }
    }
}
