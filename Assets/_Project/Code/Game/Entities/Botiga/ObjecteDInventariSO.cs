using System.Collections.Generic;
using UnityEngine;

namespace IdleFrogs.Game
{
    public enum TipusDObjecte { Pocio, Sac }

    // Un objecte que es guarda a l'inventari (Objectes) i es fa servir quan vols:
    //  · Poció: multiplica els ingressos x'multiplicador' durant 'minuts'.
    //  · Sac d'or: dona al moment els 'minuts' d'ingressos idle del país on ets.
    // S'aconsegueixen al calendari i a la botiga (Recompensa de tipus Objecte).
    // Viuen a Resources/Objectes (IdleFrogs → Botiga → Pocions i sacs els crea).
    [CreateAssetMenu(fileName = "Objecte", menuName = "IdleFrogs/Objecte d'inventari")]
    public class ObjecteDInventariSO : ScriptableObject
    {
        public const string Carpeta = "Objectes";

        [Tooltip("Únic: és el que es desa a la partida (per defecte, el nom de l'asset)")]
        public string id;
        public TipusDObjecte tipus;
        [Tooltip("Buit: \"Poció x10\" / \"Sac d'or\" automàtic")]
        public TextTraduit nom;
        public Sprite icona;

        [Header("Poció")]
        [Min(1)] public double multiplicador = 2;
        [Tooltip("Poció: minuts que dura. Sac: minuts d'ingressos que dona")]
        [Min(0)] public double minuts = 5;
        [Tooltip("Poció: si se suma a una del mateix multiplicador, com a molt fins a tants minuts (0 = sense límit)")]
        [Min(0)] public double minutsMaxims;

        public string Id => string.IsNullOrEmpty(id) ? name : id;

        private static Dictionary<string, ObjecteDInventariSO> _tots;

        public static IReadOnlyCollection<ObjecteDInventariSO> Tots
        {
            get { Carregar(); return _tots.Values; }
        }

        public static ObjecteDInventariSO Per(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Carregar();
            return _tots.TryGetValue(id, out ObjecteDInventariSO o) ? o : null;
        }

        private static void Carregar()
        {
            if (_tots != null) return;
            _tots = new Dictionary<string, ObjecteDInventariSO>();
            foreach (ObjecteDInventariSO o in Resources.LoadAll<ObjecteDInventariSO>(Carpeta))
                if (o != null && !_tots.ContainsKey(o.Id)) _tots[o.Id] = o;
        }

        // El que fa en fer-lo servir, com una recompensa normal.
        public Recompensa Efecte() => tipus == TipusDObjecte.Pocio
            ? new Recompensa { tipus = TipusDeRecompensa.Multiplicador, multiplicador = multiplicador, minuts = minuts, minutsMaxims = minutsMaxims }
            : new Recompensa { tipus = TipusDeRecompensa.TempsDIngressos, quantitat = minuts };
    }
}
