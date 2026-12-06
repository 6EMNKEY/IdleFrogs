using System.Collections.Generic;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Els clients de les comandes fan fila davant del restaurant, al llarg
    // d'una corba que defineixes amb els punts (els fills d'aquest objecte,
    // per ordre): el primer és on apareixen i per on se'n tornen; l'últim, el
    // primer lloc de la fila. Seleccionant l'objecte es veu la corba i els
    // llocs (Gizmos).
    //
    // Un client per comanda activa. Arriben caminant per la corba fins al seu
    // lloc; quan un se'n va, els de darrere avancen. Servit: estrelletes i se'n
    // torna per on ha vingut. Rebutjat: se'n torna i prou.
    public class TaulellDeComandes : MonoBehaviour
    {
        public static TaulellDeComandes Instancia { get; private set; }

        [Header("La fila")]
        [Tooltip("Els punts de la corba, per ordre: el primer, l'aparició; l'últim, el davant de la fila. " +
                 "Buit: els fills d'aquest objecte")]
        [SerializeField] private Transform[] punts = new Transform[0];
        [Tooltip("Distància entre clients a la fila, en unitats del món (al llarg de la corba)")]
        [Min(0.1f)] [SerializeField] private float espaiat = 1.1f;
        [Tooltip("Unitats per segon caminant")]
        [Min(0.1f)] [SerializeField] private float velocitat = 2f;

        [Header("Els clients")]
        [Tooltip("Buit: els dibuixos dels clients del restaurant")]
        [SerializeField] private Sprite[] dibuixos = new Sprite[0];
        [Tooltip("Alçada del client en unitats del món. 0: la mida del dibuix (com els clients d'abans)")]
        [Min(0)] [SerializeField] private float midaDelClient;
        [Tooltip("Marca-ho si el dibuix del client mira cap a la dreta")]
        [SerializeField] private bool elDibuixMiraALaDreta = true;
        [Tooltip("Ordre de dibuix del client de més amunt; els de més avall, per sobre")]
        [SerializeField] private int ordreDeDibuix = 40;
        [Tooltip("Segons quiet fent festa (estrelletes) abans de marxar, quan l'has servit")]
        [Min(0)] [SerializeField] private float segonsDeContent = 0.8f;

        // Els que fan fila, en ordre (el primer, davant de tot). Els que
        // marxen ja no hi són i caminen cap a l'aparició.
        private readonly List<ClientDeComanda> _fila = new List<ClientDeComanda>();
        private readonly List<ClientDeComanda> _marxant = new List<ClientDeComanda>();
        private readonly List<Vector3> _mostres = new List<Vector3>();
        private readonly List<float> _longituds = new List<float>();
        private bool _colocats;

        public float Velocitat => velocitat;
        public bool ElDibuixMiraALaDreta => elDibuixMiraALaDreta;
        public float SegonsDeContent => segonsDeContent;
        public float Longitud => _longituds.Count > 0 ? _longituds[_longituds.Count - 1] : 0f;

        // Els punts de la corba: els del camp o, si és buit, els fills per
        // ordre (així afegir-ne un és crear un fill; vegeu l'editor).
        public List<Transform> Punts()
        {
            var l = new List<Transform>();
            if (punts != null && punts.Length > 0) { foreach (Transform t in punts) if (t != null) l.Add(t); }
            else foreach (Transform t in transform) if (t.GetComponent<ClientDeComanda>() == null) l.Add(t);
            return l;
        }

        public bool PuntsSonElsFills => punts == null || punts.Length == 0;

        private void Awake()
        {
            Instancia = this;
            if (dibuixos == null || dibuixos.Length == 0)
            {
                Tenda tenda = FindFirstObjectByType<Tenda>();
                if (tenda != null && tenda.AspectesDelsClients != null) dibuixos = tenda.AspectesDelsClients;
            }
            Mostrejar();
        }

        private void Start()
        {
            if (GestorDeLaCuina.Instancia != null)
            {
                GestorDeLaCuina.Instancia.EnCanvi += Refrescar;
                GestorDeLaCuina.Instancia.EnComandaServida += Servida;
            }
            Refrescar();
        }

        private void OnDestroy()
        {
            if (GestorDeLaCuina.Instancia != null)
            {
                GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
                GestorDeLaCuina.Instancia.EnComandaServida -= Servida;
            }
            if (Instancia == this) Instancia = null;
        }

        // El dibuix d'un client: sempre el mateix per a la mateixa comanda
        // (també el retrat del panell de comandes).
        public Sprite DibuixPer(long numero)
        {
            if (dibuixos == null || dibuixos.Length == 0) return null;
            return dibuixos[(int)((numero % dibuixos.Length + dibuixos.Length) % dibuixos.Length)];
        }

        // El primer de la fila que ja és al seu lloc (per a la guia).
        public ClientDeComanda PrimerQueEspera
        {
            get
            {
                foreach (ClientDeComanda c in _fila) if (c != null && c.EsperaAlSeuLloc) return c;
                return null;
            }
        }

        // El primer de la fila, encara que encara hi camini (la càmera el segueix).
        public ClientDeComanda PrimerDeLaFila
        {
            get
            {
                foreach (ClientDeComanda c in _fila) if (c != null && c.EsALaFila) return c;
                return null;
            }
        }

        public ClientDeComanda ClientDe(long numero)
        {
            foreach (ClientDeComanda c in _fila) if (c != null && c.Numero == numero) return c;
            return null;
        }

        // ---------------------------------------------------------------
        // Qui hi ha a la fila
        // ---------------------------------------------------------------

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool activa = g != null && g.Activa;
            var vius = new Dictionary<long, int>();
            if (activa)
                for (int i = 0; i < g.Comandes.Count; i++)
                {
                    ComandaGuardada c = g.Comandes[i];
                    if (c != null && c.activa && c.numero != 0) vius[c.numero] = i;
                }

            // Els que ja no tenen comanda (rebutjada, o una altra al seu lloc): marxen.
            for (int i = _fila.Count - 1; i >= 0; i--)
            {
                ClientDeComanda c = _fila[i];
                if (c != null && vius.ContainsKey(c.Numero)) continue;
                _fila.RemoveAt(i);
                if (c != null) Marxar(c, false);
            }

            // Els nous: a la cua de la fila. La primera vegada, ja al seu lloc.
            foreach (KeyValuePair<long, int> kv in vius)
            {
                if (ClientDe(kv.Key) != null) continue;
                ClientDeComanda nou = ClientDeComanda.Crear(this, kv.Key, DibuixPer(kv.Key), midaDelClient);
                nou.Distancia = _colocats ? 0f : LlocDeLaFila(_fila.Count);
                nou.transform.position = PuntALaDistancia(nou.Distancia);
                _fila.Add(nou);
            }
            // Fins que la cuina és carregada no hi ha ningú: els primers ja hi són.
            if (activa) _colocats = true;

            for (int i = 0; i < _fila.Count; i++)
            {
                ClientDeComanda c = _fila[i];
                int slot = vius[c.Numero];
                c.Index = slot;
                c.Objectiu = LlocDeLaFila(i);
                c.Mostrar(g.Comandes[slot], g.PotServir(slot));
            }
        }

        // L'han servit: estrelletes, una estona content i marxa.
        private void Servida(double diners, ComandaGuardada comanda)
        {
            ClientDeComanda c = comanda != null ? ClientDe(comanda.numero) : null;
            if (c == null) return;
            _fila.Remove(c);
            Marxar(c, true);
        }

        private void Marxar(ClientDeComanda c, bool content)
        {
            if (VentallDeComanda.Instancia != null) VentallDeComanda.Instancia.TancarSiEs(c);
            c.Marxar(content);
            _marxant.Add(c);
        }

        // On s'espera el client q de la fila (0 = el primer): enrere des del final de la corba.
        private float LlocDeLaFila(int q) => Mathf.Max(0f, Longitud - q * espaiat);

        // ---------------------------------------------------------------
        // Caminar
        // ---------------------------------------------------------------

        private void Update()
        {
            Mostrejar();
            float pas = velocitat * Time.deltaTime;
            foreach (ClientDeComanda c in _fila) if (c != null) c.Caminar(pas);
            for (int i = _marxant.Count - 1; i >= 0; i--)
            {
                ClientDeComanda c = _marxant[i];
                if (c == null) { _marxant.RemoveAt(i); continue; }
                if (c.Caminar(pas) && c.HaMarxat)
                {
                    _marxant.RemoveAt(i);
                    Destroy(c.gameObject);
                }
            }
            Ordenar();
        }

        // Els de més avall, davant (com les mosques de l'eixam).
        private readonly List<ClientDeComanda> _tots = new List<ClientDeComanda>();
        private void Ordenar()
        {
            _tots.Clear();
            foreach (ClientDeComanda c in _fila) if (c != null) _tots.Add(c);
            foreach (ClientDeComanda c in _marxant) if (c != null) _tots.Add(c);
            _tots.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
            for (int i = 0; i < _tots.Count; i++) _tots[i].PosarOrdre(ordreDeDibuix + i * 10);
        }

        // ---------------------------------------------------------------
        // La corba (Catmull-Rom pels punts), mostrejada en trossos rectes
        // ---------------------------------------------------------------

        private const int MostresPerTram = 16;

        public Vector3 PuntALaDistancia(float d)
        {
            if (_mostres.Count == 0) return transform.position;
            if (d <= 0f) return _mostres[0];
            for (int i = 1; i < _mostres.Count; i++)
            {
                if (_longituds[i] < d) continue;
                float tros = _longituds[i] - _longituds[i - 1];
                float u = tros > 1e-5f ? (d - _longituds[i - 1]) / tros : 1f;
                return Vector3.Lerp(_mostres[i - 1], _mostres[i], u);
            }
            return _mostres[_mostres.Count - 1];
        }

        private void Mostrejar()
        {
            _mostres.Clear();
            _longituds.Clear();
            var p = new List<Vector3>();
            foreach (Transform t in Punts()) p.Add(t.position);
            if (p.Count == 0) return;
            if (p.Count == 1) { _mostres.Add(p[0]); _longituds.Add(0f); return; }

            _mostres.Add(p[0]);
            _longituds.Add(0f);
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 p0 = p[Mathf.Max(0, i - 1)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(p.Count - 1, i + 2)];
                for (int k = 1; k <= MostresPerTram; k++)
                {
                    float t = k / (float)MostresPerTram;
                    Vector3 q = CatmullRom(p0, p1, p2, p3, t);
                    _longituds.Add(_longituds[_longituds.Count - 1] + Vector3.Distance(_mostres[_mostres.Count - 1], q));
                    _mostres.Add(q);
                }
            }
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

#if UNITY_EDITOR
        // La corba en groc, l'aparició en vermell i els llocs de la fila en verd
        // (tants com clients pot haver-hi; si la corba és curta, s'amunteguen a l'aparició).
        private void OnDrawGizmos()
        {
            if (!Application.isPlaying) Mostrejar();
            if (_mostres.Count == 0) return;
            Gizmos.color = new Color(1f, 0.85f, 0.2f);
            for (int i = 1; i < _mostres.Count; i++) Gizmos.DrawLine(_mostres[i - 1], _mostres[i]);
            Gizmos.color = new Color(0.9f, 0.25f, 0.2f);
            Gizmos.DrawWireSphere(_mostres[0], 0.2f);
            Gizmos.color = new Color(0.3f, 0.9f, 0.4f);
            int clients = CuinaConfigSO.Actual != null && CuinaConfigSO.Actual.pantansPerClient != null
                ? Mathf.Max(1, CuinaConfigSO.Actual.pantansPerClient.Length) : 9;
            for (int q = 0; q < clients; q++) Gizmos.DrawWireSphere(PuntALaDistancia(LlocDeLaFila(q)), 0.15f);
        }
#endif
    }
}
