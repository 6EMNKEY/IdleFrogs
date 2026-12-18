using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IdleFrogs.UI;
using static IdleFrogs.EditorTools.EinesDEscenes;

namespace IdleFrogs.EditorTools
{
    // L'escena de càrrega (Assets/Scenes/Carrega.unity), la primera del build:
    // fons, títol, barra, l'estat, els consells i el panell d'actualitzar. Tot
    // es pot retocar i posar-hi l'art després (els camps són a PantallaDeCarrega).
    public static class PreparadorDeLaCarrega
    {
        private const string Ruta = "Assets/Scenes/Carrega.unity";

        [MenuItem("IdleFrogs/Càrrega/Crear l'escena de càrrega")]
        public static void Crear()
        {
            if (!PotSubstituir(Ruta, "Càrrega")) return;

            Transform canvas = NovaEscena("CanvasCarrega", out Scene escena);
            canvas.GetComponent<Canvas>().sortingOrder = OrdresDeCanvas.Carrega;

            Caixa("Fons", canvas, 0f, 0f, 1f, 1f, Verd);
            Localitzat(Text("Titol", canvas, 0.2f, 0.6f, 0.8f, 0.82f, "Idle Frogs", 140, Color.white), "carrega.titol");

            // La barra: un fons i, a sobre, la part plena (Filled, d'esquerra a dreta).
            Image fonsBarra = Caixa("Barra", canvas, 0.25f, 0.3f, 0.75f, 0.35f, Vora);
            Image plena = Caixa("Plena", fonsBarra.transform, 0f, 0f, 1f, 1f, BotoVerd);
            var r = plena.rectTransform;
            r.offsetMin = new Vector2(6f, 6f);
            r.offsetMax = new Vector2(-6f, -6f);
            plena.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            plena.type = Image.Type.Filled;
            plena.fillMethod = Image.FillMethod.Horizontal;
            plena.fillOrigin = (int)Image.OriginHorizontal.Left;
            plena.fillAmount = 0f;
            TMP_Text percentatge = Text("Percentatge", fonsBarra.transform, 0f, 0f, 1f, 1f, "0%", 36, Color.white);

            TMP_Text estat = Text("Estat", canvas, 0.25f, 0.36f, 0.75f, 0.42f, "", 40, Color.white);
            TMP_Text consell = Text("Consell", canvas, 0.15f, 0.12f, 0.85f, 0.24f, "", 42, Color.white);
            TMP_Text versio = Text("Versio", canvas, 0.85f, 0.02f, 0.98f, 0.07f, "v", 28, Color.white, TextAlignmentOptions.Right);

            // Si el joc és massa vell: tapa la barra i porta a la botiga.
            Image actualitzar = Caixa("PanellDActualitzar", canvas, 0.5f, 0.5f, 0.5f, 0.5f, Pergami);
            actualitzar.rectTransform.sizeDelta = new Vector2(1000f, 560f);
            Localitzat(Text("Text", actualitzar.transform, 0.08f, 0.4f, 0.92f, 0.9f, "", 48, Vora), "carrega.actualitza");
            Button boto = Boto("BotoActualitzar", actualitzar.transform, 0.3f, 0.1f, 0.7f, 0.32f, BotoVerd, "Update", 46, "carrega.boto_actualitzar");
            actualitzar.gameObject.SetActive(false);

            var p = canvas.gameObject.AddComponent<PantallaDeCarrega>();
            Assignar(p, "barra", plena);
            Assignar(p, "textPercentatge", percentatge);
            Assignar(p, "textEstat", estat);
            Assignar(p, "textConsell", consell);
            Assignar(p, "panellDActualitzar", actualitzar.gameObject);
            Assignar(p, "botoActualitzar", boto);
            Assignar(p, "textVersio", versio);

            Desar(escena, Ruta);
            // La primera del build: el joc arrenca aquí.
            var escenes = EditorBuildSettings.scenes.ToList();
            int i = escenes.FindIndex(e => e.path == Ruta);
            EditorBuildSettingsScene aquesta = escenes[i];
            escenes.RemoveAt(i);
            aquesta.enabled = true;
            escenes.Insert(0, aquesta);
            EditorBuildSettings.scenes = escenes.ToArray();

            EditorUtility.DisplayDialog("Càrrega",
                "Escena creada a " + Ruta + " i posada la primera del build.\n\n" +
                "Per provar-la al Play, obre-la i dona-li al Play (si dones Play des de la MainScene, " +
                "el joc arrenca com abans, sense càrrega). L'art (fons, barra, logo) es canvia a l'escena.",
                "D'acord");
        }
    }
}
