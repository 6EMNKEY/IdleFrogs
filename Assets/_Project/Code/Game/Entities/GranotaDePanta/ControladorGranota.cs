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
        [Tooltip("Quantes vegades llança la llengua cada recol·lecció. L'última acaba just quan " +
                 "la granota marxa cap a la capsa")]
        [Range(1, 4)] [SerializeField] private int llenguades = 2;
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
        // La cuina: quan va començar el viatge (el temps compta per a la seva
        // mosca ingredient; el progrés el guarda el pantà).
        private float _iniciDelViatge;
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
        // 'especial' (o -1): la mosca ingredient de la granota. 'porta': ja la
        // té a punt (l'última llenguada l'atrapa). 'nomesEspecial': tot
        // ingredients; totes les llenguades hi van i, fins que la té a punt,
        // s'escapa (cap mosca normal).
        private IEnumerator Recollir(float temps, int especial, bool porta, bool nomesEspecial)
        {
            int n = _llengua != null
                ? PlaDeLlenguades.Calcular(temps, llenguades, _llengua.Duracio, duracioMinima, _pla)
                : 0;

            float inici = Time.time;
            for (int i = 0; i < n; i++)
            {
                while (Time.time - inici < _pla[i].inici) yield return null;
                bool darrera = i == n - 1;
                bool atrapa = nomesEspecial ? darrera && porta : (n - 1 - i) % llenguadesPerMosca == 0;
                int objectiu = nomesEspecial || (darrera && porta) ? especial : -1;
                _llengua.Llancar(_pla[i].durada, _pantaPare.Eixam, atrapa, objectiu);
            }
            while (Time.time - inici < temps) yield return null;
        }

        private IEnumerator BuidarMosquesALaCapsa(double quantitat)
        {
            _pantaPare.AfegirMosquesALaCapsa(quantitat);
            yield return null;
        }

        public void EnTocar() => IntentarEngegar();

        // La crida el dit i, quan hi ha encarregat, també el Panta cada frame.
        public bool IntentarEngegar()
        {
            if (_pantaPare == null) return false;
            if (estatActual != EstatGranota.Idle) return false;

            StartCoroutine(CapturarMosques());
            return true;
        }

        private IEnumerator CapturarMosques()
        {
            // 1. Recolectar Mosca — amb terra dur: un encarregat Llegendari
            //    divideix el temps per 7 i sense això la granota parpellejaria.
            estatActual = EstatGranota.Recolectant;
            _iniciDelViatge = Time.time;
            // Si la seva mosca ingredient ja és a punt, aquest viatge la caça.
            int k = _pantaPare.IndexDeGranota(this);
            bool portaIngredient = _pantaPare.IngredientLlest(k, out int especial);
            // Una granota que caça una mosca ingredient no menja mosques normals:
            // totes les seves llenguades hi van, i s'escapa fins que és a punt.
            bool nomesEspecial = especial >= 0;
            yield return Recollir(Mathf.Max(0.02f, _pantaPare.TempsFinsPle), especial, portaIngredient, nomesEspecial);

            // 2. Moures cap a la capsa
            estatActual = EstatGranota.MoventseACaixa;
            yield return MouresALaPosicio(_posicioCapsa);

            // 3. Buidar — es llegeix ara, no a Inicialitzar, perquè el
            //    pantà pot haver pujat de nivell mentre la granota corria
            estatActual = EstatGranota.Buidant;
            yield return new WaitForSeconds(Mathf.Max(0.02f, _pantaPare.TempsBuidar));
            // Els diners: només si aquesta granota no caça cap mosca ingredient.
            yield return BuidarMosquesALaCapsa(_pantaPare.CapacitatPerGranota * _pantaPare.FactorDeDinersDeLaGranota(k));
            if (portaIngredient) _pantaPare.CobrarIngredient(k, transform.position);
            _pantaPare.AvancarIngredient(k, Time.time - _iniciDelViatge);

            // 4. Tornar a nenufar
            estatActual = EstatGranota.MoventseAlNenufar;
            yield return MouresALaPosicio(_posicioInicial);
            MirarLesMosques();
            estatActual = EstatGranota.Idle;
        }



    }
}
