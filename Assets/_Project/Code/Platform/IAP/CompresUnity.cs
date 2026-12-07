using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using IdleFrogs.Game;

namespace IdleFrogs.Platform
{
    // Les compres de debò amb Unity IAP 5 (App Store i Google Play). Substitueix
    // la de prova al GestorDeBotiga en arrencar, als mòbils (a l'editor es queda
    // la de prova, que dona la compra per feta).
    //
    // Els productes són els del catàleg de la botiga amb pagament DinerReal:
    // l'idDeCompra és el de la botiga d'Apple i Google. Els permanents (sense
    // anuncis, x2...) són NonConsumable i es poden restaurar; la resta, Consumable.
    //
    // Flux de dues passes: la botiga avisa (pendent) → es dona i es desa → es
    // confirma. Si el joc es tanca entremig, la botiga la torna a lliurar en
    // obrir-lo i es dona llavors (una sola vegada: es guarden les transaccions fetes).
    public class CompresUnity : IServeiDeCompres
    {
        private const string ClauDeFetes = "IdleFrogs.Compres.Fetes";

        private readonly StoreController _botiga;
        private readonly Dictionary<string, Action<bool>> _esperant = new Dictionary<string, Action<bool>>();
        private readonly HashSet<string> _fetes = new HashSet<string>();
        private Action<string[]> _restaurant;
        private bool _connectada;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Installar()
        {
            if (Application.isEditor) return;
            GestorDeBotiga g = GestorDeBotiga.Instancia;
            if (g == null || g.Cataleg == null) { Debug.LogWarning("CompresUnity: no hi ha botiga a qui donar les compres"); return; }
            g.Compres = new CompresUnity(g.Cataleg);
        }

        private readonly CatalegDeBotiga _cataleg;

        public CompresUnity(CatalegDeBotiga cataleg)
        {
            _cataleg = cataleg;
            foreach (string t in PlayerPrefs.GetString(ClauDeFetes, "").Split('|'))
                if (!string.IsNullOrEmpty(t)) _fetes.Add(t);

            _botiga = UnityIAPServices.StoreController();
            // Tots els esdeveniments abans de Connect: les pendents d'abans poden arribar de seguida.
            _botiga.OnStoreConnected += Connectada;
            _botiga.OnStoreDisconnected += f => { _connectada = false; Debug.LogWarning($"CompresUnity: sense botiga ({f.Message})"); };
            _botiga.OnProductsFetched += p => Debug.Log($"CompresUnity: {p.Count} productes");
            _botiga.OnProductsFetchFailed += f => Debug.LogWarning($"CompresUnity: no s'han pogut carregar els productes ({f.FailureReason})");
            _botiga.OnPurchasePending += Pendent;
            _botiga.OnPurchaseConfirmed += _ => { };
            _botiga.OnPurchaseFailed += Fallada;
            _botiga.OnPurchaseDeferred += Ajornada;
            _botiga.OnPurchasesFetched += CompresCarregades;
            _botiga.OnPurchasesFetchFailed += f => { Debug.LogWarning($"CompresUnity: no s'han pogut carregar les compres ({f.Message})"); AcabarDeRestaurar(new string[0]); };
            Connectar();
        }

        private async void Connectar()
        {
            try { await _botiga.Connect(); }
            catch (Exception e) { Debug.LogWarning("CompresUnity: no s'ha pogut connectar: " + e.Message); }
        }

        private void Connectada()
        {
            _connectada = true;
            var definicions = new List<ProductDefinition>();
            foreach (ProducteDeBotiga p in _cataleg.productes)
                if (p != null && p.pagament == TipusDePagament.DinerReal && !string.IsNullOrEmpty(p.idDeCompra))
                    definicions.Add(new ProductDefinition(p.idDeCompra, p.EsPermanent ? ProductType.NonConsumable : ProductType.Consumable));
            _botiga.FetchProducts(definicions);
            _botiga.FetchPurchases();
        }

        // ---------------------------------------------------------------
        // IServeiDeCompres
        // ---------------------------------------------------------------

