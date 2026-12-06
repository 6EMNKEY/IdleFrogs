using System;
using UnityEngine;
using UnityEngine.UI;

namespace IdleFrogs.UI
{
    // Tocar fora d'un panell el tanca. Darrere de l'arrel (un germà, no un
    // fill: si fos fill quedaria per sobre del fons del panell i el tancaria
    // en tocar-hi a dins) posa una capa transparent que tapa tota la pantalla
    // i que s'encén i s'apaga amb l'arrel.
    public class TocarForaTanca : MonoBehaviour
    {
        private GameObject _capa;

        public static void Afegir(GameObject arrel, Action tancar)
        {
            if (arrel == null || tancar == null || arrel.GetComponent<TocarForaTanca>() != null) return;
            Transform pare = arrel.transform.parent;
            if (pare == null) return;

            var go = new GameObject("TocarFora", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(pare, false);
            rt.SetSiblingIndex(arrel.transform.GetSiblingIndex());
            // Molt més gran que el pare: la pantalla sencera, sigui quina sigui.
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-10000f, -10000f);
            rt.offsetMax = new Vector2(10000f, 10000f);
            Image img = go.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            Button b = go.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => tancar());
            go.SetActive(arrel.activeSelf);

            arrel.AddComponent<TocarForaTanca>()._capa = go;
        }

        private void OnEnable() { if (_capa != null) _capa.SetActive(true); }
        private void OnDisable() { if (_capa != null) _capa.SetActive(false); }
        private void OnDestroy() { if (_capa != null) Destroy(_capa); }
    }
}
