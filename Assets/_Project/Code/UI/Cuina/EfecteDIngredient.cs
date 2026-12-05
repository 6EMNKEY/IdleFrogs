using System.Collections;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Quan una granota caça un ingredient, la seva icona surt de la granota,
    // puja i s'esvaeix. Si l'inventari és ple, surt grisa (s'ha perdut).
    // Quan es recullen les bombolles d'un pantà, les icones volen fins al botó
    // de l'inventari. Va en un objecte qualsevol de l'escena del país.
    public class EfecteDIngredient : MonoBehaviour
    {
        [SerializeField] private float mida = 0.5f;
        [SerializeField] private float alcada = 1f;
        [SerializeField] private float durada = 0.9f;
        [SerializeField] private int ordreDeDibuix = 60;

        private void Start()
        {
            if (GestorDeLaCuina.Instancia != null)
            {
                GestorDeLaCuina.Instancia.EnIngredientCacat += Mostrar;
                GestorDeLaCuina.Instancia.EnRecollir += Volar;
            }
        }

        private void OnDestroy()
        {
            if (GestorDeLaCuina.Instancia != null)
            {
                GestorDeLaCuina.Instancia.EnIngredientCacat -= Mostrar;
                GestorDeLaCuina.Instancia.EnRecollir -= Volar;
            }
        }

        // Les recollides: d'una en una, cap al botó de l'inventari (o cap amunt si no n'hi ha).
        private void Volar(int panta, System.Collections.Generic.List<string> ids, Vector3 on)
        {
            Vector3 desti = on + Vector3.up * 4f;
            Camera cam = Camera.main;
            BotoDInventari boto = FindFirstObjectByType<BotoDInventari>();
            if (cam != null && boto != null)
            {
                Vector3 pantalla = RectTransformUtility.WorldToScreenPoint(null, boto.transform.position);
                desti = cam.ScreenToWorldPoint(new Vector3(pantalla.x, pantalla.y, -cam.transform.position.z));
            }
            for (int i = 0; i < ids.Count; i++)
            {
                var go = new GameObject("Recollit");
                go.transform.position = on;
                var sr = go.AddComponent<SpriteRenderer>();
                IconesDeCuina.Posar(sr, ids[i]);
                sr.sortingOrder = ordreDeDibuix;
                float h = sr.sprite != null ? sr.sprite.bounds.size.y : 1f;
                go.transform.localScale = Vector3.one * (mida / Mathf.Max(0.01f, h));
                StartCoroutine(Anar(go, desti, i * 0.08f));
            }
        }

        private IEnumerator Anar(GameObject go, Vector3 desti, float retard)
        {
            for (float t = 0f; t < retard; t += Time.deltaTime) yield return null;
            Vector3 inici = go.transform.position;
            Vector3 escala = go.transform.localScale;
            const float durada = 0.6f;
            for (float t = 0f; t < durada; t += Time.deltaTime)
            {
                if (go == null) yield break;
                float u = t / durada;
                float e = u * u;
                // Un arc: puja una mica abans d'anar-hi.
                go.transform.position = Vector3.Lerp(inici, desti, e) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.8f;
                go.transform.localScale = escala * Mathf.Lerp(1f, 0.6f, e);
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        private void Mostrar(string id, Vector3 on, bool hiCap)
        {
            var go = new GameObject("Ingredient");
            go.transform.position = on + Vector3.up * 0.3f;
            var sr = go.AddComponent<SpriteRenderer>();
            IconesDeCuina.Posar(sr, id);
            sr.sortingOrder = ordreDeDibuix;
            if (!hiCap) sr.color = new Color(0.5f, 0.5f, 0.5f, 1f);
            float h = sr.sprite != null ? sr.sprite.bounds.size.y : 1f;
            go.transform.localScale = Vector3.one * (mida / Mathf.Max(0.01f, h));
            StartCoroutine(Pujar(go, sr));
        }

        private IEnumerator Pujar(GameObject go, SpriteRenderer sr)
        {
            Vector3 inici = go.transform.position;
            Color c = sr.color;
            for (float t = 0; t < durada; t += Time.deltaTime)
            {
                if (go == null) yield break;
                float u = t / durada;
                go.transform.position = inici + Vector3.up * alcada * u;
                sr.color = new Color(c.r, c.g, c.b, 1f - u * u);
                yield return null;
            }
            if (go != null) Destroy(go);
        }
    }
}
