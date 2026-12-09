using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace IdleFrogs.Platform
{
    // Les respostes dels SDK natius (Google, Apple) poden arribar des d'un
    // altre fil: aquí es tornen al fil del joc, on es pot tocar Unity.
    internal class FilPrincipal : MonoBehaviour
    {
        private static FilPrincipal _instancia;
        private static readonly Queue<Action> _cua = new Queue<Action>();

        // Des del fil del joc, abans de la primera resposta.
        public static void Crear()
        {
            if (_instancia != null) return;
            var go = new GameObject("FilPrincipal");
            DontDestroyOnLoad(go);
            _instancia = go.AddComponent<FilPrincipal>();
        }

        public static void Fer(Action accio)
        {
            if (accio == null) return;
            lock (_cua) _cua.Enqueue(accio);
        }

        // Al cap d'uns segons (de rellotge, encara que el joc estigui en pausa).
        public static void Despres(float segons, Action accio) =>
            Fer(() => { if (_instancia != null) _instancia.StartCoroutine(Esperar(segons, accio)); });

        private static IEnumerator Esperar(float segons, Action accio)
        {
            yield return new WaitForSecondsRealtime(segons);
            accio?.Invoke();
        }

        private void Update()
        {
            while (true)
            {
                Action a;
                lock (_cua)
                {
                    if (_cua.Count == 0) return;
                    a = _cua.Dequeue();
                }
                try { a(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
