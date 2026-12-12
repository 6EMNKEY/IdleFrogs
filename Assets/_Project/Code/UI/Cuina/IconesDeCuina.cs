using TMPro;
using UnityEngine;
using UnityEngine.UI;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Noms, icones i colors d'ingredients, plats i rangs per a la UI. Sense
    // icona, un quadrat del color de l'ingredient.
    public static class IconesDeCuina
    {
        private static CuinaConfigSO C => CuinaConfigSO.Actual;

        public static Sprite Sprite(string id) => C != null ? C.Icona(id) : null;
        public static string Nom(string id) => C != null ? C.Nom(id) : id;
        public static Color Color(string id) => C != null ? C.Color(id) : UnityEngine.Color.white;

        // La descripció curta de la bombolla d'informació (mantenir premut):
        // una mosca, quant tarda i on es caça; un plat, quant tarda i què porta.
        public static string Descripcio(string id)
        {
            if (C == null) return string.Empty;
            IngredientSO ing = C.Ingredient(id);
            if (ing != null)
            {
                string temps = FormatadorDeNombres.TempsCurt(ing.segonsDeCaca);
                return ing.territori > 0
                    ? Textos.F("objecte.mosca_territori", temps, ing.pantaMinim + 1, ing.territori + 1)
                    : Textos.F("objecte.mosca", temps, ing.pantaMinim + 1);
            }
            PlatSO plat = C.Plat(id);
            if (plat == null) return string.Empty;
            var parts = new System.Collections.Generic.List<string>();
            foreach (QuantitatDIngredient q in plat.ingredients)
                if (q?.ingredient != null) parts.Add($"{q.quantitat} {q.ingredient.NomVisible}");
            return Textos.F("objecte.plat", FormatadorDeNombres.TempsCurt(plat.segonsDeCuina), string.Join(" + ", parts));
        }

        public static void Posar(Image img, string id)
        {
            if (img == null) return;
            UnityEngine.Sprite s = Sprite(id);
            img.sprite = s;
            img.color = s != null ? UnityEngine.Color.white : Color(id);
            img.preserveAspect = true;
        }

        public static void Posar(SpriteRenderer sr, string id)
        {
            if (sr == null) return;
            UnityEngine.Sprite s = Sprite(id);
            sr.sprite = s != null ? s : FormesDeMostra.Cercle;
            sr.color = s != null ? UnityEngine.Color.white : Color(id);
        }

        public static string NomDelRang(int r) =>
            C != null && r >= 0 && r < C.rangs.Length ? C.rangs[r].nom : "?";

        public static Color ColorDelRang(int r) =>
            C != null && r >= 0 && r < C.rangs.Length ? C.rangs[r].color : UnityEngine.Color.gray;

        // El dibuix de la medalla del rang (null si encara no n'hi ha).
        public static UnityEngine.Sprite MedallaDelRang(int r) =>
            C != null && r >= 0 && r < C.rangs.Length ? C.rangs[r].medalla : null;

        // La insígnia d'un rang: la medalla si n'hi ha (sense la lletra a sobre); si
        // no, el dibuix per defecte del color del rang, amb la lletra.
        public static void PosarRang(Image insignia, TMP_Text lletra, int r, UnityEngine.Sprite perDefecte)
        {
            UnityEngine.Sprite medalla = MedallaDelRang(r);
            if (insignia != null)
            {
                insignia.sprite = medalla != null ? medalla : perDefecte;
                insignia.color = medalla != null ? UnityEngine.Color.white : ColorDelRang(r);
                if (medalla != null) insignia.preserveAspect = true;
            }
            if (lletra != null)
            {
                lletra.gameObject.SetActive(medalla == null);
                lletra.text = NomDelRang(r);
            }
        }

        public static string NomDelClient(long numero) => C != null ? C.NomDelClient(numero) : string.Empty;
    }

    // Dibuixos fets per codi per als objectes de mostra (sense imatges).
    public static class FormesDeMostra
    {
        private static Sprite _cercle, _bombolla, _bombollaDeLaDreta, _estrella, _quadrat, _barra;

        // Un quadrat blanc (per tenyir) i el mateix amb el pivot a l'esquerra (una barra que creix).
        public static Sprite Quadrat => _quadrat != null ? _quadrat : (_quadrat = Fer(8, 8, (x, y, w, h) => 1f, "Quadrat"));
        public static Sprite Barra => _barra != null ? _barra : (_barra = Fer(8, 8, (x, y, w, h) => 1f, "Barra", new Vector2(0f, 0.5f)));

        // Una estrella de cinc puntes (les estrelletes del client content).
        public static Sprite Estrella => _estrella != null ? _estrella : (_estrella = Fer(64, 64, (x, y, w, h) =>
        {
            float cx = (w - 1) / 2f, cy = (h - 1) / 2f;
            float dx = x - cx, dy = y - cy;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            // Radi de la vora en aquest angle: entre la punta i l'entrant.
            float a = Mathf.Atan2(dx, dy);
            float sector = Mathf.PI * 2f / 5f;
            float u = Mathf.Abs(Mathf.Repeat(a, sector) - sector / 2f) / (sector / 2f);
            float vora = Mathf.Lerp(cx * 0.42f, cx * 0.98f, u * u);
            return Mathf.Clamp01(vora - r + 0.5f);
        }, "Estrella"));

        public static Sprite Cercle => _cercle != null ? _cercle : (_cercle = Fer(64, 64, (x, y, w, h) =>
        {
            float c = (w - 1) / 2f, d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            return Mathf.Clamp01(c - d + 0.5f);
        }, "Cercle"));

        // Una bombolla de diàleg: un rectangle arrodonit amb la punta a baix.
        public static Sprite Bombolla => _bombolla != null ? _bombolla : (_bombolla = Fer(96, 80, (x, y, w, h) =>
        {
            const float r = 18f, peu = 16f;
            float yb = y - peu;
            if (yb >= 0)
            {
                float cx = Mathf.Clamp(x, r, w - 1 - r), cy = Mathf.Clamp(yb, r, h - peu - 1 - r);
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (yb - cy) * (yb - cy));
                return Mathf.Clamp01(r - d + 0.5f);
            }
            // La punta: un triangle al mig.
            float mig = w / 2f, ample = (y / peu) * 14f;
            return Mathf.Abs(x - mig) <= ample ? 1f : 0f;
        }, "Bombolla"));

        // La mateixa amb la punta a l'esquerra: la que va a la dreta d'una
        // cosa i l'assenyala (la de la cistella). El pivot, al mig del cos.
        private const int PuntaEsquerra = 18;
        public static Sprite BombollaDeLaDreta => _bombollaDeLaDreta != null ? _bombollaDeLaDreta : (_bombollaDeLaDreta = Fer(96 + PuntaEsquerra, 88, (x, y, w, h) =>
        {
            const float r = 20f;
            float xb = x - PuntaEsquerra;
            if (xb >= 0)
            {
                float cx = Mathf.Clamp(xb, r, w - PuntaEsquerra - 1 - r), cy = Mathf.Clamp(y, r, h - 1 - r);
                float d = Mathf.Sqrt((xb - cx) * (xb - cx) + (y - cy) * (y - cy));
                return Mathf.Clamp01(r - d + 0.5f);
            }
            // La punta: un triangle a l'altura del mig.
            float mig = h / 2f, ample = (x / (float)PuntaEsquerra) * 15f;
            return Mathf.Abs(y - mig) <= ample ? 1f : 0f;
        }, "BombollaDeLaDreta", new Vector2((PuntaEsquerra + 48f) / (96f + PuntaEsquerra), 0.5f)));

        // L'amplada de la punta, en unitats del sprite (64 px per unitat).
        public static float PuntaDeLaBombollaDeLaDreta => PuntaEsquerra / 64f;

        private static Sprite Fer(int w, int h, System.Func<int, int, int, int, float> alfa, string nom, Vector2? pivot = null)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(alfa(x, y, w, h) * 255));
            t.SetPixels32(px);
            t.Apply();
            Sprite s = UnityEngine.Sprite.Create(t, new Rect(0, 0, w, h), pivot ?? new Vector2(0.5f, 0.5f), 64);
            s.name = nom;
            return s;
        }
    }
}
