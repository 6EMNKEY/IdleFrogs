using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // La silueta d'un encarregat en una ranura. Buida ensenya la silueta
    // fosca; amb encarregat assignat ensenya el seu retrat tal com és, i
    // mentre té l'habilitat encesa deixa anar partícules del color de la seva
    // raresa (si no n'hi ha cap de feta, se'n fan unes que pugen des de
    // darrere seu). Tocar-la obre el panell. Amb l'habilitat a punt, a sobre
    // hi surt un botonet del color de la raresa: tocar-lo l'activa. Quan
    // s'acaba, queda el text del temps (el que falta per tornar-la a fer servir).
    //
    // No es veu fins que els encarregats es desbloquegen (primer pantà a
    // nivell 5). No n'apaguem el GameObject, perquè llavors aquest mateix
    // script deixaria de córrer i no se sabria tornar a encendre: apaguem
    // el dibuix i el collider.
    //
    // Mateix patró que BotoDeMillora: dins del prefab del pantà es busca la
    // unitat sola, però a l'estació i a la tenda el botó no penja de la
    // unitat que representa i cal omplir el camp a mà.
    public class SiluetaDEncarregat : MonoBehaviour, IEsPotTocar
    {
        [Tooltip("Buit dins d'un prefab (es busca sol pujant per la jerarquia). " +
                 "Omple'l quan la silueta no penja de la unitat: l'Estació és del Tren.")]
        [SerializeField] private UnitatMillorable unitat;

        [Header("Aspecte")]
        [SerializeField] private SpriteRenderer retrat;
        [Tooltip("El dibuix que es veu quan la ranura és buida")]
        [SerializeField] private Sprite spriteBuit;
        [SerializeField] private Color colorBuit = new Color(0.15f, 0.15f, 0.2f, 0.85f);
        [Tooltip("Es veu quan hi ha un encarregat assignat però no té retrat")]
        [SerializeField] private Sprite spriteAssignat;

        [Tooltip("S'encén mentre l'habilitat està activa. Opcional: hi pots posar una llum, un halo...")]
        [SerializeField] private GameObject indicadorDHabilitat;

        [Header("Temps de l'habilitat")]
        [Tooltip("Opcional: un text del món (TextMeshPro, no UGUI) a sobre del sprite. Només es veu " +
                 "mentre l'habilitat està encesa (el que li queda) o recarregant (el que falta)")]
        [SerializeField] private TMP_Text textDelTemps;
        [Tooltip("Mentre recarrega, el sprite i el text es multipliquen per això: 1 = igual, 0 = negre")]
        [Range(0f, 1f)] [SerializeField] private float clarorEnRecarregar = 0.6f;

        [Header("Partícules de l'habilitat")]
        [Tooltip("Es pinten del color de la raresa i sonen mentre l'habilitat està encesa. " +
                 "Buit: es busca entre els fills")]
        [SerializeField] private ParticleSystem particules;

        [Header("Botó per activar l'habilitat")]
        [Tooltip("El botonet de sobre (un fill: es mou i s'edita al prefab). Ha de tenir un collider i " +
                 "BotoDHabilitatAlMon. Buit: se'n fa un en jugar, amb la icona i les mides d'aquí sota")]
        [SerializeField] private GameObject botoDHabilitat;
        [Tooltip("Opcional: el dibuix del botó (es deixa blanc, sense tenyir)")]
        [SerializeField] private SpriteRenderer fonsDelBotoDHabilitat;
        [Tooltip("Només si el botó es fa en jugar: la icona (buit: una estrella)")]
        [SerializeField] private Sprite iconaDelBoto;
        [SerializeField] private float midaDelBoto = 0.6f;
        [SerializeField] private float separacioDelBoto = 0.3f;

        private GameObject _boto;
        private SpriteRenderer _iconaDelBoto;
        private Sprite _iconaPerDefecte;
        private Color _colorPerDefecte = Color.white;
        private float _midaDeLaIcona;   // la mida (el costat més llarg) que ha de fer la icona, en unitats locals del botó

        // El botó de l'habilitat, si ara es veu (la guia hi apunta); si no, null.
        public Transform BotoDHabilitatVisible => _boto != null && _boto.activeInHierarchy ? _boto.transform : null;
        private SpriteRenderer _fonsDelBoto;
        private Vector3 _escalaDelBoto = Vector3.one;
        private EncarregatPosseit _assignat;

        private Collider2D _collider;
        private readonly ColorDelTemps _colorDelTemps = new ColorDelTemps();

        private void Awake()
        {
            if (unitat == null) unitat = GetComponentInParent<UnitatMillorable>();
            if (retrat == null) retrat = GetComponent<SpriteRenderer>();
            _collider = GetComponent<Collider2D>();
            if (particules == null) particules = GetComponentInChildren<ParticleSystem>(true);
            if (particules == null && retrat != null) particules = FerParticules();
            if (particules != null) particules.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            // El botó del prefab, si n'hi ha.
            if (botoDHabilitat != null)
            {
                _boto = botoDHabilitat;
                _fonsDelBoto = fonsDelBotoDHabilitat;
                _escalaDelBoto = _boto.transform.localScale;
                if (_boto.GetComponent<BotoDHabilitatAlMon>() == null) _boto.AddComponent<BotoDHabilitatAlMon>();
                _boto.GetComponent<BotoDHabilitatAlMon>().Inicialitzar(this);
                _boto.SetActive(false);
            }
        }

        // Unes partícules que pugen des de darrere de l'encarregat (el color, el de la raresa).
        private ParticleSystem FerParticules()
        {
            var go = new GameObject("ParticulesDHabilitat");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, retrat.sprite != null ? retrat.sprite.bounds.center.y : 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.55f);
            main.gravityModifier = -0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 200;
            ParticleSystem.EmissionModule em = ps.emission;
            em.rateOverTime = 45f;
            ParticleSystem.ShapeModule forma = ps.shape;
            forma.shapeType = ParticleSystemShapeType.Circle;
            forma.radius = retrat.sprite != null ? retrat.sprite.bounds.extents.x * 1.05f : 0.5f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            // Un sprite rodó, amb el material dels sprites (el del retrat).
            ParticleSystem.TextureSheetAnimationModule fulls = ps.textureSheetAnimation;
            fulls.enabled = true;
            fulls.mode = ParticleSystemAnimationMode.Sprites;
            fulls.AddSprite(FormesDeMostra.Estrella);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = retrat.sharedMaterial;
            r.sortingLayerID = retrat.sortingLayerID;
            r.sortingOrder = retrat.sortingOrder - 1;   // darrere de l'encarregat
            return ps;
        }

        // El botonet de sobre: un cercle del color de la raresa amb la icona.
        private void FerElBoto()
        {
            _boto = new GameObject("BotoDHabilitat");
            _boto.transform.SetParent(transform, false);
            _fonsDelBoto = _boto.AddComponent<SpriteRenderer>();
            _fonsDelBoto.sprite = FormesDeMostra.Cercle;
            _fonsDelBoto.sortingLayerID = retrat.sortingLayerID;
            _fonsDelBoto.sortingOrder = retrat.sortingOrder + 5;
            var ic = new GameObject("Icona").AddComponent<SpriteRenderer>();
            ic.transform.SetParent(_boto.transform, false);
            ic.sprite = iconaDelBoto != null ? iconaDelBoto : FormesDeMostra.Estrella;
            ic.color = iconaDelBoto != null ? Color.white : new Color(1f, 0.95f, 0.6f);
            ic.sortingLayerID = retrat.sortingLayerID;
            ic.sortingOrder = retrat.sortingOrder + 6;
            float midaIcona = ic.sprite.bounds.size.y > 0 ? 0.7f * FormesDeMostra.Cercle.bounds.size.y / ic.sprite.bounds.size.y : 1f;
            ic.transform.localScale = Vector3.one * midaIcona;
            var col = _boto.AddComponent<CircleCollider2D>();
            col.radius = FormesDeMostra.Cercle.bounds.extents.x;
            _boto.AddComponent<BotoDHabilitatAlMon>().Inicialitzar(this);
            float dalt = retrat.sprite != null ? retrat.sprite.bounds.max.y : 1f;
            Vector3 escala = transform.lossyScale;
            float mida = midaDelBoto / Mathf.Max(0.01f, FormesDeMostra.Cercle.bounds.size.y);
            _boto.transform.localScale = new Vector3(mida / Mathf.Max(0.01f, escala.x), mida / Mathf.Max(0.01f, escala.y), 1f);
            _boto.transform.localPosition = new Vector3(0f, dalt + separacioDelBoto / Mathf.Max(0.01f, escala.y), 0f);
            _escalaDelBoto = _boto.transform.localScale;
            _boto.SetActive(false);
        }

        // El botó de sobre: activar-la (amb el seu so).
        public void ActivarHabilitat()
        {
            if (_assignat == null || GestorDEncarregats.Instancia == null) return;
            if (GestorDEncarregats.Instancia.ActivarHabilitat(_assignat)) GestorDAudio.Sonar(So.Potenciador);
            Refrescar();
        }

        private void PosarElBoto(EncarregatPosseit e)
        {
            bool llesta = e != null && e.definicio != null && e.Estat == EstatDHabilitat.Llesta;
            if (!llesta) { if (_boto != null && _boto.activeSelf) _boto.SetActive(false); return; }
            if (_boto == null) FerElBoto();
            // Sense tenyir: el dibuix tal com és (la raresa ja la diuen les partícules).
            if (_fonsDelBoto != null) _fonsDelBoto.color = Color.white;
            PosarIconaDeLHabilitat(e.definicio);
            if (!_boto.activeSelf) _boto.SetActive(true);
        }

        // La icona de la seva habilitat (la llista del panell d'encarregats);
        // si no n'hi ha, la que tenia el botó. Fa sempre la mateixa mida.
        private void PosarIconaDeLHabilitat(EncarregatSO def)
        {
            if (_iconaDelBoto == null)
            {
                foreach (SpriteRenderer sr in _boto.GetComponentsInChildren<SpriteRenderer>(true))
                    if (sr != _fonsDelBoto) { _iconaDelBoto = sr; break; }
                if (_iconaDelBoto == null || _iconaDelBoto.sprite == null) return;
                _iconaPerDefecte = _iconaDelBoto.sprite;
                _colorPerDefecte = _iconaDelBoto.color;
                // Sempre per sobre del cercle (a l'escena n'hi havia una per sota, que no es veia).
                if (_fonsDelBoto != null)
                {
                    _iconaDelBoto.sortingLayerID = _fonsDelBoto.sortingLayerID;
                    if (_iconaDelBoto.sortingOrder <= _fonsDelBoto.sortingOrder) _iconaDelBoto.sortingOrder = _fonsDelBoto.sortingOrder + 1;
                }
                Vector3 s = _iconaDelBoto.transform.localScale;
                _midaDeLaIcona = Mathf.Max(_iconaPerDefecte.bounds.size.x * s.x, _iconaPerDefecte.bounds.size.y * s.y);
            }
            Sprite icona = PanellDEncarregats.Instancia != null ? PanellDEncarregats.Instancia.IconaPer(def.lloc, def.efecte) : null;
            if (icona == null) icona = _iconaPerDefecte;
            if (icona == null || _iconaDelBoto.sprite == icona) return;
            _iconaDelBoto.sprite = icona;
            _iconaDelBoto.color = icona == _iconaPerDefecte ? _colorPerDefecte : Color.white;
            float costat = Mathf.Max(icona.bounds.size.x, icona.bounds.size.y);
            _iconaDelBoto.transform.localScale = Vector3.one * (_midaDeLaIcona / Mathf.Max(0.01f, costat));
        }

        // Que bategui una mica, perquè es vegi que es pot tocar.
        private void Update()
        {
            if (_boto == null || !_boto.activeSelf) return;
            float b = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.07f;
            _boto.transform.localScale = _escalaDelBoto * b;
        }

        private void Start()
        {
            if (unitat == null)
            {
                Debug.LogError("SiluetaDEncarregat: necessita una UnitatMillorable (al pare o al camp)", this);
                enabled = false;
                return;
            }
            // Amb la cuina, el restaurant no és un tram de la cadena: no té encarregat.
            if (unitat is Tenda && Funcionalitats.Comandes)
            {
                gameObject.SetActive(false);
                return;
            }

            if (GestorDEncarregats.Instancia != null)
                GestorDEncarregats.Instancia.EnCanviDEncarregats += Refrescar;

            // El tick de segon: l'habilitat s'apaga sola i l'indicador ha de
            // seguir-la encara que no canviï cap assignació.
            if (GameManager.Instancia != null)
                GameManager.Instancia.EnTickDeSegon += Refrescar;

            // Comprar el pantà també la pot fer aparèixer.
            unitat.EnCanviDeNivell += Refrescar;

            Refrescar();
        }

        private void OnDestroy()
        {
            if (GestorDEncarregats.Instancia != null)
                GestorDEncarregats.Instancia.EnCanviDEncarregats -= Refrescar;
            if (GameManager.Instancia != null)
                GameManager.Instancia.EnTickDeSegon -= Refrescar;
            if (unitat != null) unitat.EnCanviDeNivell -= Refrescar;
        }

        public void EnTocar()
        {
            if (!enabled) return;
            if (PanellDEncarregats.Instancia != null)
                PanellDEncarregats.Instancia.Obrir(unitat);
        }

        private void Refrescar()
        {
            if (retrat == null || unitat == null) return;

            bool visible = unitat.EstaComprat &&
                           GestorDEncarregats.Instancia != null &&
                           GestorDEncarregats.Instancia.EstanDesbloquejats;

            retrat.enabled = visible;
            if (_collider != null) _collider.enabled = visible;
            if (!visible)
            {
                if (indicadorDHabilitat != null) indicadorDHabilitat.SetActive(false);
                Particules(false, Color.white);
                PintarTemps(null);
                _assignat = null;
                PosarElBoto(null);
                return;
            }

            EncarregatPosseit assignat = GestorDEncarregats.Instancia != null
                ? GestorDEncarregats.Instancia.ALaRanura(unitat.Ranura)
                : null;

            if (assignat == null || assignat.definicio == null)
            {
                if (spriteBuit != null) retrat.sprite = SpritesDelPais.Substituir(spriteBuit);
                retrat.color = colorBuit;
                if (indicadorDHabilitat != null) indicadorDHabilitat.SetActive(false);
                Particules(false, Color.white);
                PintarTemps(null);
                _assignat = null;
                PosarElBoto(null);
                return;
            }

            // El sprite del món (no el retrat del panell): el seu, el del seu
            // tipus o el de per defecte del catàleg; si no n'hi ha cap, el de
            // "n'hi ha un" d'aquesta silueta.
            Sprite s = GestorDEncarregats.Instancia != null
                ? GestorDEncarregats.Instancia.SpriteAlMonDe(assignat.definicio)
                : assignat.definicio.spriteAlMon;
            if (s == null) s = SpritesDelPais.Substituir(spriteAssignat);
            if (s != null) retrat.sprite = s;
            // Recarregant: el sprite més fosc, com el text del temps.
            float f = assignat.Estat == EstatDHabilitat.Recarregant ? Mathf.Clamp01(clarorEnRecarregar) : 1f;
            retrat.color = new Color(f, f, f, 1f);
            if (indicadorDHabilitat != null) indicadorDHabilitat.SetActive(assignat.HabilitatActiva);
            Particules(assignat.HabilitatActiva, ColorsDeRaresa.Per(assignat.definicio.raresa));
            PintarTemps(assignat);
            _assignat = assignat;
            PosarElBoto(assignat);
        }

        // Es crida cada segon amb la resta: així el compte enrere avança.
        private void PintarTemps(EncarregatPosseit e)
        {
            if (textDelTemps == null) return;
            bool cal = e != null && e.definicio != null && e.Estat != EstatDHabilitat.Llesta;
            // El component i no el GameObject: si el text fos al mateix objecte
            // que la silueta, apagar-lo l'aturaria a ella també.
            textDelTemps.enabled = cal;
            if (!cal) return;
            textDelTemps.text = e.TempsDeLHabilitat;
            _colorDelTemps.Pintar(textDelTemps, e.Estat == EstatDHabilitat.Recarregant, clarorEnRecarregar);
        }

        // Es crida cada segon: només s'arrenca o s'atura quan canvia, perquè
        // tornar a fer Play reiniciaria l'emissió. En aturar-se, les que ja
        // volen s'acaben de fondre.
        private void Particules(bool enceses, Color color)
        {
            if (particules == null) return;
            if (enceses)
            {
                ParticleSystem.MainModule main = particules.main;
                main.startColor = color;
                if (!particules.isEmitting) particules.Play();
            }
            else if (particules.isEmitting)
            {
                particules.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
