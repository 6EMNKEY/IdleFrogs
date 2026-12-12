using UnityEngine;

namespace IdleFrogs.UI
{
    // Una nota del tauler de comandes es balanceja en tocar-la, penjada de la
    // xinxeta: el que gira és la Nota (el paper i tot el que hi ha escrit, amb
    // el pivot a la xinxeta); la xinxeta es queda quieta a sobre. Un pèndol que
    // s'apaga sol.
    public class BalanceigDeNota : MonoBehaviour
    {
        [Tooltip("El que es balanceja (paper, textos, medalla...), amb el pivot on és la xinxeta")]
        [SerializeField] private RectTransform nota;

        [Header("Balanceig")]
        [Tooltip("Graus del primer balanceig")]
        [Range(0f, 45f)] [SerializeField] private float angle = 10f;
        [Tooltip("Balancejos per segon")]
        [Range(0.2f, 5f)] [SerializeField] private float frequencia = 1.8f;
        [Tooltip("Com de pressa s'apaga (més: s'atura abans)")]
        [Min(0f)] [SerializeField] private float esmorteiment = 2.6f;
        [Tooltip("Segons com a molt (després, quieta)")]
        [Range(0.2f, 5f)] [SerializeField] private float durada = 2f;
        [Tooltip("Comença cap a un costat a l'atzar; si no, sempre cap a la dreta")]
        [SerializeField] private bool costatALAtzar = true;

        [Header("Bot en tocar-la")]
        [Tooltip("Quant creix un moment en tocar-la (0: gens)")]
        [Range(0f, 0.3f)] [SerializeField] private float bot = 0.05f;
        [Tooltip("Segons que dura el bot")]
        [Range(0.05f, 1f)] [SerializeField] private float segonsDelBot = 0.2f;

        private float _temps = -1f;
        private float _costat = 1f;
        private Vector3 _escala = Vector3.one;

        public RectTransform Nota => nota;

        private void Awake()
        {
            if (nota != null) _escala = nota.localScale;
        }

        public void Balancejar()
        {
            if (nota == null) return;
            _temps = 0f;
            _costat = costatALAtzar && Random.value < 0.5f ? -1f : 1f;
        }

        private void Update()
        {
            if (_temps < 0f || nota == null) return;
            _temps += Time.unscaledDeltaTime;
            if (_temps >= durada)
            {
                Aturar();
                return;
            }
            // Cada cop menys: e^(-k·t) per un sinus. Al final s'apaga a zero del tot.
            float apagat = Mathf.Exp(-esmorteiment * _temps) * (1f - Mathf.InverseLerp(durada * 0.8f, durada, _temps));
            float graus = angle * apagat * Mathf.Sin(2f * Mathf.PI * frequencia * _temps) * _costat;
            nota.localRotation = Quaternion.Euler(0f, 0f, graus);
            float b = _temps < segonsDelBot ? Mathf.Sin(_temps / segonsDelBot * Mathf.PI) * bot : 0f;
            nota.localScale = _escala * (1f + b);
        }

        private void OnDisable() => Aturar();

        private void Aturar()
        {
            _temps = -1f;
            if (nota == null) return;
            nota.localRotation = Quaternion.identity;
            nota.localScale = _escala;
        }
    }
}