        public string PreuLocalitzat(string idDeCompra)
        {
            if (!_connectada || string.IsNullOrEmpty(idDeCompra)) return null;
            Product p = _botiga.GetProductById(idDeCompra);
            string preu = p?.metadata?.localizedPriceString;
            return string.IsNullOrEmpty(preu) ? null : preu;
        }

        public void Comprar(string idDeCompra, Action<bool> enAcabar)
        {
            Product p = _connectada ? _botiga.GetProductById(idDeCompra) : null;
            if (p == null || !p.availableToPurchase)
            {
                Debug.LogWarning($"CompresUnity: {idDeCompra} no es pot comprar ara");
                enAcabar?.Invoke(false);
                return;
            }
            _esperant[idDeCompra] = enAcabar;
            _botiga.PurchaseProduct(p);
        }

        // Torna els permanents que el compte té comprats (per tornar-los a donar).
        public void Restaurar(Action<string[]> enAcabar)
        {
            if (!_connectada) { enAcabar?.Invoke(new string[0]); return; }
            _restaurant = enAcabar;
            _botiga.RestoreTransactions((ok, error) =>
            {
                if (!ok) Debug.LogWarning("CompresUnity: no s'ha pogut restaurar: " + error);
                _botiga.FetchPurchases();
            });
        }

        // ---------------------------------------------------------------
        // Esdeveniments de la botiga
        // ---------------------------------------------------------------

        private void Pendent(PendingOrder comanda)
        {
            string id = IdDe(comanda);
            string transaccio = comanda.Info?.TransactionID;
            bool jaFeta = !string.IsNullOrEmpty(transaccio) && _fetes.Contains(transaccio);

            if (!jaFeta && id != null)
            {
                // Es dona (i el GestorDeBotiga ho desa) abans de confirmar-la.
                if (_esperant.TryGetValue(id, out Action<bool> enAcabar))
                {
                    _esperant.Remove(id);
                    enAcabar?.Invoke(true);
                }
                else GestorDeBotiga.Instancia?.LliurarCompraPendent(id);
                RecordarFeta(transaccio);
            }
            _botiga.ConfirmPurchase(comanda);
        }

        private void Fallada(FailedOrder comanda)
        {
            string id = IdDe(comanda);
            Debug.LogWarning($"CompresUnity: compra fallida {id}: {comanda.FailureReason} {comanda.Details}");
            if (id != null && _esperant.TryGetValue(id, out Action<bool> enAcabar))
            {
                _esperant.Remove(id);
                enAcabar?.Invoke(false);
            }
        }

        // Pendent d'aprovació (Ask to Buy, pagament pendent): no es dona res
        // fins que arribi com a pendent.
        private void Ajornada(DeferredOrder comanda)
        {
            string id = IdDe(comanda);
            if (id != null && _esperant.TryGetValue(id, out Action<bool> enAcabar))
            {
                _esperant.Remove(id);
                enAcabar?.Invoke(false);
            }
        }

        private void CompresCarregades(Orders compres)
        {
            if (_restaurant == null) return;
            var ids = new List<string>();
            foreach (ConfirmedOrder c in compres.ConfirmedOrders)
            {
                string id = IdDe(c);
                if (id != null && !ids.Contains(id)) ids.Add(id);
            }
            AcabarDeRestaurar(ids.ToArray());
        }

        private void AcabarDeRestaurar(string[] ids)
        {
            Action<string[]> r = _restaurant;
            _restaurant = null;
            r?.Invoke(ids);
        }

        private static string IdDe(Order comanda)
        {
            IReadOnlyList<CartItem> items = comanda?.CartOrdered?.Items();
            return items != null && items.Count > 0 ? items[0].Product?.definition?.id : null;
        }

        private void RecordarFeta(string transaccio)
        {
            if (string.IsNullOrEmpty(transaccio) || !_fetes.Add(transaccio)) return;
            PlayerPrefs.SetString(ClauDeFetes, string.Join("|", _fetes));
            PlayerPrefs.Save();
        }
    }
}
