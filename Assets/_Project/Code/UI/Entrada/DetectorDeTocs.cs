using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // L'única porta d'entrada dels tocs al món.
    //
    // Prémer i deixar anar sense moure's gaire és un toc: es busca què hi ha
    // sota el dit i se li crida EnTocar(). Si el dit es mou més d'uns
    // mil·límetres és un arrossegament: es desplaça la càmera i, en deixar
    // anar, no es toca res. Per això el toc es decideix en DEIXAR ANAR i no
    // en prémer, que és el que feia OnMouseDown i el que fa impossible
    // arrossegar sense engegar granotes.
    //
    // Funciona amb ratolí i amb dit (Input System nou). Un sol component a
    // l'escena, per exemple a la càmera.
    public class DetectorDeTocs : MonoBehaviour
    {
        [SerializeField] private Camera cameraDelMon;
        [Tooltip("Opcional: la càmera que s'arrossega (ControladorDeCamera als pantans, " +
                 "ControladorDeCameraDelMapa al mapa). Sense, els arrossegaments no fan res.")]
        [SerializeField] private MonoBehaviour controladorDeCamera;

        [Tooltip("Quants mil·límetres de pantalla s'ha de moure el dit perquè deixi de ser un toc")]
        [SerializeField] private float millimetresPerArrossegar = 3f;

        private ICameraArrossegable _camera;
        private bool _premut;
        private bool _arrossegant;
        private bool _vaComencarSobreLaUI;
        private Vector2 _inici;
        private Vector2 _anterior;
        // El que hi havia sota el dit en prémer: creix mentre està premut.
        private Transform _sota;

        private readonly List<Collider2D> _colliders = new List<Collider2D>();
        private readonly List<RaycastResult> _resultatsUI = new List<RaycastResult>();
        private ContactFilter2D _filtre;
        private PointerEventData _dadesUI;
        private EventSystem _esDeLesDades;

        private void Awake()
        {
            if (cameraDelMon == null) cameraDelMon = Camera.main;
            _camera = controladorDeCamera as ICameraArrossegable;
            if (_camera == null && cameraDelMon != null)
                _camera = cameraDelMon.GetComponent<ICameraArrossegable>();

            _filtre = ContactFilter2D.noFilter;   // inclou triggers: els botons poden ser-ho
        }

        // Dpi a 0 passa en alguns Android i a l'editor: llavors 12 px.
        private float LlindarEnPixels
        {
            get
            {
                float dpi = Screen.dpi;
                return dpi > 0 ? Mathf.Max(8f, dpi / 25.4f * millimetresPerArrossegar) : 12f;
            }
        }

        private void Update()
        {
            Pointer punter = Pointer.current;
            if (punter == null || cameraDelMon == null) return;

            Vector2 pos = punter.position.ReadValue();

            if (punter.press.wasPressedThisFrame)
            {
                _premut = true;
                _arrossegant = false;
                _inici = pos;
                _anterior = pos;
                _vaComencarSobreLaUI = SobreLaUI(pos);
                if (_camera != null) _camera.Aturar();
                _sota = !_vaComencarSobreLaUI && QueHiHaSota(pos) is Component c ? c.transform : null;
                PulsacioVisual.Premer(_sota);
            }
            else if (_premut && punter.press.isPressed)
            {
                // Un gest que comença sobre un panell és del panell: ni toca
                // el món ni mou la càmera, encara que el dit surti del panell.
                if (!_arrossegant && !_vaComencarSobreLaUI &&
                    (pos - _inici).sqrMagnitude > LlindarEnPixels * LlindarEnPixels)
                {
                    _arrossegant = true;
                    if (_camera != null) _camera.ComencarArrossegament();
                    // Arrossegar no és tocar: torna a la seva mida.
                    PulsacioVisual.Amollar(_sota);
                    _sota = null;
                }

                if (_arrossegant && _camera != null)
                    _camera.Arrossegar(pos - _anterior);

                _anterior = pos;
            }

            // A part de l'if de dalt: un toc molt ràpid pot prémer i deixar
            // anar dins del mateix frame.
            if (_premut && punter.press.wasReleasedThisFrame)
            {
                _premut = false;
                PulsacioVisual.Amollar(_sota);
                _sota = null;

                if (_arrossegant)
                {
                    if (_camera != null) _camera.Amollar();
                }
                // Un pessic per fer zoom tampoc és un toc.
                else if (!_vaComencarSobreLaUI && (_camera == null || !_camera.HaFetZoom))
                {
                    Tocar(pos);
                }

                _arrossegant = false;
            }
        }

        private bool SobreLaUI(Vector2 posPantalla)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;

            if (_dadesUI == null || _esDeLesDades != es)
            {
                _dadesUI = new PointerEventData(es);
                _esDeLesDades = es;
            }
            _dadesUI.position = posPantalla;

            _resultatsUI.Clear();
            es.RaycastAll(_dadesUI, _resultatsUI);
            return _resultatsUI.Count > 0;
        }

        private void Tocar(Vector2 posPantalla)
        {
            IEsPotTocar sota = QueHiHaSota(posPantalla);
            if (sota == null) return;
            // A l'analítica, com els botons: "mon/" i el camí de l'objecte tocat.
            if (sota is Component c) Analitica.Registrar("toc", ("boto", "mon/" + RegistreDeTocs.Cami(c.transform)));
            sota.EnTocar();
        }

        // El que es dibuixa més amunt d'entre el que es pot tocar en aquest punt.
        private IEsPotTocar QueHiHaSota(Vector2 posPantalla)
        {
            float distancia = -cameraDelMon.transform.position.z;
            Vector3 mon = cameraDelMon.ScreenToWorldPoint(new Vector3(posPantalla.x, posPantalla.y, distancia));

            _colliders.Clear();
            Physics2D.OverlapPoint(mon, _filtre, _colliders);
            if (_colliders.Count == 0) return null;

            IEsPotTocar millor = null;
            long millorOrdre = long.MinValue;
            float millorZ = float.PositiveInfinity;

            foreach (Collider2D c in _colliders)
            {
                if (c == null) continue;

                IEsPotTocar candidat = c.GetComponent<IEsPotTocar>() ?? c.GetComponentInParent<IEsPotTocar>();
                if (candidat == null) continue;

                // Un component apagat no rep tocs (com passava amb OnMouseDown).
                if (candidat is Behaviour b && !b.isActiveAndEnabled) continue;

                long ordre = OrdreDeDibuix(c);
                float z = c.transform.position.z;

                // Guanya el que es dibuixa a sobre; a igualtat, el més a prop
                // de la càmera (Z més petita amb la càmera a Z negativa).
                if (ordre > millorOrdre || (ordre == millorOrdre && z < millorZ))
                {
                    millor = candidat;
                    millorOrdre = ordre;
                    millorZ = z;
                }
            }

            return millor;
        }

        // Ordenació igual que la de dibuix: primer la capa, després l'ordre.
        //
        // Amb un Sorting Group (els pantans de dalt i de baix respecte al
        // tren) mana el del grup sencer: un sprite amb ordre 50 dins d'un
        // pantà de dalt queda per sota del tren encara que el número sigui
        // més alt. L'ordre propi només desempata dins del mateix grup.
        private static long OrdreDeDibuix(Collider2D c)
        {
            SpriteRenderer sr = c.GetComponent<SpriteRenderer>() ?? c.GetComponentInParent<SpriteRenderer>();
            if (sr == null) return 0;

            long propi = Clau(sr.sortingLayerID, sr.sortingOrder);
            // El més exterior: és el que es compara amb la resta del món.
            SortingGroup[] grups = sr.GetComponentsInParent<SortingGroup>();
            long exterior = grups.Length > 0
                ? Clau(grups[grups.Length - 1].sortingLayerID, grups[grups.Length - 1].sortingOrder)
                : propi;

            return exterior * 10_000_000L + propi;
        }

        // Una capa val més que qualsevol ordre dins d'una capa (±32768).
        private static long Clau(int capa, int ordre) =>
            (long)SortingLayer.GetLayerValueFromID(capa) * 70_000L + ordre;
    }
}
