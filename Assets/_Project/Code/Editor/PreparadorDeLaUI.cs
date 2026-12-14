using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IdleFrogs.UI;

namespace IdleFrogs.EditorTools
{
    // La UI, a punt per a qualsevol pantalla apaïsada (iPad 4:3, 16:9, iPhone
    // 19,5:9...): Disseny/GUIA_UI.md. A totes les escenes d'Assets/Scenes i a
    // Resources/UIGlobal:
    //  · Zona segura: els canvas del HUD (CanvasHUD) porten un fill ZonaSegura
    //    amb tot a dins (a l'iPhone, lluny de la muntanya i les cantonades).
    //  · HUD a les vores: cada cosa del HUD s'ancora a la cantonada o la vora
    //    més propera (abans n'hi havia d'ancorades al centre amb desplaçaments
    //    a mà: a l'iPad sortien de la pantalla).
    //  · Panells de mida fixa: cada Caixa (o Panell) deixa d'estirar-se amb la
    //    pantalla i fa una mida fixa que hi cap a l'iPad (com a molt 1380×1020);
    //    si el fons tenia "Preserve Aspect", la caixa fa la mida del dibuix (els
    //    fills, ancorats a la caixa, ja hi coincideixen).
    // A 1920×1080 tot es veu igual que abans (llevat dels panells massa grans,
    // que s'encongeixen). El que ja està fet es deixa.
    public static class PreparadorDeLaUI
    {
        private static Vector2 Ref => MidesDeLaUI.Referencia;
        private const string NomDeLaZonaSegura = "ZonaSegura";
        private static readonly string[] NomsDeCaixa = { "Caixa", "Panell" };

        [MenuItem("IdleFrogs/UI/2. Preparar per a tots els mòbils (zona segura, HUD a les vores, panells fixos)")]
        public static void Preparar()
        {
            if (!EditorUtility.DisplayDialog("UI per a tots els mòbils",
                    "Es canviaran i es desaran totes les escenes d'Assets/Scenes i Resources/UIGlobal. " +
                    "Passa abans 'Igualar tots els canvas'. Has fet un commit abans?", "Endavant", "Cancel·lar"))
                return;
            var informe = new List<string>();
            PerTot((arrels, nom) => PrepararArrels(arrels, nom, informe), desar: true);
            Mostrar("UI per a tots els mòbils", informe, "Ja estava tot a punt.");
        }

        [MenuItem("IdleFrogs/UI/3. Revisar l'ancoratge (només mira)")]
        public static void Revisar()
        {
            var informe = new List<string>();
            PerTot((arrels, nom) => { RevisarArrels(arrels, nom, informe); return false; }, desar: false);
            Mostrar("Revisar l'ancoratge", informe, "Tot bé: res ancorat al centre lluny, cap panell massa gran ni amb Preserve Aspect.");
        }

        [MenuItem("IdleFrogs/UI/6. Ordenar la jerarquia (carpetes i ordre de dibuix)")]
        public static void Ordenar()
        {
            if (!EditorUtility.DisplayDialog("Ordenar la jerarquia",
                    "Cada canvas anirà a la seva carpeta (UI/HUD, Panells, Guies, Popups, Avisos, Efectes; a UIGlobal, " +
                    "carpetes a l'arrel) amb el seu ordre de dibuix (OrdresDeCanvas). Es desaran les escenes i " +
                    "UIGlobal. Has fet un commit abans?", "Endavant", "Cancel·lar"))
                return;
            var informe = new List<string>();
            PerTot((arrels, nom) => OrdenarArrels(arrels, nom, informe), desar: true);
            Mostrar("Ordenar la jerarquia", informe, "Ja estava tot ordenat.");
        }

