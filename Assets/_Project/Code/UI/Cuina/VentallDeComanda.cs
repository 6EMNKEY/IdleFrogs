using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El ventall d'una comanda: en tocar un client, el que demana surt en
    // arc sobre el seu cap (cada cosa al seu plat, amb "tens/cal"). N'arrossegues
    // una i les altres la segueixen en paral·lel; deixa-les sobre el client i
    // la comanda es serveix (monedes, estrelletes i el client se'n va). Si en
    // falta alguna, tornen a l'arc i surt "Et falta això" (gemes o anunci).
    // A sota, el que paga i un botó per rebutjar-la. Tocar fora el tanca.
    //
    // Va en un canvas de pantalla (CanvasCuina) i segueix el client si la
    // càmera es mou.
    public class VentallDeComanda : MonoBehaviour
    {
        public static VentallDeComanda Instancia { get; private set; }

        [Tooltip("Tot el ventall (s'amaga tancat)")]
        [SerializeField] private RectTransform arrel;
        [Tooltip("L'element de mostra, apagat")]
        [SerializeField] private ElementDelVentall plantilla;
        [Tooltip("El que paga la comanda: \"1,2K\" amb la moneda")]
        [SerializeField] private TMP_Text textRecompensa;
        [Tooltip("Rebutjar la comanda des del client (amb confirmació)")]
        [SerializeField] private Button botoRebutjar;
        [Header("On surten les coses (editables)")]
        [Tooltip("Un grup per a cada quantitat: el primer per a les comandes d'1 cosa, el segon per a les de 2... " +
                 "Cada fill del grup és on surt una cosa, per ordre. Activa un grup per veure'l i mou-ne els fills; " +
                 "en jugar s'amaguen. Sense grup (o amb menys fills), en arc")]
        [SerializeField] private RectTransform[] llocsPerQuantitat;
        [Tooltip("On és el centre del ventall respecte al cap del client, en píxels del canvas de referència")]
        [SerializeField] private Vector2 desplacamentSobreElCap = new Vector2(0f, 117f);

        [Header("L'arc (si no hi ha llocs)")]
        [Tooltip("Radi de l'arc, en píxels del canvas de referència")]
        [SerializeField] private float radi = 260f;
        [Tooltip("Graus entre l'element de cada punta (amb un de sol, al mig)")]
        [Range(0f, 180f)] [SerializeField] private float obertura = 120f;
        [Tooltip("Graus màxims entre dos elements veïns")]
        [Range(5f, 90f)] [SerializeField] private float separacioMaxima = 40f;
        [Tooltip("Distància (píxels de pantalla) a la que deixar anar sobre el client també compta")]
        [SerializeField] private float marge = 90f;
        [Tooltip("Arrossegant, com d'a prop de la que portes es posen les altres (0 = enganxades, 1 = com a l'arc)")]
        [Range(0f, 1f)] [SerializeField] private float formacio = 0.35f;
        [Tooltip("Com de pressa segueixen les altres i tornen a l'arc (més alt, més ràpid)")]
        [Min(1f)] [SerializeField] private float rapidesa = 14f;

        private readonly List<ElementDelVentall> _elements = new List<ElementDelVentall>();
        private ClientDeComanda _client;
        private ElementDelVentall _portat;   // el que s'arrossega (null: cap)
        private Canvas _canvas;
        private Camera _camera;

        public bool EstaObert => arrel != null && arrel.gameObject.activeSelf;
        public ClientDeComanda Client => _client;

        private void Awake()
        {
            if (Instancia != null && Instancia != this) { Destroy(gameObject); return; }
            Instancia = this;
            _canvas = GetComponentInParent<Canvas>();
            if (plantilla != null) plantilla.gameObject.SetActive(false);
            // Els llocs només serveixen per editar-los: en jugar no es veuen.
            if (llocsPerQuantitat != null)
                foreach (RectTransform g in llocsPerQuantitat) if (g != null) g.gameObject.SetActive(false);
            if (botoRebutjar != null) botoRebutjar.onClick.AddListener(Rebutjar);
            if (arrel != null) arrel.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
            if (Instancia == this) Instancia = null;
        }

        public void Obrir(ClientDeComanda client)
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (client == null || g == null || !g.Activa || arrel == null) return;
            if (EstaObert && _client == client) { Tancar(); return; }
            _client = client;
            _portat = null;
            _camera = Camera.main;
            GestorDAudio.Sonar(So.Obrir);
            arrel.gameObject.SetActive(true);
            arrel.SetAsLastSibling();

            ComandaGuardada c = Comanda;
            int n = c != null ? c.linies.Count : 0;
            while (_elements.Count < n)
            {
                ElementDelVentall e = Instantiate(plantilla, arrel);
                e.Inicialitzar(this);
                _elements.Add(e);
            }
            float pas = n > 1 ? Mathf.Min(separacioMaxima, obertura / (n - 1)) : 0f;
            for (int i = 0; i < _elements.Count; i++)
            {
                bool hi = i < n;
                _elements[i].gameObject.SetActive(hi);
                if (!hi) continue;
                _elements[i].Preparar(Lloc(n, i, pas));
            }
            g.EnCanvi -= Refrescar;
            g.EnCanvi += Refrescar;
            Refrescar();
            Seguir();
        }

        // On va la cosa i de n: el lloc del seu grup si n'hi ha; si no, en arc
        // sobre el cap (el del mig, més amunt).
        private Vector2 Lloc(int n, int i, float pas)
        {
            if (llocsPerQuantitat != null && n >= 1 && n <= llocsPerQuantitat.Length)
            {
                RectTransform grup = llocsPerQuantitat[n - 1];
                if (grup != null && i < grup.childCount)
                    return arrel.InverseTransformPoint(grup.GetChild(i).position);
            }
            float angle = (i - (n - 1) / 2f) * pas * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle) * radi, Mathf.Cos(angle) * radi - radi * 0.35f);
        }

        // L'arc d'abans, per al generador (que en fa els llocs editables).
        public static Vector2 LlocEnArc(int n, int i, float radi, float obertura, float separacioMaxima)
        {
            float pas = n > 1 ? Mathf.Min(separacioMaxima, obertura / (n - 1)) : 0f;
            float angle = (i - (n - 1) / 2f) * pas * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle) * radi, Mathf.Cos(angle) * radi - radi * 0.35f);
        }

        public void Tancar()
        {
            if (!EstaObert) return;
            arrel.gameObject.SetActive(false);
            _client = null;
            _portat = null;
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
        }

        // El client se'n va (servit, rebutjat o canviat): el ventall amb ell.
        public void TancarSiEs(ClientDeComanda client)
        {
            if (_client == client) Tancar();
        }

        private ComandaGuardada Comanda
        {
            get
            {
                GestorDeLaCuina g = GestorDeLaCuina.Instancia;
                if (_client == null || g == null || _client.Index < 0 || _client.Index >= g.Comandes.Count) return null;
                ComandaGuardada c = g.Comandes[_client.Index];
                return c != null && c.activa && c.numero == _client.Numero ? c : null;
            }
        }

        private void Refrescar()
        {
            ComandaGuardada c = Comanda;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            if (c == null || g == null) { Tancar(); return; }
            for (int i = 0; i < c.linies.Count && i < _elements.Count; i++)
                _elements[i].Omplir(c.linies[i], g.Quantitat(c.linies[i].id));
            if (textRecompensa != null)
                textRecompensa.text = $"+{FormatadorDeNombres.Doblers(g.Recompensa(c))} {Icones.Moneda}";
        }

        private void LateUpdate()
        {
            if (!EstaObert) return;
            if (_client == null || !_client.EsALaFila) { Tancar(); return; }
            Seguir();
            Moure();

            // Un toc fora del ventall (i fora del client) el tanca.
            Pointer p = Pointer.current;
            if (p != null && p.press.wasPressedThisFrame && !SobreUnElement(p.position.ReadValue()) && !SobreElClient(p.position.ReadValue()))
                Tancar();
        }

        // El centre del ventall, al cap del client (en coordenades del canvas).
        private void Seguir()
        {
            if (_client == null || _camera == null || arrel == null) return;
            Vector2 pantalla = _camera.WorldToScreenPoint(_client.Cap);
            var pare = (RectTransform)arrel.parent;
            Camera ui = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(pare, pantalla, ui, out Vector2 local))
                arrel.anchoredPosition = local + desplacamentSobreElCap;
        }

        private bool SobreUnElement(Vector2 pantalla)
        {
            Camera ui = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (botoRebutjar != null && botoRebutjar.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)botoRebutjar.transform, pantalla, ui))
                return true;
            foreach (ElementDelVentall e in _elements)
                if (e.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)e.transform, pantalla, ui))
                    return true;
            return false;
        }

        // Ha deixat anar sobre el client? El seu collider o a prop del cos.
        public bool SobreElClient(Vector2 pantalla)
        {
            if (_client == null || _camera == null) return false;
            Vector3 mon = _camera.ScreenToWorldPoint(new Vector3(pantalla.x, pantalla.y, -_camera.transform.position.z));
            foreach (Collider2D c in Physics2D.OverlapPointAll(mon))
                if (_client.EsMeu(c)) return true;
            Vector2 peus = _camera.WorldToScreenPoint(_client.transform.position);
            Vector2 cap = _camera.WorldToScreenPoint(_client.Cap);
            Vector2 mig = (peus + cap) / 2f;
            float mida = Mathf.Max(marge, (cap - peus).magnitude / 2f + marge * 0.5f);
            return (pantalla - mig).magnitude <= mida;
        }

        // ---------------------------------------------------------------
        // Arrossegar-les totes alhora
        // ---------------------------------------------------------------

        public void ComencarArrossegar(ElementDelVentall e, Vector2 pantalla)
        {
            if (!EstaObert) return;
            _portat = e;
            e.transform.SetAsLastSibling();
            e.Rect.localScale = Vector3.one * 1.15f;
            Arrossegar(e, pantalla);
        }

        public void Arrossegar(ElementDelVentall e, Vector2 pantalla)
        {
            if (_portat != e) return;
            Camera ui = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(arrel, pantalla, ui, out Vector2 local))
                e.Rect.anchoredPosition = local;
        }

        public void Deixar(ElementDelVentall e, Vector2 pantalla)
        {
            if (_portat != e) return;
            _portat = null;
            e.Rect.localScale = Vector3.one;
            if (!SobreElClient(pantalla)) return;   // tornen a l'arc soles (Moure)

            bool totes = true;
            foreach (ElementDelVentall x in _elements) if (x.gameObject.activeSelf && !x.NHiHa) totes = false;
            if (totes) Servir();
            else if (_client != null)
            {
                Vector3 on = _client.Cap;
                ElQueFalta.Oferir(_client.Index, diners => Cobrat(diners, on));
            }
        }

        // Les altres segueixen la que portes (en petit, al seu voltant); sense
        // arrossegar, totes tornen a l'arc.
        private void Moure()
        {
            float u = 1f - Mathf.Exp(-rapidesa * Time.unscaledDeltaTime);
            foreach (ElementDelVentall x in _elements)
            {
                if (!x.gameObject.activeSelf || x == _portat) continue;
                Vector2 desti = _portat != null
                    ? _portat.Rect.anchoredPosition + (x.Lloc - _portat.Lloc) * formacio
                    : x.Lloc;
                x.Rect.anchoredPosition = Vector2.Lerp(x.Rect.anchoredPosition, desti, u);
            }
        }

        private void Servir()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            ClientDeComanda client = _client;
            if (g == null || client == null) return;
            double diners = g.Servir(client.Index);
            if (diners <= 0)
            {
                // Mentrestant s'ha gastat alguna cosa: tornen a l'arc.
                GestorDAudio.Sonar(So.Error);
                Refrescar();
                return;
            }
            Cobrat(diners, client.Cap);
            Tancar();
        }

        // Rebutjar des del client: es pregunta, i si diu que sí, el client se'n va
        // (la següent comanda tarda més a arribar).
        private void Rebutjar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            ClientDeComanda client = _client;
            if (g == null || client == null) return;
            int index = client.Index;
            long numero = client.Numero;
            Tancar();
            FinestraDeConfirmacio.Preguntar(Textos.T("comandes.rebutjar"), Textos.T("comandes.rebutjar_text"), () =>
            {
                // Mentre es pensava, la comanda pot haver canviat.
                if (index < 0 || index >= g.Comandes.Count || g.Comandes[index].numero != numero) return;
                if (g.Rebutjar(index)) GestorDAudio.Sonar(So.Cancellar);
            });
        }

        // Les monedes surten del cap del client.
        private static void Cobrat(double diners, Vector3 on)
        {
            GestorDAudio.Sonar(So.Recompensa);
            if (EfecteDeRecompensa.Instancia != null) EfecteDeRecompensa.Instancia.LlancarDesDelMon(TipusDeMoneda.Doblers, on, diners);
        }
    }
}
