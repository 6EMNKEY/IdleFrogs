using System.Collections.Generic;
using TMPro;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.UI
{
    // Els clients de les comandes, drets davant del restaurant: un per
    // comanda activa, amb una bombolla amb el rang i el que demana primer
    // (i una marca verda si ja la pots servir). Tocar-ne un obre les comandes.
    //
    // Va en un objecte de l'escena del país; els llocs són els seus fills (o
    // els que posis al camp). Els dibuixos dels clients, els del restaurant.
    public class TaulellDeComandes : MonoBehaviour
    {
        [Tooltip("On es posa cada client. Buit: els fills d'aquest objecte")]
        [SerializeField] private Transform[] llocs = new Transform[0];
        [Tooltip("Buit: els dibuixos dels clients del restaurant")]
        [SerializeField] private Sprite[] dibuixos = new Sprite[0];
        [SerializeField] private float midaDelClient = 1.2f;
        [SerializeField] private int ordreDeDibuix = 40;

        private readonly List<ClientDeComanda> _clients = new List<ClientDeComanda>();

        private void Start()
        {
            if (llocs == null || llocs.Length == 0)
            {
                var l = new List<Transform>();
                foreach (Transform t in transform) l.Add(t);
                llocs = l.ToArray();
            }
            if (dibuixos == null || dibuixos.Length == 0)
            {
                Tenda tenda = FindFirstObjectByType<Tenda>();
                if (tenda != null && tenda.AspectesDelsClients != null) dibuixos = tenda.AspectesDelsClients;
            }
            for (int i = 0; i < llocs.Length; i++)
            {
                if (llocs[i] == null) continue;
                Sprite s = dibuixos != null && dibuixos.Length > 0 ? dibuixos[i % dibuixos.Length] : null;
                _clients.Add(ClientDeComanda.Crear(llocs[i], i, s, midaDelClient, ordreDeDibuix));
            }
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi += Refrescar;
            Refrescar();
        }

        private void OnDestroy()
        {
            if (GestorDeLaCuina.Instancia != null) GestorDeLaCuina.Instancia.EnCanvi -= Refrescar;
        }

        private void Refrescar()
        {
            GestorDeLaCuina g = GestorDeLaCuina.Instancia;
            bool activa = g != null && g.Activa;
            for (int i = 0; i < _clients.Count; i++)
            {
                ComandaGuardada c = activa && i < g.Comandes.Count ? g.Comandes[i] : null;
                _clients[i].Mostrar(c, c != null && g.PotServir(i));
            }
        }
    }
}
