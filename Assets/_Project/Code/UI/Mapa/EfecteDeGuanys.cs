using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace IdleFrogs.UI
{
    // En recollir una BombollaDeGuanys: unes monedes salten cap amunt i cauen
    // esvaint-se, i el número puja i s'esvaeix. És un objecte a part (la
    // bombolla s'amaga en recollir) que s'esborra sol en acabar.
    public class EfecteDeGuanys : MonoBehaviour
    {
        private class Moneda
        {
            public Transform t;
            public SpriteRenderer sr;
            public Vector3 velocitat;
            public float gir;
        }

        private readonly List<Moneda> _monedes = new List<Moneda>();
        private float _gravetat, _segonsDeLesMonedes, _pujada, _segonsDelText, _temps;
        private TMP_Text _text;
        private Vector3 _iniciDelText;

        public static void Crear(Vector3 on, Sprite moneda, float mida, int ordre, int quantes, float alcada,
                                 float segons, TMP_Text plantilla, string text, float pujada, float segonsDelText)
        {
            var go = new GameObject("EfecteDeGuanys");
            go.transform.position = on;
            var e = go.AddComponent<EfecteDeGuanys>();
            e._segonsDeLesMonedes = segons;
            e._pujada = pujada;
            e._segonsDelText = segonsDelText;
            // Arriben a 'alcada' a mig camí i tornen a baix en acabar.
            e._gravetat = 8f * alcada / (segons * segons);

            if (moneda != null)
            {
                float midaDelDibuix = Mathf.Max(moneda.bounds.size.x, moneda.bounds.size.y);
                for (int i = 0; i < quantes; i++)
                {
                    var m = new GameObject("Moneda");
                    m.transform.SetParent(go.transform, false);
                    m.transform.localScale = Vector3.one * (mida / Mathf.Max(0.01f, midaDelDibuix));
                    var sr = m.AddComponent<SpriteRenderer>();
                    sr.sprite = moneda;
                    sr.sortingOrder = ordre;
                    e._monedes.Add(new Moneda
                    {
                        t = m.transform,
                        sr = sr,
                        velocitat = new Vector3(Random.Range(-1f, 1f) * alcada * 1.5f / segons,
                                                4f * alcada / segons * Random.Range(0.75f, 1.1f), 0f),
                        gir = Random.Range(-360f, 360f),
                    });
                }
            }

            if (plantilla != null)
            {
                // Una còpia al lloc de la plantilla (amb la seva mida al món).
                TMP_Text t = Instantiate(plantilla, plantilla.transform.parent);
                t.transform.SetParent(go.transform, true);
                t.gameObject.SetActive(true);
                t.text = text;
                if (t is TextMeshPro mon) mon.sortingOrder = ordre + 1;
                e._text = t;
                e._iniciDelText = t.transform.position;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _temps += dt;

            float alfaMonedes = 1f - Mathf.InverseLerp(_segonsDeLesMonedes * 0.6f, _segonsDeLesMonedes, _temps);
            foreach (Moneda m in _monedes)
            {
                m.velocitat.y -= _gravetat * dt;
                m.t.position += m.velocitat * dt;
                m.t.Rotate(0f, 0f, m.gir * dt);
                Color c = m.sr.color;
                c.a = alfaMonedes;
                m.sr.color = c;
            }

            if (_text != null)
            {
                float p = Mathf.Clamp01(_temps / _segonsDelText);
                // Puja de pressa i frena; a la segona meitat s'esvaeix.
                _text.transform.position = _iniciDelText + Vector3.up * (_pujada * (1f - (1f - p) * (1f - p)));
                _text.alpha = 1f - Mathf.InverseLerp(0.5f, 1f, p);
            }

            if (_temps >= Mathf.Max(_segonsDeLesMonedes, _segonsDelText)) Destroy(gameObject);
        }
    }
}
