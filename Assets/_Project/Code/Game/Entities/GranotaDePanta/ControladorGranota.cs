using UnityEngine;
using System.Collections;

namespace IdleFrogs.Game
{
    public enum EstatGranota { Idle, MoventseAlNenufar, Recolectant, MoventseACaixa, Buidant }

    public class ControladorGranota : MonoBehaviour, IEsPotTocar
    {
        [Header("Estat")]
        public EstatGranota estatActual = EstatGranota.Idle;

        [Header("Llengua (visual)")]
        [Tooltip("Quantes vegades llança la llengua cada recol·lecció. La primera surt en començar " +
                 "i l'última acaba just quan la granota marxa cap a la capsa")]
        [Range(1, 4)] [SerializeField] private int llenguades = 3;
        [Tooltip("Una llenguada no es fa més curta que això: si la recol·lecció és massa ràpida, " +
                 "se'n fan menys, i si ni una hi cap, cap")]
        [Min(0.05f)] [SerializeField] private float duracioMinima = 0.2f;
        [Tooltip("1 = totes atrapen la mosca, 2 = una de cada dos (les altres la mosca l'esquiva). " +
                 "Es compta des del final: l'última sempre l'atrapa")]
        [Range(1, 4)] [SerializeField] private int llenguadesPerMosca = 2;

        [Header("Orientació")]
        [Tooltip("Marca-ho si el dibuix de la granota mira cap a la dreta. Les granotes que queden " +
                 "a la dreta de les mosques es giren per mirar-les")]
        [SerializeField] private bool elDibuixMiraALaDreta = true;

        [Header("Prestigi")]
        [Tooltip("Quant es mou el dibuix de les estrelles del prestigi respecte al centre de la granota, " +
                 "en unitats del món, amb el dibuix sense girar. Quan la granota es gira, la X es gira amb ella")]
        [SerializeField] private Vector2 desplacamentDeLesEstrelles;

        private LlenguaDeGranota _llengua;
        private SpriteRenderer _cos;
        // El dibuix de les estrelles del prestigi, damunt del cos.
        private SpriteRenderer _estrelles;
        private float _xDeLesMosques;
        private readonly Llenguada[] _pla = new Llenguada[4];

        private Panta _pantaPare;
        private Vector3 _posicioInicial;
        private Vector3 _posicioPilaDeMosques;
        private Vector3 _posicioCapsa;

        private void Awake() => BuscarPeces();

        // També des d'Inicialitzar: un pantà sense comprar té les granotes
        // apagades i el seu Awake encara no ha corregut.
        private void BuscarPeces()
        {
            if (_llengua == null) _llengua = GetComponentInChildren<LlenguaDeGranota>(true);
            if (_cos == null) _cos = GetComponent<SpriteRenderer>();
        }

        public void Inicialitzar(Panta panta, Vector3 posicioInicial, Vector3 pilaDeMosques, Vector3 capsa)
        {
            _pantaPare = panta;
            _posicioInicial = posicioInicial;
            _posicioPilaDeMosques = pilaDeMosques;
            _posicioCapsa = capsa;

            transform.position = _posicioInicial;
            estatActual = EstatGranota.Idle;

            // El centre de l'eixam i no la pila: la pila és la mosca model de
            // l'eixam i a aquestes alçades ja vola per on vol.
            Vector3 mosques = panta != null && panta.Eixam != null ? panta.Eixam.Centre : pilaDeMosques;
            _xDeLesMosques = mosques.x;
            PosarEstrelles();
            MirarLesMosques();
        }

