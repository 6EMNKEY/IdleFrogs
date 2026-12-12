using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // La il·lustració del panell de l'offline (la granota meditant amb la
    // moneda), animada. De darrere a davant:
    //   monedes que leviten (moneda.png) → partícules grans → granota →
    //   partícules petites → la moneda central
    // Les partícules de la granota surten del seu cos i s'escampen (es veuen pel
    // voltant del dibuix); les de la moneda surten del seu centre, per sobre del
    // cos de la granota i per sota de la moneda. Tot amb el temps real (també
    // amb el joc en pausa) i només mentre el panell és obert.
    public class IlustracioDeLOffline : MonoBehaviour
    {
        [Header("Capes (de darrere a davant)")]
        [SerializeField] private RectTransform monedesDeFons;
        [SerializeField] private RectTransform particulesDeLaGranota;
        [SerializeField] private RectTransform granota;
        [SerializeField] private RectTransform particulesDeLaMoneda;
        [SerializeField] private RectTransform moneda;

        [Header("Monedes que leviten (darrere de tot)")]
        [SerializeField] private Sprite spriteDeMoneda;
        [Min(0)] [SerializeField] private int quantesMonedes = 7;
        [Tooltip("Mida de les monedes, en unitats del Canvas (mínim i màxim)")]
        [SerializeField] private Vector2 midaDeLesMonedes = new Vector2(34f, 70f);
        [Tooltip("Quant pugen i baixen, en unitats del Canvas")]
        [Min(0f)] [SerializeField] private float botDeLesMonedes = 14f;
        [Tooltip("Velocitat del bot (mínima i màxima)")]
        [SerializeField] private Vector2 velocitatDelBot = new Vector2(0.9f, 1.7f);
        [Tooltip("Fins on poden anar, en fracció de la mida de la il·lustració des del centre")]
        [SerializeField] private Vector2 escampament = new Vector2(0.62f, 0.5f);
        [Tooltip("Canvia-la per una altra disposició de les monedes")]
        [SerializeField] private int llavor = 7;

        [Header("Partícules")]
        [SerializeField] private Sprite spriteDeParticula;
        [SerializeField] private Color colorDeLesParticules = new Color(1f, 0.86f, 0.35f, 1f);

        [Header("De darrere de la moneda (petites)")]
        [Min(0f)] [SerializeField] private float perSegonMoneda = 16f;
        [SerializeField] private Vector2 midaMoneda = new Vector2(7f, 15f);
        [SerializeField] private Vector2 velocitatMoneda = new Vector2(50f, 130f);
        [SerializeField] private Vector2 vidaMoneda = new Vector2(0.8f, 1.4f);

        [Header("De darrere de la granota (més grans)")]
        [Min(0f)] [SerializeField] private float perSegonGranota = 7f;
        [SerializeField] private Vector2 midaGranota = new Vector2(16f, 32f);
        [SerializeField] private Vector2 velocitatGranota = new Vector2(35f, 85f);
        [SerializeField] private Vector2 vidaGranota = new Vector2(1.5f, 2.6f);

        private class Particula
        {
            public RectTransform rt;
            public Image img;
            public Vector2 velocitat;
            public float vida, edat, mida;
        }

        private class MonedaQueLevita
        {
            public RectTransform rt;
            public Vector2 base_;
            public float fase, velocitat;
        }

        private readonly List<Particula> _vives = new List<Particula>();
        private readonly Stack<Particula> _lliures = new Stack<Particula>();
        private readonly List<MonedaQueLevita> _monedes = new List<MonedaQueLevita>();
        private float _deuteMoneda, _deuteGranota;

        private void OnEnable()
        {
            // Sense les partícules de la vegada anterior.
            for (int i = _vives.Count - 1; i >= 0; i--) Alliberar(i);
            _deuteMoneda = _deuteGranota = 0f;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float t = Time.unscaledTime;
            // Les monedes, quan la il·lustració ja té mida (el primer cop que s'obre).
            if (_monedes.Count == 0 && monedesDeFons != null && monedesDeFons.rect.width > 1f) CrearMonedes();

            foreach (MonedaQueLevita m in _monedes)
                m.rt.anchoredPosition = m.base_ + Vector2.up * (Mathf.Sin(t * m.velocitat + m.fase) * botDeLesMonedes);

            Emetre(ref _deuteMoneda, perSegonMoneda * dt, true);
            Emetre(ref _deuteGranota, perSegonGranota * dt, false);

            for (int i = _vives.Count - 1; i >= 0; i--)
            {
                Particula p = _vives[i];
                p.edat += dt;
                float f = p.edat / p.vida;
                if (f >= 1f) { Alliberar(i); continue; }
                p.rt.anchoredPosition += p.velocitat * dt;
                p.velocitat *= 1f - 0.6f * dt;
                // Apareix de pressa, s'esvaeix a poc a poc i es fa una mica més petita.
                float alfa = Mathf.Min(f / 0.15f, 1f) * (1f - Mathf.InverseLerp(0.45f, 1f, f));
                Color c = colorDeLesParticules;
                c.a *= alfa;
                p.img.color = c;
                float m = p.mida * Mathf.Lerp(1f, 0.6f, f);
                p.rt.sizeDelta = new Vector2(m, m);
            }
        }

        // ---------------------------------------------------------------
        // Monedes que leviten
        // ---------------------------------------------------------------

        private void CrearMonedes()
        {
            if (monedesDeFons == null || spriteDeMoneda == null) return;
            Rect zona = monedesDeFons.rect;
            var atzar = new System.Random(llavor);
            for (int i = 0; i < quantesMonedes; i++)
            {
                var go = new GameObject("Moneda", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(monedesDeFons, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                float mida = Mathf.Lerp(midaDeLesMonedes.x, midaDeLesMonedes.y, (float)atzar.NextDouble());
                rt.sizeDelta = new Vector2(mida, mida);
                // Repartides en angles al voltant del centre, perquè no s'amunteguin.
                float angle = (i + (float)atzar.NextDouble() * 0.6f) / Mathf.Max(1, quantesMonedes) * Mathf.PI * 2f;
                float radi = Mathf.Lerp(0.6f, 1f, (float)atzar.NextDouble());
                var pos = new Vector2(Mathf.Cos(angle) * zona.width * escampament.x, Mathf.Sin(angle) * zona.height * escampament.y) * radi;
                var img = go.GetComponent<Image>();
                img.sprite = spriteDeMoneda;
                img.preserveAspect = true;
                img.raycastTarget = false;
                _monedes.Add(new MonedaQueLevita
                {
                    rt = rt,
                    base_ = pos,
                    fase = (float)atzar.NextDouble() * Mathf.PI * 2f,
                    velocitat = Mathf.Lerp(velocitatDelBot.x, velocitatDelBot.y, (float)atzar.NextDouble()),
                });
            }
        }

        // ---------------------------------------------------------------
        // Partícules
        // ---------------------------------------------------------------

        private void Emetre(ref float deute, float quantes, bool deLaMoneda)
        {
            RectTransform capa = deLaMoneda ? particulesDeLaMoneda : particulesDeLaGranota;
            RectTransform font = deLaMoneda ? moneda : granota;
            if (capa == null || font == null || spriteDeParticula == null) return;
            deute += quantes;
            while (deute >= 1f)
            {
                deute -= 1f;
                Llancar(capa, font, deLaMoneda);
            }
        }

        private void Llancar(RectTransform capa, RectTransform font, bool deLaMoneda)
        {
            // El centre del que les fa sortir, en coordenades de la capa.
            Vector2 centre = capa.InverseTransformPoint(font.TransformPoint(font.rect.center));
            Vector2 mida = font.rect.size;
            float angle = Random.value * Mathf.PI * 2f;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

            Particula p = Agafar(capa);
            if (deLaMoneda)
            {
                // Des de dins de la moneda: surten per la vora.
                p.rt.anchoredPosition = centre + dir * (mida.x * 0.3f);
                p.velocitat = dir * Random.Range(velocitatMoneda.x, velocitatMoneda.y);
                p.vida = Random.Range(vidaMoneda.x, vidaMoneda.y);
                p.mida = Random.Range(midaMoneda.x, midaMoneda.y);
            }
            else
            {
                // Des del cos de la granota cap enfora (es veuen pel voltant del dibuix).
                p.rt.anchoredPosition = centre + new Vector2(dir.x * mida.x * 0.3f, dir.y * mida.y * 0.3f);
                p.velocitat = dir * Random.Range(velocitatGranota.x, velocitatGranota.y) + Vector2.up * 15f;
                p.vida = Random.Range(vidaGranota.x, vidaGranota.y);
                p.mida = Random.Range(midaGranota.x, midaGranota.y);
            }
            p.edat = 0f;
            p.rt.sizeDelta = new Vector2(p.mida, p.mida);
            p.img.color = new Color(colorDeLesParticules.r, colorDeLesParticules.g, colorDeLesParticules.b, 0f);
        }

        private Particula Agafar(RectTransform capa)
        {
            Particula p;
            if (_lliures.Count > 0) p = _lliures.Pop();
            else
            {
                var go = new GameObject("Particula", typeof(RectTransform), typeof(Image));
                p = new Particula { rt = (RectTransform)go.transform, img = go.GetComponent<Image>() };
                p.img.sprite = spriteDeParticula;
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