        private static bool OrdenarArrels(GameObject[] arrels, string escena, List<string> informe)
        {
            bool esUIGlobal = escena == "UIGlobal";
            bool canvi = false;
            Transform contenidor = null;
            var paresVells = new HashSet<Transform>();
            foreach (Canvas canvas in CanvasDePantalla(arrels).ToList())
            {
                if (!OrdresDeCanvas.Lloc(canvas.name, out int ordre, out string carpeta))
                {
                    informe.Add($"{escena}/{canvas.name}: no és a la llista d'OrdresDeCanvas (es deixa)");
                    continue;
                }
                if (canvas.sortingOrder != ordre)
                {
                    informe.Add($"{escena}/{canvas.name}: ordre {canvas.sortingOrder} → {ordre}");
                    canvas.sortingOrder = ordre;
                    EditorUtility.SetDirty(canvas);
                    canvi = true;
                }
                if (contenidor == null) contenidor = esUIGlobal ? arrels[0].transform : ContenidorUI(ref canvi);
                Transform desti = Carpeta(contenidor, carpeta);
                if (canvas.transform.parent == desti) continue;
                if (canvas.transform.parent != null) paresVells.Add(canvas.transform.parent);
                canvas.transform.SetParent(desti, true);
                informe.Add($"{escena}/{canvas.name}: → {(esUIGlobal ? "" : "UI/")}{carpeta}");
                canvi = true;
            }
            if (contenidor == null) return canvi;

            // Les carpetes, en l'ordre de dibuix; fora les buides.
            int i = 0;
            foreach (string nom in OrdresDeCanvas.Carpetes)
            {
                Transform c = contenidor.Find(nom);
                if (c == null) continue;
                if (c.childCount == 0) { Object.DestroyImmediate(c.gameObject); continue; }
                c.SetSiblingIndex(i++);
            }
            // Les carpetes d'abans que han quedat buides (p. ex. UICANVAS).
            foreach (Transform vell in paresVells)
                if (vell != null && vell != contenidor && vell.childCount == 0 && vell.GetComponents<Component>().Length == 1)
                {
                    informe.Add($"{escena}/{vell.name}: carpeta buida, esborrada");
                    Object.DestroyImmediate(vell.gameObject);
                }
            return canvi;
        }

        // L'objecte "UI" de l'arrel de l'escena (es crea si no hi és).
        private static Transform ContenidorUI(ref bool canvi)
        {
            foreach (GameObject g in SceneManager.GetActiveScene().GetRootGameObjects())
                if (g.name == "UI" && g.GetComponent<Canvas>() == null) return g.transform;
            canvi = true;
            return new GameObject("UI").transform;
        }

        private static Transform Carpeta(Transform contenidor, string nom)
        {
            Transform c = contenidor.Find(nom);
            if (c != null) return c;
            c = new GameObject(nom).transform;
            c.SetParent(contenidor, false);
            return c;
        }

        // ---------------------------------------------------------------
        // Escenes i UIGlobal
        // ---------------------------------------------------------------

