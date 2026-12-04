using System.Collections;
using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Un client d'una comanda al món. El mou el TaulellDeComandes per la
    // corba de la fila (Distancia → Objectiu). Quan és al seu lloc porta una
    // bombolla amb el rang i el primer que demana (i un punt verd si ja el
    // pots servir). Tocar-lo obre el ventall de la comanda.
    public class ClientDeComanda : MonoBehaviour, IEsPotTocar
    {
        private TaulellDeComandes _fila;
        private SpriteRenderer _cos, _bombolla, _icona, _llest;
        private TMP_Text _rang;
        private Collider2D _collider;
        private bool _marxant, _content, _esperant;
        private float _alcadaDelCap;

        public long Numero { get; private set; }
        public int Index { get; set; }               // el lloc de la comanda al gestor
        public float Distancia { get; set; }         // on és, al llarg de la corba
        public float Objectiu { get; set; }          // on va
        public bool HaMarxat => _marxant && !_esperant && Distancia <= 0.001f;
        public bool EsALaFila => !_marxant;
        public bool EsperaAlSeuLloc => !_marxant && Mathf.Abs(Distancia - Objectiu) < 0.001f;
        // On es posa el ventall: just per sobre del cap.
        public Vector3 Cap => transform.position + Vector3.up * _alcadaDelCap;

        public static ClientDeComanda Crear(TaulellDeComandes fila, long numero, Sprite dibuix, float mida)
        {
            var go = new GameObject($"Client {numero}");
            go.transform.SetParent(fila.transform, false);
            var c = go.AddComponent<ClientDeComanda>();
            c._fila = fila;
            c.Numero = numero;

            // El cos, amb els peus al punt de la corba.
            var cos = new GameObject("Cos");
            cos.transform.SetParent(go.transform, false);
            c._cos = cos.AddComponent<SpriteRenderer>();
            c._cos.sprite = dibuix != null ? dibuix : FormesDeMostra.Cercle;
            Bounds b = c._cos.sprite.bounds;
            float escala = mida > 0 && b.size.y > 0 ? mida / b.size.y : 1f;
            cos.transform.localScale = new Vector3(escala, escala, 1f);
            cos.transform.localPosition = new Vector3(0f, -b.min.y * escala, 0f);
            c._alcadaDelCap = b.size.y * escala;
            var box = cos.AddComponent<BoxCollider2D>();
            box.size = b.size;
            box.offset = b.center;
            c._collider = box;

            // La bombolla, sobre el cap.
            var bo = new GameObject("Bombolla");
            bo.transform.SetParent(go.transform, false);
            bo.transform.localPosition = new Vector3(0f, c._alcadaDelCap + 0.45f, 0f);
            c._bombolla = bo.AddComponent<SpriteRenderer>();
            c._bombolla.sprite = FormesDeMostra.Bombolla;

            var icona = new GameObject("Icona");
            icona.transform.SetParent(bo.transform, false);
            icona.transform.localPosition = new Vector3(0.22f, 0.18f, 0);
            c._icona = icona.AddComponent<SpriteRenderer>();

            var rang = new GameObject("Rang");
            rang.transform.SetParent(bo.transform, false);
            rang.transform.localPosition = new Vector3(-0.32f, 0.18f, 0);
            var t = rang.AddComponent<TextMeshPro>();
            t.fontSize = 5;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = new Vector2(0.8f, 0.8f);
            c._rang = t;

            var llest = new GameObject("Llest");
            llest.transform.SetParent(bo.transform, false);
            llest.transform.localPosition = new Vector3(0.62f, 0.55f, 0);
            llest.transform.localScale = Vector3.one * 0.35f;
            c._llest = llest.AddComponent<SpriteRenderer>();
            c._llest.sprite = FormesDeMostra.Cercle;
            c._llest.color = new Color(0.25f, 0.8f, 0.3f);

            c.Bombolla(false);
            return c;
        }

        // L'ordre de dibuix: el cos i, a sobre, la bombolla.
        public void PosarOrdre(int ordre)
        {
            _cos.sortingOrder = ordre;
            _bombolla.sortingOrder = ordre + 1;
            _icona.sortingOrder = ordre + 2;
            _rang.GetComponent<Renderer>().sortingOrder = ordre + 3;
            _llest.sortingOrder = ordre + 4;
        }

        public void Mostrar(ComandaGuardada c, bool potServir)
        {
            if (c == null || _marxant) return;
            _rang.text = IconesDeCuina.NomDelRang(c.rang);
            _rang.color = IconesDeCuina.ColorDelRang(c.rang);
            string primer = c.linies.Count > 0 ? c.linies[0].id : null;
            if (primer != null) IconesDeCuina.Posar(_icona, primer);
            float mida = _icona.sprite != null ? 0.45f / Mathf.Max(0.01f, _icona.sprite.bounds.size.y) : 1f;
            _icona.transform.localScale = new Vector3(mida, mida, 1f);
            _llest.enabled = potServir && _bombolla.enabled;
            _potServir = potServir;
        }
        private bool _potServir;

        // Un pas cap a l'objectiu (o cap a l'aparició, si marxa). Torna si hi és.
        public bool Caminar(float pas)
        {
            if (_esperant) return false;
            float desti = _marxant ? 0f : Objectiu;
            float abans = Distancia;
            Distancia = Mathf.MoveTowards(Distancia, desti, pas);
            Vector3 x0 = transform.position;
            transform.position = _fila.PuntALaDistancia(Distancia);
            float dx = transform.position.x - x0.x;
            if (Mathf.Abs(dx) > 1e-4f)
                _cos.flipX = _fila.ElDibuixMiraALaDreta ? dx < 0f : dx > 0f;
            bool hiEs = Mathf.Abs(Distancia - desti) < 0.001f;
            // La bombolla, només quiet al seu lloc.
            Bombolla(hiEs && !_marxant);
            return hiEs && Mathf.Approximately(abans, Distancia);
        }

        private void Bombolla(bool visible)
        {
            if (_bombolla == null || _bombolla.enabled == visible) return;
            _bombolla.enabled = visible;
            _icona.enabled = visible;
            _rang.enabled = visible;
            _llest.enabled = visible && _potServir;
        }

        // Se'n va per on ha vingut. Content: abans, estrelletes i una estona quiet.
        public void Marxar(bool content)
        {
            if (_marxant) return;
            _marxant = true;
            _content = content;
            Bombolla(false);
            if (_collider != null) _collider.enabled = false;
            if (content) StartCoroutine(Celebrar());
        }

        private IEnumerator Celebrar()
        {
            _esperant = true;
            Estrelletes();
            // Aquí, més endavant, l'animació de content.
            float espera = _fila != null ? _fila.SegonsDeContent : 0.8f;
            for (float t = 0f; t < espera; t += Time.deltaTime) yield return null;
            _esperant = false;
        }

        // Unes estrelles que surten del cap, giren i s'esvaeixen.
        private void Estrelletes()
        {
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Estrella");
                go.transform.position = Cap;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = FormesDeMostra.Estrella;
                sr.color = new Color(1f, 0.85f, 0.25f);
                sr.sortingOrder = _cos.sortingOrder + 20;
                float angle = (i / (float)n) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f + 0.6f, 0f);
                StartCoroutine(Volar(go.transform, sr, dir * Random.Range(1.4f, 2.2f)));
            }
        }

        private static IEnumerator Volar(Transform t, SpriteRenderer sr, Vector3 velocitat)
        {
            const float durada = 0.9f;
            float gir = Random.Range(-360f, 360f);
            for (float u = 0f; u < 1f; u += Time.deltaTime / durada)
            {
                if (t == null) yield break;
                t.position += velocitat * Time.deltaTime;
                velocitat *= 1f - 2.5f * Time.deltaTime;
                t.Rotate(0f, 0f, gir * Time.deltaTime);
                float mida = Mathf.Sin(Mathf.Min(1f, u * 3f) * Mathf.PI * 0.5f) * 0.35f;
                t.localScale = Vector3.one * mida;
                sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - u * u);
                yield return null;
            }
            if (t != null) Destroy(t.gameObject);
        }

        public void EnTocar()
        {
            if (_marxant) return;
            if (VentallDeComanda.Instancia != null) VentallDeComanda.Instancia.Obrir(this);
            else if (PanellDeComandes.Instancia != null) PanellDeComandes.Instancia.Obrir(Index);
        }

        public bool EsMeu(Collider2D c) => c != null && c == _collider;
    }
}
