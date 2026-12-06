using System.Collections.Generic;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // El que es veu de les caces d'un pantà: a sobre de cada granota que caça
    // una mosca, la barra del que li falta (tocar-la ofereix acabar-la); a
    // la dreta de la cistella, una bombolla per mosca caçada que espera (tocar-la
    // les recull totes cap al rebost). L'afegeix el VisorDeCaces a cada pantà.
    public class CacesDelPanta : MonoBehaviour
    {
        private const int Ordre = 70;
        private Panta _panta;
        private readonly List<Barra> _barres = new List<Barra>();
        private readonly List<Bombolla> _bombolles = new List<Bombolla>();

        private class Barra
        {
            public GameObject arrel;
            public SpriteRenderer fons, emplenat;
        }

        private class Bombolla
        {
            public GameObject arrel;
            public SpriteRenderer icona;
        }

        public void Inicialitzar(Panta panta) => _panta = panta;

        private void LateUpdate()
        {
            if (_panta == null) return;
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool actiu = g != null && g.Desbloquejada && _panta.EstaComprat;

            // Les barres, a sobre de les granotes que cacen i esperen al nenúfar.
            int n = _panta.NombreDeGranotes;
            while (_barres.Count < n) _barres.Add(NovaBarra(_barres.Count));
            for (int k = 0; k < _barres.Count; k++)
            {
                ControladorGranota gr = _panta.Granota(k);
                double p = actiu && gr != null && gr.gameObject.activeInHierarchy ? _panta.ProgresDeLaGranota(k) : -1;
                bool veure = p >= 0 && !_panta.TeBombolla(k) && gr.estatActual == EstatGranota.Idle;
                Barra b = _barres[k];
                if (b.arrel.activeSelf != veure) b.arrel.SetActive(veure);
                if (!veure) continue;
                b.arrel.transform.position = Damunt(gr) + Vector3.up * 0.25f;
                b.emplenat.transform.localScale = new Vector3((float)p, 1f, 1f);
            }

            // Les bombolles: una per granota amb mosca esperant, en fila a la dreta de la cistella.
            var ids = new List<string>();
            for (int k = 0; k < n && actiu; k++)
            {
                if (!_panta.TeBombolla(k)) continue;
                ControlDePanta c = g.Control(_panta.Index);
                ids.Add(ModelDeCuina.Pendent(c, k));
            }
            // La del prefab (Panta → Bombolla De Caca), si n'hi ha: la primera és
            // ella mateixa; les altres, còpies a la seva dreta.
            if (Plantilla() != null) { DelPrefab(ids); return; }
            while (_bombolles.Count < ids.Count) _bombolles.Add(NovaBombolla());
            // Sense la del prefab, les fetes per codi: a la dreta de la cistella, una al costat de l'altra cap a la dreta.
            Bounds? cistella = _panta.LimitsDeLaCapsa;
            Vector3 centre = cistella.HasValue ? cistella.Value.center : _panta.PosicioCapsa;
            float vora = cistella.HasValue ? cistella.Value.max.x : _panta.PosicioCapsa.x + 0.5f;
            Vector3 base_ = new Vector3(vora + SeparacioDeLaCistella + PuntaDeLaBombolla + AmpladaDelCos / 2f, centre.y, _panta.PosicioCapsa.z);
            for (int i = 0; i < _bombolles.Count; i++)
            {
                bool hi = i < ids.Count;
                if (_bombolles[i].arrel.activeSelf != hi) _bombolles[i].arrel.SetActive(hi);
                if (!hi) continue;
                float x = i * (AmpladaDelCos + PuntaDeLaBombolla + 0.1f);
                float bot = Mathf.Sin(Time.time * 3f + i) * 0.05f;
                _bombolles[i].arrel.transform.position = base_ + new Vector3(x, bot, 0f);
                IconesDeCuina.Posar(_bombolles[i].icona, ids[i]);
                // La icona omple quasi tot el cos de la bombolla.
                Sprite s = _bombolles[i].icona.sprite;
                float mida = s != null ? Mathf.Max(s.bounds.size.x, s.bounds.size.y) : 1f;
                _bombolles[i].icona.transform.localScale = Vector3.one * (MidaDeLaIcona / Mathf.Max(0.01f, mida));
            }
        }

        // Mides de la bombolla al món: el cos (sense la punta), la punta i la
        // icona de dins (en unitats del sprite de la bombolla).
        private const float AlcadaDeLaBombolla = 1.15f;
        private const float SeparacioDeLaCistella = 0.05f;
        private static float Escala => AlcadaDeLaBombolla / FormesDeMostra.BombollaDeLaDreta.bounds.size.y;
        private static float AmpladaDelCos => (FormesDeMostra.BombollaDeLaDreta.bounds.size.x - FormesDeMostra.PuntaDeLaBombollaDeLaDreta) * Escala;
        private static float PuntaDeLaBombolla => FormesDeMostra.PuntaDeLaBombollaDeLaDreta * Escala;
        private static float MidaDeLaIcona => FormesDeMostra.BombollaDeLaDreta.bounds.size.y * 0.8f;

        private BombollaDeCaca _plantilla;
        private Vector3 _llocDeLaPlantilla;
        private bool _plantillaMirada;
        private readonly List<BombollaDeCaca> _delPrefab = new List<BombollaDeCaca>();

        private BombollaDeCaca Plantilla()
        {
            if (_plantillaMirada) return _plantilla;
            _plantillaMirada = true;
            GameObject go = _panta.BombollaDeCaca;
            _plantilla = go != null ? go.GetComponent<BombollaDeCaca>() : null;
            if (_plantilla == null) return null;
            _llocDeLaPlantilla = _plantilla.transform.localPosition;
            _delPrefab.Add(_plantilla);
            TocDeLaBombolla toc = _plantilla.GetComponent<TocDeLaBombolla>();
            if (toc != null) toc.Inicialitzar(_panta);
            _plantilla.gameObject.SetActive(false);
            return _plantilla;
        }

        private void DelPrefab(List<string> ids)
        {
            Transform pare = _plantilla.transform.parent;
            while (_delPrefab.Count < ids.Count)
            {
                BombollaDeCaca b = Instantiate(_plantilla, pare);
                b.name = $"{_plantilla.name} {_delPrefab.Count + 1}";
                TocDeLaBombolla toc = b.GetComponent<TocDeLaBombolla>();
                if (toc != null) toc.Inicialitzar(_panta);
                _delPrefab.Add(b);
            }
            Vector3 base_ = pare != null ? pare.TransformPoint(_llocDeLaPlantilla) : _llocDeLaPlantilla;
            for (int i = 0; i < _delPrefab.Count; i++)
            {
                bool hi = i < ids.Count;
                BombollaDeCaca b = _delPrefab[i];
                if (b.gameObject.activeSelf != hi) b.gameObject.SetActive(hi);
                if (!hi) continue;
                float bot = Mathf.Sin(Time.time * 3f + i) * b.Bot;
                b.transform.position = base_ + new Vector3(i * _plantilla.Pas, bot, 0f);
                b.PosarIcona(ids[i]);
            }
        }

        // La part de dalt de la granota.
        private static Vector3 Damunt(ControladorGranota g)
        {
            var sr = g.GetComponent<SpriteRenderer>();
            return sr != null ? new Vector3(g.transform.position.x, sr.bounds.max.y, g.transform.position.z) : g.transform.position + Vector3.up;
        }

        // Fons fosc de 0,9 x 0,16 unitats i, a dins, l'emplenat verd (pivot a
        // l'esquerra: creix escalant-lo en X de 0 a 1).
        private Barra NovaBarra(int k)
        {
            float u = 1f / (8f / 64f);   // els quadrats fan 8 px a 64 px per unitat
            var go = new GameObject($"BarraDeCaca {k + 1}");
            go.transform.SetParent(transform, true);

            var fons = new GameObject("Fons").AddComponent<SpriteRenderer>();
            fons.transform.SetParent(go.transform, false);
            fons.sprite = FormesDeMostra.Quadrat;
            fons.color = new Color(0f, 0f, 0f, 0.55f);
            fons.sortingOrder = Ordre;
            fons.transform.localScale = new Vector3(0.9f * u, 0.16f * u, 1f);

            var mida = new GameObject("Mida").transform;
            mida.SetParent(go.transform, false);
            mida.localPosition = new Vector3(-0.42f, 0f, 0f);
            mida.localScale = new Vector3(0.84f * u, 0.1f * u, 1f);
            var ple = new GameObject("Emplenat").AddComponent<SpriteRenderer>();
            ple.transform.SetParent(mida, false);
            ple.sprite = FormesDeMostra.Barra;
            ple.color = new Color(0.35f, 0.85f, 0.35f);
            ple.sortingOrder = Ordre + 1;

            // Tocar la barra: el mateix que tocar la granota (acabar-la).
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.1f, 0.5f);
            go.AddComponent<TocDeLaBarra>().Inicialitzar(_panta, k);
            go.SetActive(false);
            return new Barra { arrel = go, fons = fons, emplenat = ple };
        }

        private Bombolla NovaBombolla()
        {
            var go = new GameObject("BombollaDeCaca");
            go.transform.SetParent(transform, true);
            var fons = go.AddComponent<SpriteRenderer>();
            fons.sprite = FormesDeMostra.BombollaDeLaDreta;
            fons.sortingOrder = Ordre + 2;
            go.transform.localScale = Vector3.one * Escala;
            var ic = new GameObject("Icona").AddComponent<SpriteRenderer>();
            ic.transform.SetParent(go.transform, false);
            ic.sortingOrder = Ordre + 3;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = FormesDeMostra.BombollaDeLaDreta.bounds.size;
            col.offset = FormesDeMostra.BombollaDeLaDreta.bounds.center;
            go.AddComponent<TocDeLaBombolla>().Inicialitzar(_panta);
            go.SetActive(false);
            return new Bombolla { arrel = go, icona = ic };
        }
    }
}