        internal static void PerTot(System.Func<GameObject[], string, bool> fer, bool desar)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string oberta = SceneManager.GetActiveScene().path;
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
                if (fer(escena.GetRootGameObjects(), escena.name) && desar) EditorSceneManager.SaveScene(escena);
            }
            const string uiGlobal = "Assets/_Project/Resources/UIGlobal.prefab";
            if (System.IO.File.Exists(uiGlobal))
            {
                GameObject contingut = PrefabUtility.LoadPrefabContents(uiGlobal);
                try
                {
                    if (fer(new[] { contingut }, "UIGlobal") && desar) PrefabUtility.SaveAsPrefabAsset(contingut, uiGlobal);
                }
                finally { PrefabUtility.UnloadPrefabContents(contingut); }
            }
            if (!string.IsNullOrEmpty(oberta)) EditorSceneManager.OpenScene(oberta, OpenSceneMode.Single);
        }

        internal static void Mostrar(string titol, List<string> informe, string siBuit)
        {
            string text = informe.Count > 0 ? string.Join("\n", informe) : siBuit;
            Debug.Log($"{titol}:\n{text}");
            EditorUtility.DisplayDialog(titol, text.Length > 2500 ? text.Substring(0, 2500) + "\n… (la resta, a la consola)" : text, "D'acord");
        }

        private static IEnumerable<Canvas> CanvasDePantalla(GameObject[] arrels) =>
            arrels.SelectMany(a => a.GetComponentsInChildren<Canvas>(true))
                  .Where(c => c.renderMode != RenderMode.WorldSpace && EsArrel(c.transform));

        private static bool EsArrel(Transform t) => t.parent == null || t.parent.GetComponentInParent<Canvas>(true) == null;

        // ---------------------------------------------------------------
        // Preparar
        // ---------------------------------------------------------------

        private static bool PrepararArrels(GameObject[] arrels, string escena, List<string> informe)
        {
            bool canvi = false;
            foreach (Canvas canvas in CanvasDePantalla(arrels).ToList())
            {
                if (canvas.name == "CanvasHUD")
                {
                    RectTransform zona = ZonaSegura(canvas, escena, informe, ref canvi);
                    foreach (RectTransform fill in zona.Cast<Transform>().OfType<RectTransform>().ToList())
                        canvi |= AncorarALaVora(fill, $"{escena}/{canvas.name}", informe);
                }
                foreach (RectTransform caixa in Caixes(canvas))
                    canvi |= MidaFixa(caixa, $"{escena}/{canvas.name}", informe);
            }
            return canvi;
        }

        private static RectTransform ZonaSegura(Canvas canvas, string escena, List<string> informe, ref bool canvi)
        {
            var existent = canvas.transform.Find(NomDeLaZonaSegura) as RectTransform;
            if (existent != null) return existent;
            var go = new GameObject(NomDeLaZonaSegura, typeof(RectTransform));
            var zona = (RectTransform)go.transform;
            zona.SetParent(canvas.transform, false);
            zona.anchorMin = Vector2.zero;
            zona.anchorMax = Vector2.one;
            zona.offsetMin = zona.offsetMax = Vector2.zero;
            go.AddComponent<ZonaSegura>();
            // Tot el que hi havia, a dins (fa la mateixa mida: no es mou res).
            foreach (Transform t in canvas.transform.Cast<Transform>().Where(t => t != zona).ToList())
                t.SetParent(zona, false);
            zona.SetAsFirstSibling();
            canvi = true;
            informe.Add($"{escena}/{canvas.name}: zona segura");
            return zona;
        }

        // A la cantonada o vora més propera (per terços de la pantalla), sense moure'l a 16:9.
        private static bool AncorarALaVora(RectTransform r, string on, List<string> informe)
        {
            if (r.anchorMin != r.anchorMax) return false;   // els que s'estiren, ja segueixen la pantalla
            Vector2 centre = Centre(r, Ref);
            var ancora = new Vector2(Terç(centre.x / Ref.x), Terç(centre.y / Ref.y));
            if (r.anchorMin == ancora) return false;
            Vector2 punt = Vector2.Scale(r.anchorMin, Ref) + r.anchoredPosition;   // on és el pivot
            r.anchorMin = r.anchorMax = ancora;
            r.anchoredPosition = punt - Vector2.Scale(ancora, Ref);
            EditorUtility.SetDirty(r);
            informe.Add($"{on}/{r.name}: ancorat a {NomDeLaVora(ancora)}");
            return true;
        }

        private static float Terç(float f) => f < 1f / 3f ? 0f : f > 2f / 3f ? 1f : 0.5f;

        private static string NomDeLaVora(Vector2 a) =>
            (a.y == 1f ? "dalt" : a.y == 0f ? "baix" : "mig") + (a.x == 0f ? " a l'esquerra" : a.x == 1f ? " a la dreta" : " al centre");

        private static IEnumerable<RectTransform> Caixes(Canvas canvas) =>
            canvas.GetComponentsInChildren<RectTransform>(true)
                  .Where(r => NomsDeCaixa.Contains(r.name) && r.GetComponent<Image>() != null);

        // Mida fixa: la d'ara a 1920×1080 (o la del dibuix, si en conservava la
        // proporció), com a molt PanellMaxim. Centrada, o a la vora si hi era.
        private static bool MidaFixa(RectTransform caixa, string on, List<string> informe)
        {
            Image fons = caixa.GetComponent<Image>();
            bool estirada = caixa.anchorMin != caixa.anchorMax;
            bool proporcio = fons.preserveAspect && fons.sprite != null;
            if (!estirada && !proporcio) return false;

            Vector2 pare = Mida(caixa.parent as RectTransform);
            Vector2 mida = Vector2.Scale(caixa.anchorMax - caixa.anchorMin, pare) + caixa.sizeDelta;
            Vector2 centre = Centre(caixa, pare);
            Vector2 visible = mida;
            if (proporcio)
            {
                float a = fons.sprite.rect.width / fons.sprite.rect.height;
                visible = mida.x / mida.y > a ? new Vector2(mida.y * a, mida.y) : new Vector2(mida.x, mida.x / a);
            }
            float k = Mathf.Min(1f, MidesDeLaUI.PanellMaxim.x / visible.x, MidesDeLaUI.PanellMaxim.y / visible.y);
            Vector2 nova = visible * k;

            // Centrada; si era clarament a un costat (el prestigi, a la dreta), ancorada a aquell costat.
            float desplacament = centre.x - pare.x / 2f;
            float ax = Mathf.Abs(desplacament) > pare.x * 0.15f ? (desplacament > 0 ? 1f : 0f) : 0.5f;
            var ancora = new Vector2(ax, 0.5f);
            caixa.anchorMin = caixa.anchorMax = ancora;
            caixa.pivot = new Vector2(0.5f, 0.5f);
            caixa.sizeDelta = nova;
            caixa.anchoredPosition = centre - Vector2.Scale(ancora, pare);
            if (proporcio) fons.preserveAspect = false;
            EditorUtility.SetDirty(caixa);
            EditorUtility.SetDirty(fons);
            informe.Add($"{on}/{caixa.parent.name}/{caixa.name}: {mida.x:0}×{mida.y:0} → {nova.x:0}×{nova.y:0}" +
                        (proporcio ? " (la mida del dibuix)" : "") + (k < 0.999f ? $" (×{k:0.##}, hi ha de cabre a l'iPad)" : "") +
                        (ax != 0.5f ? $" (ancorada a la {(ax > 0.5f ? "dreta" : "esquerra")})" : ""));
            return true;
        }

        // ---------------------------------------------------------------
        // Revisar
        // ---------------------------------------------------------------

        private static void RevisarArrels(GameObject[] arrels, string escena, List<string> informe)
        {
            foreach (Canvas canvas in CanvasDePantalla(arrels))
            {
                var s = canvas.GetComponent<CanvasScaler>();
                if (s != null && (!Mathf.Approximately(s.matchWidthOrHeight, MidesDeLaUI.Match) || s.referenceResolution != Ref))
                    informe.Add($"{escena}/{canvas.name}: l'escalat no segueix l'alçada (passa 'Igualar tots els canvas')");
                if (canvas.name == "CanvasHUD" && canvas.transform.Find(NomDeLaZonaSegura) == null)
                    informe.Add($"{escena}/{canvas.name}: sense zona segura");
                foreach (RectTransform r in canvas.GetComponentsInChildren<RectTransform>(true))
                {
                    if (r == canvas.transform || r.anchorMin != r.anchorMax) continue;
                    var pare = r.parent as RectTransform;
                    bool alCanvas = pare != null && (pare == canvas.transform || pare.name == NomDeLaZonaSegura);
                    if (alCanvas && Mathf.Abs(r.anchorMin.x - 0.5f) < 0.01f && Mathf.Abs(r.anchoredPosition.x) > 600f)
                        informe.Add($"{escena}/{canvas.name}/{r.name}: ancorat al centre a {r.anchoredPosition.x:0} (a l'iPad, fora de la pantalla)");
                }
                foreach (RectTransform caixa in Caixes(canvas))
                {
                    Image fons = caixa.GetComponent<Image>();
                    Vector2 mida = Vector2.Scale(caixa.anchorMax - caixa.anchorMin, Mida(caixa.parent as RectTransform)) + caixa.sizeDelta;
                    if (caixa.anchorMin != caixa.anchorMax) informe.Add($"{escena}/{caixa.parent.name}/{caixa.name}: s'estira amb la pantalla");
                    else if (mida.x > MidesDeLaUI.PanellMaxim.x + 1f || mida.y > MidesDeLaUI.PanellMaxim.y + 1f)
                        informe.Add($"{escena}/{caixa.parent.name}/{caixa.name}: {mida.x:0}×{mida.y:0}, massa gran per a l'iPad");
                    if (fons.preserveAspect && caixa.childCount > 0)
                        informe.Add($"{escena}/{caixa.parent.name}/{caixa.name}: Preserve Aspect amb fills (no hi coincidiran)");
                }
            }
        }

        // ---------------------------------------------------------------
        // Mides a 1920×1080 (sense dependre de la mida de la Game view)
        // ---------------------------------------------------------------

        private static Vector2 Mida(RectTransform r)
        {
            if (r == null) return Ref;
            Canvas c = r.GetComponent<Canvas>();
            if (c != null && EsArrel(r)) return Ref;
            Vector2 pare = Mida(r.parent as RectTransform);
            return Vector2.Scale(r.anchorMax - r.anchorMin, pare) + r.sizeDelta;
        }

        // El centre, des de la cantonada de baix a l'esquerra del pare.
        private static Vector2 Centre(RectTransform r, Vector2 pare)
        {
            Vector2 aMin = Vector2.Scale(r.anchorMin, pare), aMax = Vector2.Scale(r.anchorMax, pare);
            Vector2 mida = aMax - aMin + r.sizeDelta;
            Vector2 pivot = aMin + Vector2.Scale(aMax - aMin, r.pivot) + r.anchoredPosition;
            return pivot - Vector2.Scale(mida, r.pivot) + mida * 0.5f;
        }
    }
}
