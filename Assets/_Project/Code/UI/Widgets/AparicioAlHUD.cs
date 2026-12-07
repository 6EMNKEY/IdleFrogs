using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Un botó del HUD amagat fins que és rellevant; un cop surt, ja no
    // s'amaga (GameManager.BotonsDelHUD, es desa):
    //   · Botiga: en assignar el primer encarregat (la guia hi porta a
    //     recollir la recompensa diària);
    //   · Mapa: en obrir la segona barrera;
    //   · Comandes (l'inventari): quan arriben els clients.
    public class AparicioAlHUD : MonoBehaviour
    {
        [SerializeField] private GameManager.BotoDelHUD quan = GameManager.BotoDelHUD.Botiga;
        [Tooltip("Només per al mapa: surt en comprar aquest pantà")]
        [Min(1)] [SerializeField] private int pantansPerAlMapa = 5;

        private CanvasGroup _grup;
        private float _rellotge;

        private void Awake()
        {
            _grup = GetComponent<CanvasGroup>();
            if (_grup == null) _grup = gameObject.AddComponent<CanvasGroup>();
            Mostrar(false);
        }

        private void Update()
        {
            _rellotge -= Time.unscaledDeltaTime;
            if (_rellotge > 0f) return;
            _rellotge = 0.5f;
            GameManager gm = GameManager.Instancia;
            if (gm == null || !gm.PartidaCarregada) { Mostrar(false); return; }
            if (!gm.EsVeu(quan) && Rellevant(gm)) gm.Ensenyar(quan);
            Mostrar(gm.EsVeu(quan));
        }

        private bool Rellevant(GameManager gm)
        {
            switch (quan)
            {
                case GameManager.BotoDelHUD.Botiga:
                    return gm.GuiaAcabada || (GestorDEncarregats.Instancia != null && GestorDEncarregats.Instancia.HiHaAlgunAssignat);
                case GameManager.BotoDelHUD.Mapa:
                    return gm.PantansComprats >= pantansPerAlMapa || gm.PaisosDesbloquejats > 1;
                default:
                    return GestorDeLaCuina.Instancia != null && GestorDeLaCuina.Instancia.ComandesObertes;
            }
        }

        private void Mostrar(bool si)
        {
            if (_grup == null) return;
            _grup.alpha = si ? 1f : 0f;
            _grup.interactable = si;
            _grup.blocksRaycasts = si;
        }
    }
}
