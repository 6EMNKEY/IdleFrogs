using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // "toc" a l'analítica per a cada botó i casella de la UI, sense tocar-ne
    // cap: cada 2 segons busca els que hi ha (també els que es creen després,
    // com les files de les llistes) i els hi penja l'escolta un sol cop.
    // El nom del botó és el seu camí: CanvasCuina/PanellDeCuina/BotoTancar.
    public class RegistreDeTocs : MonoBehaviour
    {
        private readonly HashSet<Object> _escoltats = new HashSet<Object>();
        private float _properaCerca;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Crear()
        {
            // Es crea sempre: comença a escoltar quan l'analítica és activa (avís acceptat).
            ConfiguracioDelServidor c = ConfiguracioDelServidor.Actual;
            if (c == null || !c.EstaConfigurat) return;
            var go = new GameObject("RegistreDeTocs");
            DontDestroyOnLoad(go);
            go.AddComponent<RegistreDeTocs>();
        }

        private void Update()
        {
            if (Time.unscaledTime < _properaCerca || !Analitica.Activa) return;
            _properaCerca = Time.unscaledTime + 2f;
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b == null || !_escoltats.Add(b)) continue;
                Button boto = b;
                b.onClick.AddListener(() => Analitica.Registrar("toc", ("boto", Cami(boto.transform))));
            }
            foreach (Toggle t in FindObjectsByType<Toggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t == null || !_escoltats.Add(t)) continue;
                Toggle casella = t;
                t.onValueChanged.AddListener(v => Analitica.Registrar("toc", ("boto", Cami(casella.transform)), ("valor", v)));
            }
        }

        // Els noms des de l'arrel (sense "(Clone)"), com a molt 5 nivells des del botó.
        public static string Cami(Transform t)
        {
            var noms = new List<string>();
            for (Transform x = t; x != null && noms.Count < 5; x = x.parent) noms.Add(Net(x.name));
            noms.Reverse();
            var b = new StringBuilder();
            for (int i = 0; i < noms.Count; i++) { if (i > 0) b.Append('/'); b.Append(noms[i]); }
            return b.ToString();
        }

        private static string Net(string nom) => nom.Replace("(Clone)", "").Trim();
    }
}
