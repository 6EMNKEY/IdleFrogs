using System.Collections.Generic;
using UnityEngine;

namespace IdleFrogs.Game
{
    // La forma exacta del que la decoració ha d'evitar: el contorn de les parts
    // opaques de cada dibuix (la "physics shape" que Unity treu del sprite), en
    // coordenades del món. Serveix per a coses de formes irregulars (les costes
    // dels països del mapa), on el rectangle del dibuix deixaria molt buit.
    // Funciona igual a l'editor que en joc: la mateixa llavor dona el mateix.
    public class FormesAEvitar
    {
        private readonly List<Vector2[]> _formes = new List<Vector2[]>();
        private readonly List<Rect> _limits = new List<Rect>();
        private static readonly List<Vector2> _punts = new List<Vector2>();

        public int Quantes => _formes.Count;
        public IReadOnlyList<Vector2[]> Formes => _formes;

        // Les formes del dibuix; false si no en té (llavors es fa servir el rectangle).
        public bool Afegir(SpriteRenderer sr)
        {
            if (sr == null || sr.sprite == null || sr.drawMode != SpriteDrawMode.Simple) return false;
            int n = sr.sprite.GetPhysicsShapeCount();
            if (n == 0) return false;
            Transform t = sr.transform;
            for (int k = 0; k < n; k++)
            {
                _punts.Clear();
                sr.sprite.GetPhysicsShape(k, _punts);
                if (_punts.Count < 3) continue;
                var mon = new Vector2[_punts.Count];
                for (int i = 0; i < _punts.Count; i++)
                {
                    Vector2 p = _punts[i];
                    if (sr.flipX) p.x = -p.x;
                    if (sr.flipY) p.y = -p.y;
                    mon[i] = t.TransformPoint(p);
                }
                Afegir(mon);
            }
            return true;
        }

        public void Afegir(Vector2[] mon)
        {
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            foreach (Vector2 p in mon)
            {
                if (p.x < xMin) xMin = p.x;
                if (p.y < yMin) yMin = p.y;
                if (p.x > xMax) xMax = p.x;
                if (p.y > yMax) yMax = p.y;
            }
            _formes.Add(mon);
            _limits.Add(Rect.MinMaxRect(xMin, yMin, xMax, yMax));
        }

        // Si el requadre (engreixat amb el marge) toca alguna forma.
        public bool Toca(Rect r, float marge)
        {
            if (marge > 0) r = new Rect(r.xMin - marge, r.yMin - marge, r.width + 2 * marge, r.height + 2 * marge);
            for (int i = 0; i < _formes.Count; i++)
                if (_limits[i].Overlaps(r) && TocaElPoligon(r, _formes[i])) return true;
            return false;
        }

        private static bool TocaElPoligon(Rect r, Vector2[] p)
        {
            // Un vèrtex del polígon dins del requadre (o tot el polígon a dins).
            foreach (Vector2 v in p)
                if (r.Contains(v)) return true;
            // Una cantonada del requadre dins del polígon (o tot el requadre a dins).
            if (Dins(new Vector2(r.xMin, r.yMin), p) || Dins(new Vector2(r.xMax, r.yMin), p) ||
                Dins(new Vector2(r.xMin, r.yMax), p) || Dins(new Vector2(r.xMax, r.yMax), p)) return true;
            // Un costat del polígon que travessa el requadre.
            var a = new Vector2(r.xMin, r.yMin);
            var b = new Vector2(r.xMax, r.yMin);
            var c = new Vector2(r.xMax, r.yMax);
            var d = new Vector2(r.xMin, r.yMax);
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (Creua(p[j], p[i], a, b) || Creua(p[j], p[i], b, c) || Creua(p[j], p[i], c, d) || Creua(p[j], p[i], d, a))
                    return true;
            return false;
        }

        // Punt dins d'un polígon (també còncau): quants costats travessa un raig cap a la dreta.
        private static bool Dins(Vector2 q, Vector2[] p)
        {
            bool dins = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                if ((p[i].y > q.y) != (p[j].y > q.y) &&
                    q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                    dins = !dins;
            }
            return dins;
        }

        private static bool Creua(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
        {
            float d1 = Gir(q1, q2, p1), d2 = Gir(q1, q2, p2), d3 = Gir(p1, p2, q1), d4 = Gir(p1, p2, q2);
            return ((d1 > 0) != (d2 > 0)) && ((d3 > 0) != (d4 > 0));
        }

        private static float Gir(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