        // Amb prestigi, la granota porta el dibuix de les seves estrelles
        // (el del país, si en té un per a aquella estrella).
        private void PosarEstrelles()
        {
            BuscarPeces();
            GameManager gm = GameManager.Instancia;
            PrestigiConfigSO config = PrestigiConfigSO.Actual;
            EstrellaDePrestigi e = gm != null && config != null ? config.Estrella(gm.Estrelles(gm.Zona)) : null;
            Sprite dibuix = e != null ? SpritesDelPais.Substituir(e.dibuixDeLaGranota) : null;

            if (dibuix == null || _cos == null)
            {
                if (_estrelles != null) _estrelles.enabled = false;
                return;
            }
            if (_estrelles == null)
            {
                var go = new GameObject("EstrellesDePrestigi");
                go.transform.SetParent(transform, false);
                _estrelles = go.AddComponent<SpriteRenderer>();
                _estrelles.sortingLayerID = _cos.sortingLayerID;
                _estrelles.sortingOrder = _cos.sortingOrder + 1;
            }
            _estrelles.sprite = dibuix;
            _estrelles.enabled = true;
            GirarLesEstrelles();
        }

        // Al nenúfar mira les mosques, que és on llança la llengua.
        private void MirarLesMosques() => Mirar(_xDeLesMosques < _posicioInicial.x);

        // Es gira el dibuix (flipX), no l'escala: amb escala negativa la
        // llengua, que s'orienta en coordenades del món, apuntaria al revés.
        private void Mirar(bool capALEsquerra)
        {
            BuscarPeces();
            if (_cos != null) _cos.flipX = elDibuixMiraALaDreta ? capALEsquerra : !capALEsquerra;
            GirarLesEstrelles();
            if (_llengua != null) _llengua.Girar(capALEsquerra == elDibuixMiraALaDreta);
        }

        // Les estrelles segueixen el gir del cos, i el desplaçament també.
        private void GirarLesEstrelles()
        {
            if (_estrelles == null || _cos == null) return;
            _estrelles.flipX = _cos.flipX;
            _estrelles.transform.localPosition = new Vector3(
                _cos.flipX ? -desplacamentDeLesEstrelles.x : desplacamentDeLesEstrelles.x, desplacamentDeLesEstrelles.y, 0f);
        }

#if UNITY_EDITOR
        // Per ajustar-lo en Play i veure-ho a l'instant.
        private void OnValidate()
        {
            if (Application.isPlaying) GirarLesEstrelles();
        }
#endif

        // Mentre camina mira cap on va. Si el destí és just a sobre o a sota,
        // es queda com estava.
        private IEnumerator MouresALaPosicio(Vector3 posicioObjectiu)
        {
            float dx = posicioObjectiu.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.01f) Mirar(dx < 0f);

