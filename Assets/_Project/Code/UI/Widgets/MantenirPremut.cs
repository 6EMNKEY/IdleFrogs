using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace IdleFrogs.UI
{
    // Deixar un botó premut el repeteix: després d'una espera, cada cop més
    // de pressa. El clic normal el fa el Button; aquest només les repeticions.
    // HaRepetit diu si el clic que arriba en deixar-lo anar s'ha d'ignorar.
    public class MantenirPremut : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Tooltip("Segons premut abans de començar a repetir")]
        [Min(0.05f)] [SerializeField] private float espera = 0.4f;
        [Tooltip("Segons entre les primeres repeticions")]
        [Min(0.01f)] [SerializeField] private float primerInterval = 0.2f;
        [Tooltip("El més de pressa que repeteix")]
        [Min(0.01f)] [SerializeField] private float intervalMinim = 0.04f;
        [Tooltip("Cada repetició, l'interval es multiplica per això")]
        [Range(0.5f, 1f)] [SerializeField] private float acceleracio = 0.88f;

        public event Action EnRepetir;
        public bool HaRepetit { get; private set; }

        private bool _premut;
        private float _seguent, _interval;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            _premut = true;
            HaRepetit = false;
            _interval = primerInterval;
            _seguent = Time.unscaledTime + espera;
        }

        public void OnPointerUp(PointerEventData e) => _premut = false;
        public void OnPointerExit(PointerEventData e) => _premut = false;
        private void OnDisable() => _premut = false;

        private void Update()
        {
            if (!_premut || Time.unscaledTime < _seguent) return;
            HaRepetit = true;
            _seguent = Time.unscaledTime + _interval;
            _interval = Mathf.Max(intervalMinim, _interval * acceleracio);
            EnRepetir?.Invoke();
        }
    }
}
