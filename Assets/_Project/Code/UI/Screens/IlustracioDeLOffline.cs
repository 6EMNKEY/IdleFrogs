using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // Un emissor de partícules de la il·lustració de l'offline: d'on surten,
    // cap on van, com són i com s'esvaeixen.
    [System.Serializable]
    public class EmissorDeParticules
    {
        public bool actiu = true;
        [Tooltip("Buit: la partícula comuna (Sprite De Particula)")]
        public Sprite sprite;
        public Color color = new Color(1f, 0.86f, 0.35f, 1f);
        [Tooltip("El color al final de la vida (es barreja amb el d'inici)")]
        public Color colorFinal = new Color(1f, 0.95f, 0.7f, 1f);

        [Header("Quantes i com de grans")]
        [Min(0f)] public float perSegon = 10f;
        [Tooltip("Mida en sortir, en unitats del Canvas (mínima i màxima)")]
        public Vector2 mida = new Vector2(8f, 16f);
        [Tooltip("La mida al final, en fracció de la d'inici")]
        [Range(0f, 2f)] public float midaFinal = 0.6f;

        [Header("Moviment")]
        [Tooltip("Velocitat en sortir (mínima i màxima)")]
        public Vector2 velocitat = new Vector2(50f, 130f);
        [Tooltip("Com frenen (0: no frenen)")]
        [Min(0f)] public float frenada = 0.6f;
        [Tooltip("Empenta cap amunt (negativa: cauen), unitats per segon²")]
        public float gravetat = 0f;
        [Tooltip("Gir de cada partícula, graus per segon (mínim i màxim)")]
        public Vector2 gir = Vector2.zero;

        [Header("D'on surten i cap on")]
        [Tooltip("Lluny del centre del dibuix on neixen, en fracció de la seva mida (0: el centre, 0,5: la vora)")]
        public Vector2 sortida = new Vector2(0.3f, 0.3f);
        [Tooltip("Mou el punt d'on surten, en fracció del dibuix")]
        public Vector2 desplacament = Vector2.zero;
        [Tooltip("Direccions, en graus (0: dreta, 90: amunt). 0 i 360: totes")]
        [Range(0f, 360f)] public float angleMinim = 0f;
        [Range(0f, 360f)] public float angleMaxim = 360f;

        [Header("Vida")]
        [Tooltip("Segons que dura cadascuna (mínim i màxim)")]
        public Vector2 vida = new Vector2(0.8f, 1.4f);
        [Tooltip("Part de la vida que triga a aparèixer")]
        [Range(0f, 1f)] public float aparicio = 0.15f;
        [Tooltip("A partir de quina part de la vida s'esvaeix")]
        [Range(0f, 1f)] public float esvaimentDes = 0.45f;

        [System.NonSerialized] public float deute;
    }

    // La il·lustració del panell de l'offline (la granota meditant amb la
    // moneda), animada. De darrere a davant:
    //   monedes que leviten → partícules de la granota → granota →
    //   partícules de la moneda → la moneda central
    //
    // Les monedes que leviten són els fills de Monedes De Fons: a l'escena es
    // poden moure, fer més grans, duplicar o esborrar. Si no n'hi ha cap, en joc
    // se'n fan a l'atzar; a l'engranatge del component, "Generar les monedes"
    // les torna a fer amb la llavor. Tot va amb el temps real i només amb el
    // panell obert; els valors es poden retocar en joc i es veu a l'acte.
    public class IlustracioDeLOffline : MonoBehaviour
    {
        [Header("Capes (de darrere a davant)")]
        [SerializeField] private RectTransform monedesDeFons;
        [SerializeField] private RectTransform particulesDeLaGranota;
        [SerializeField] private RectTransform granota;
        [SerializeField] private RectTransform particulesDeLaMoneda;
        [SerializeField] private RectTransform moneda;

        [Header("Monedes que leviten: per generar-les")]
        [SerializeField] private Sprite spriteDeMoneda;
        [Min(0)] [SerializeField] private int quantesMonedes = 7;
        [Tooltip("Mida, en unitats del Canvas (mínima i màxima)")]
        [SerializeField] private Vector2 midaDeLesMonedes = new Vector2(34f, 70f);
        [Tooltip("Fins on van, en fracció de la mida de la il·lustració des del centre")]
        [SerializeField] private Vector2 escampament = new Vector2(0.62f, 0.5f);
        [Tooltip("Fins on baixen com a molt, des del centre, en fracció de l'alçada de la il·lustració " +
                 "(0: la meitat de la granota; 0,2: més amunt). Ja hi compta el bot")]
        [Range(-0.5f, 0.5f)] [SerializeField] private float alcadaMinima = 0f;
        [Tooltip("Una altra llavor, una altra disposició (també el ritme de cada moneda)")]
        [SerializeField] private int llavor = 7;

        [Header("Monedes que leviten: moviment")]
        [Tooltip("Quant pugen i baixen, en unitats del Canvas")]
        [Min(0f)] [SerializeField] private float botDeLesMonedes = 14f;
        [Tooltip("Velocitat del bot (mínima i màxima)")]
        [SerializeField] private Vector2 velocitatDelBot = new Vector2(0.9f, 1.7f);
        [Tooltip("Quant es balancegen, en graus (0: gens)")]
        [Range(0f, 45f)] [SerializeField] private float balanceig = 6f;
        [Tooltip("Quant creixen i s'encongeixen, en fracció (0: gens)")]
        [Range(0f, 0.3f)] [SerializeField] private float respiracio = 0.05f;

        [Header("Partícules")]
        [Tooltip("La partícula dels emissors que no en tenen una de pròpia")]
        [SerializeField] private Sprite spriteDeParticula;
        [Tooltip("Fins on baixen com a molt, des del centre, en fracció de l'alçada de la il·lustració " +
                 "(-0,5: la vora de baix; 0: la meitat de la granota). Per sota s'esvaeixen: no tapen el número")]
        [Range(-1f, 0.5f)] [SerializeField] private float limitDeBaix = -0.45f;
        [Tooltip("Unitats del Canvas que triguen a esvair-se un cop passen el límit")]
        [Min(1f)] [SerializeField] private float esvaimentAlLimit = 30f;
        [Tooltip("Les petites, de darrere de la moneda (per sobre de la granota)")]
        [SerializeField] private EmissorDeParticules deLaMoneda = new EmissorDeParticules
        {
            perSegon = 16f, mida = new Vector2(7f, 15f), velocitat = new Vector2(50f, 130f),
            vida = new Vector2(0.8f, 1.4f), sortida = new Vector2(0.3f, 0.3f),
        };
        [Tooltip("Les grans, de darrere de la granota (es veuen pel voltant del dibuix)")]
        [SerializeField] private EmissorDeParticules deLaGranota = new EmissorDeParticules
        {
            perSegon = 7f, mida = new Vector2(16f, 32f), velocitat = new Vector2(35f, 85f), gravetat = 15f,
            vida = new Vector2(1.5f, 2.6f), sortida = new Vector2(0.3f, 0.3f),
        };

        private class Particula
        {
            public RectTransform rt;
            public Image img;
            public EmissorDeParticules emissor;
            public Vector2 velocitat;
            public float vida, edat, mida, gir;
        }

        private class MonedaQueLevita
        {
            public RectTransform rt;
            public Vector2 base_;
            public Vector3 escala;
            public float fase, velocitat;
        }

        private readonly List<Particula> _vives = new List<Particula>();
        private readonly Stack<Particula> _lliures = new Stack<Particula>();
        private readonly List<MonedaQueLevita> _monedes = new List<MonedaQueLevita>();
        private bool _monedesLlestes;

        private void OnEnable()
        {
            // Sense les partícules de la vegada anterior.
            for (int i = _vives.Count - 1; i >= 0; i--) Alliberar(i);
            deLaMoneda.deute = deLaGranota.deute = 0f;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float t = Time.unscaledTime;

            if (!_monedesLlestes) PrepararMonedes();
            foreach (MonedaQueLevita m in _monedes)
            {
                if (m.rt == null) continue;
                float ona = Mathf.Sin(t * m.velocitat + m.fase);
                m.rt.anchoredPosition = m.base_ + Vector2.up * (ona * botDeLesMonedes);
                m.rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * m.velocitat * 0.7f + m.fase * 1.3f) * balanceig);
                m.rt.localScale = m.escala * (1f + Mathf.Sin(t * m.velocitat * 1.3f + m.fase) * respiracio);
            }

            Emetre(deLaMoneda, particulesDeLaMoneda, moneda, dt);
            Emetre(deLaGranota, particulesDeLaGranota, granota, dt);

            for (int i = _vives.Count - 1; i >= 0; i--)
            {
                Particula p = _vives[i];
                EmissorDeParticules e = p.emissor;
                p.edat += dt;
                float f = p.edat / p.vida;
                if (f >= 1f) { Alliberar(i); continue; }
                p.velocitat *= Mathf.Max(0f, 1f - e.frenada * dt);
                p.velocitat += Vector2.up * (e.gravetat * dt);
                p.rt.anchoredPosition += p.velocitat * dt;
                // Per sota del límit s'esvaeix de pressa (i desapareix): no baixa fins al número.
                float limit = Limit(p.rt);
                float sotaElLimit = Mathf.InverseLerp(limit - esvaimentAlLimit, limit, p.rt.anchoredPosition.y);
                if (sotaElLimit <= 0f) { Alliberar(i); continue; }
                if (p.gir != 0f) p.rt.Rotate(0f, 0f, p.gir * dt);
                float alfa = (e.aparicio > 0f ? Mathf.Min(f / e.aparicio, 1f) : 1f) *
                             (1f - Mathf.InverseLerp(e.esvaimentDes, 1f, f));
                Color c = Color.Lerp(e.color, e.colorFinal, f);
                c.a *= alfa * sotaElLimit;
                p.img.color = c;
                float m = p.mida * Mathf.Lerp(1f, e.midaFinal, f);
                p.rt.sizeDelta = new Vector2(m, m);
            }
        }

        // ---------------------------------------------------------------
        // Monedes que leviten
        // ---------------------------------------------------------------

        // Les que hi ha a l'escena (fills de Monedes De Fons); si no n'hi ha cap,
        // se'n fan quan la il·lustració ja té mida.
        private void PrepararMonedes()
        {
            if (monedesDeFons == null) { _monedesLlestes = true; return; }
            if (monedesDeFons.childCount == 0)
            {
                if (monedesDeFons.rect.width <= 1f) return;
                GenerarLesMonedes();
            }
            var atzar = new System.Random(llavor);
            foreach (RectTransform fill in monedesDeFons)
            {
                _monedes.Add(new MonedaQueLevita
                {
                    rt = fill,
                    base_ = fill.anchoredPosition,
                    escala = fill.localScale,
                    fase = (float)atzar.NextDouble() * Mathf.PI * 2f,
                    velocitat = Mathf.Lerp(velocitatDelBot.x, velocitatDelBot.y, (float)atzar.NextDouble()),
                });
            }
            _monedesLlestes = true;
        }

        // Esborra les monedes que hi hagi i en fa de noves amb la llavor.
        [ContextMenu("Generar les monedes (amb la llavor)")]
        public void GenerarLesMonedes()
        {
            if (monedesDeFons == null || spriteDeMoneda == null) return;
            for (int i = monedesDeFons.childCount - 1; i >= 0; i--)
            {
                GameObject vella = monedesDeFons.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(vella);
                else
                {
#if UNITY_EDITOR
                    UnityEditor.Undo.DestroyObjectImmediate(vella);
#else
                    DestroyImmediate(vella);
#endif
                }
            }
            _monedes.Clear();
            _monedesLlestes = false;

            Rect zona = monedesDeFons.rect;
            if (zona.width <= 1f) zona = new Rect(0f, 0f, 500f, 500f);
            var atzar = new System.Random(llavor);
            for (int i = 0; i < quantesMonedes; i++)
            {
                var go = new GameObject($"Moneda {i + 1}", typeof(RectTransform), typeof(Image));
#if UNITY_EDITOR
                if (!Application.isPlaying) UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Monedes que leviten");
#endif
                var rt = (RectTransform)go.transform;
                rt.SetParent(monedesDeFons, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                float mida = Mathf.Lerp(midaDeLesMonedes.x, midaDeLesMonedes.y, (float)atzar.NextDouble());
                rt.sizeDelta = new Vector2(mida, mida);
                // Repartides en angles per la meitat de dalt (de dreta a esquerra), perquè
                // no s'amunteguin; mai per sota de l'alçada mínima, comptant-hi el bot.
                float angle = (i + 0.2f + (float)atzar.NextDouble() * 0.6f) / Mathf.Max(1, quantesMonedes) * Mathf.PI;
                float radi = Mathf.Lerp(0.6f, 1f, (float)atzar.NextDouble());
                float x = Mathf.Cos(angle) * zona.width * escampament.x * radi;
                float y = Mathf.Sin(angle) * zona.height * escampament.y * radi;
                float minim = alcadaMinima * zona.height + botDeLesMonedes + mida * 0.5f;
                if (y < minim) y = minim + (float)atzar.NextDouble() * zona.height * 0.08f;
                rt.anchoredPosition = new Vector2(x, y);
                var img = go.GetComponent<Image>();
                img.sprite = spriteDeMoneda;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        // ---------------------------------------------------------------
        // Partícules
        // ---------------------------------------------------------------

        private void Emetre(EmissorDeParticules e, RectTransform capa, RectTransform font, float dt)
        {
            if (e == null || !e.actiu || capa == null || font == null) return;
            Sprite sprite = e.sprite != null ? e.sprite : spriteDeParticula;
            if (sprite == null) return;
            e.deute += e.perSegon * dt;
            while (e.deute >= 1f)
            {
                e.deute -= 1f;
                Llancar(e, sprite, capa, font);
            }
        }

        // L'alçada de baix, en les coordenades de la capa de la partícula (des del seu centre).
        private float Limit(RectTransform particula)
        {
            var capa = particula.parent as RectTransform;
            return capa != null ? limitDeBaix * capa.rect.height : float.MinValue;
        }

        private void Llancar(EmissorDeParticules e, Sprite sprite, RectTransform capa, RectTransform font)
        {
            // El centre del dibuix d'on surten, en coordenades de la capa.
            Vector2 mida = font.rect.size;
            Vector2 centre = (Vector2)capa.InverseTransformPoint(font.TransformPoint(font.rect.center)) +
                             Vector2.Scale(e.desplacament, mida);
            float minim = Mathf.Min(e.angleMinim, e.angleMaxim), maxim = Mathf.Max(e.angleMinim, e.angleMaxim);
            float angle = Random.Range(minim, maxim) * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            Vector2 naixement = centre + new Vector2(dir.x * mida.x * e.sortida.x, dir.y * mida.y * e.sortida.y);
            // Cap que neixi per sota del límit.
            if (naixement.y < limitDeBaix * capa.rect.height) return;

            Particula p = Agafar(capa);
            p.emissor = e;
            p.img.sprite = sprite;
            p.rt.anchoredPosition = naixement;
            p.rt.localRotation = Quaternion.identity;
            p.velocitat = dir * Random.Range(e.velocitat.x, e.velocitat.y);
            p.vida = Mathf.Max(0.05f, Random.Range(e.vida.x, e.vida.y));
            p.mida = Random.Range(e.mida.x, e.mida.y);
            p.gir = Random.Range(e.gir.x, e.gir.y);
            p.edat = 0f;
            p.rt.sizeDelta = new Vector2(p.mida, p.mida);
            Color c = e.color;
            c.a = 0f;
            p.img.color = c;
        }

        private Particula Agafar(RectTransform capa)
        {
            Particula p;
            if (_lliures.Count > 0) p = _lliures.Pop();
            else
            {
                var go = new GameObject("Particula", typeof(RectTransform), typeof(Image));
                p = new Particula { rt = (RectTransform)go.transform, img = go.GetComponent<Image>() };
                p.img.raycastTarget = false;
            }
            p.rt.SetParent(capa, false);
            p.rt.anchorMin = p.rt.anchorMax = new Vector2(0.5f, 0.5f);
            p.rt.gameObject.SetActive(true);
            _vives.Add(p);
            return p;
        }

        private void Alliberar(int i)
        {
            Particula p = _vives[i];
            _vives.RemoveAt(i);
            p.rt.gameObject.SetActive(false);
            _lliures.Push(p);
        }
    }
}