            while (Vector3.Distance(transform.position, posicioObjectiu) >= 0.05f)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    posicioObjectiu,
                    _pantaPare.VelocitatDeMoviment * Time.deltaTime
                );
                yield return null;

            }
            transform.position = posicioObjectiu;
        }
        // Dura exactament 'temps', amb llengua o sense: les llenguades només
        // omplen l'espera, no la canvien.
        private IEnumerator Recollir(float temps)
        {
            int n = _llengua != null
                ? PlaDeLlenguades.Calcular(temps, llenguades, _llengua.Duracio, duracioMinima, _pla)
                : 0;

            float inici = Time.time;
            for (int i = 0; i < n; i++)
            {
                while (Time.time - inici < _pla[i].inici) yield return null;
                bool atrapa = (n - 1 - i) % llenguadesPerMosca == 0;
                _llengua.Llancar(_pla[i].durada, _pantaPare.Eixam, atrapa);
            }
            while (Time.time - inici < temps) yield return null;
        }

        private IEnumerator BuidarMosquesALaCapsa(double quantitat)
        {
            _pantaPare.AfegirMosquesALaCapsa(quantitat);
            yield return null;
        }

        // Tocar una granota que caça una mosca ingredient: la UI ofereix acabar-la
        // (anunci o gemes). Les altres, a fer diners.
        public static event System.Action<Panta, int> EnTocarUnaQueCaca;

        private int Index => _pantaPare != null ? _pantaPare.IndexDeGranota(this) : -1;
        private bool Caca => _pantaPare != null && _pantaPare.MoscaDeLaGranota(Index) != null;

        public void EnTocar()
        {
            if (Caca) { EnTocarUnaQueCaca?.Invoke(_pantaPare, Index); return; }
            IntentarEngegar();
        }

        // La crida el dit i, quan hi ha encarregat, també el Panta cada frame.
        // Una granota que caça una mosca no fa viatges de diners.
        public bool IntentarEngegar()
        {
            if (_pantaPare == null || Caca) return false;
            if (estatActual != EstatGranota.Idle) return false;

            StartCoroutine(CapturarMosques());
            return true;
        }

        private IEnumerator CapturarMosques()
        {
            // 1. Recolectar Mosca — amb terra dur: un encarregat Llegendari
            //    divideix el temps per 7 i sense això la granota parpellejaria.
            estatActual = EstatGranota.Recolectant;
            int k = Index;
            yield return Recollir(Mathf.Max(0.02f, _pantaPare.TempsFinsPle));

            // 2. Moures cap a la capsa
            estatActual = EstatGranota.MoventseACaixa;
            yield return MouresALaPosicio(_posicioCapsa);

            // 3. Buidar — es llegeix ara, no a Inicialitzar, perquè el
            //    pantà pot haver pujat de nivell mentre la granota corria
            estatActual = EstatGranota.Buidant;
            yield return new WaitForSeconds(Mathf.Max(0.02f, _pantaPare.TempsBuidar));
            yield return BuidarMosquesALaCapsa(_pantaPare.CapacitatPerGranota * _pantaPare.FactorDeDinersDeLaGranota(k));

            // 4. Tornar a nenufar
            estatActual = EstatGranota.MoventseAlNenufar;
            yield return MouresALaPosicio(_posicioInicial);
            MirarLesMosques();
            estatActual = EstatGranota.Idle;
        }

        // ---------------------------------------------------------------
        // Caçant una mosca ingredient: es queda al nenúfar llançant la llengua
        // de tant en tant (la mosca s'escapa); quan és l'hora, l'atrapa i la
        // porta a la cistella.
        // ---------------------------------------------------------------

        [Header("Caçant una mosca ingredient")]
        [Tooltip("Segons entre llenguades mentre espera (la mosca s'escapa)")]
        [SerializeField] private Vector2 segonsEntreIntents = new Vector2(2.5f, 5f);

        private float _properIntent;
        private bool _portant;

        private void Update()
        {
            if (_pantaPare == null || _portant || estatActual != EstatGranota.Idle || _llengua == null) return;
            string id = _pantaPare.MoscaDeLaGranota(Index, out int triada);
            if (id == null || _pantaPare.TeBombolla(Index)) return;
            if (Time.time < _properIntent) return;
            _properIntent = Time.time + Random.Range(segonsEntreIntents.x, segonsEntreIntents.y);
            _llengua.Llancar(_llengua.Duracio, _pantaPare.Eixam, false, triada);
        }

        // La té: l'atrapa, la porta a la cistella (enDeixar) i torna.
        public void PortarIngredient(int especial, System.Action enDeixar)
        {
            if (_portant || estatActual != EstatGranota.Idle || _pantaPare == null) return;
            StartCoroutine(Portar(especial, enDeixar));
        }

        private IEnumerator Portar(int especial, System.Action enDeixar)
        {
            _portant = true;
            estatActual = EstatGranota.Recolectant;
            if (_llengua != null)
            {
                _llengua.Llancar(_llengua.Duracio, _pantaPare.Eixam, true, especial);
                for (float t = 0f; t < _llengua.Duracio; t += Time.deltaTime) yield return null;
            }
            estatActual = EstatGranota.MoventseACaixa;
            yield return MouresALaPosicio(_posicioCapsa);
            estatActual = EstatGranota.Buidant;
            yield return new WaitForSeconds(Mathf.Max(0.02f, _pantaPare.TempsBuidar));
            enDeixar?.Invoke();
            estatActual = EstatGranota.MoventseAlNenufar;
            yield return MouresALaPosicio(_posicioInicial);
            MirarLesMosques();
            estatActual = EstatGranota.Idle;
            _portant = false;
        }

        private void OnDisable() => _portant = false;
    }
}
