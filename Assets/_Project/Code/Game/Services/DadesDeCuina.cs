using System;
using System.Collections.Generic;

namespace IdleFrogs.Game
{
    // La cuina d'un territori (dins de ZonaGuardada): inventari, comandes,
    // cua, el control de cada pantà i el ritme d'ingredients per al temps fora.

    [Serializable]
    public class QuantitatGuardada
    {
        public string id;
        public int quantitat;
    }


    [Serializable]
    public class LiniaDeComanda
    {
        public string id;          // un ingredient o un plat
        public int quantitat;
    }

    [Serializable]
    public class ComandaGuardada
    {
        public bool activa;                    // false = el lloc espera una comanda nova
        public int rang;                       // índex a la llista de rangs (F…S)
        public List<LiniaDeComanda> linies = new List<LiniaDeComanda>();
        public double segonsDeRecompensa;      // segons de producció que paga (amb el rang)
        public long properaUtc;                // si no és activa: quan arriba la següent
        public long numero;                    // únic al territori: el client que la porta
    }

    [Serializable]
    public class ControlDePanta
    {
        public int panta;
        // A què es dedica cada granota (índex del nenúfar): "" = diners; si
        // no, la mosca ingredient que caça (i aquella granota no fa diners).
        public List<string> granotes = new List<string>();
        // D'abans de les granotes (el control i les mosques triades): només
        // per passar les partides velles a 'granotes' (ModelDeCuina.Migrar).
        public float ingredients;
        public List<string> seleccionats = new List<string>();
        // Per granota (índex del nenúfar): la mosca que està caçant, on va
        // (0 a 1) i, en desar, el ritme amb què continua fora (0 sense encarregat).
        public List<string> progresDe = new List<string>();
        public List<float> progres = new List<float>();
        public List<float> ritmesFora = new List<float>();
    }

    [Serializable]
    public class DadesDeCuina
    {
        public List<QuantitatGuardada> inventari = new List<QuantitatGuardada>();
        public List<ComandaGuardada> comandes = new List<ComandaGuardada>();
        public List<string> cua = new List<string>();
        public long iniciDeLaCuaUtc;
        public long numeroDeComanda;           // l'últim número donat
        public int nivellDelRebost;            // ampliacions comprades
        public List<ControlDePanta> pantans = new List<ControlDePanta>();

        public int Quantitat(string id)
        {
            foreach (QuantitatGuardada q in inventari) if (q != null && q.id == id) return q.quantitat;
            return 0;
        }

        public int Total
        {
            get
            {
                int t = 0;
                foreach (QuantitatGuardada q in inventari) if (q != null) t += q.quantitat;
                return t;
            }
        }

        public void Sumar(string id, int n)
        {
            if (string.IsNullOrEmpty(id) || n == 0) return;
            foreach (QuantitatGuardada q in inventari)
                if (q != null && q.id == id) { q.quantitat = Math.Max(0, q.quantitat + n); return; }
            if (n > 0) inventari.Add(new QuantitatGuardada { id = id, quantitat = n });
        }

        public ControlDePanta Control(int panta)
        {
            foreach (ControlDePanta c in pantans) if (c != null && c.panta == panta) return c;
            return null;
        }

        // Després de JsonUtility, les llistes poden ser null.
        public void Reparar()
        {
            inventari ??= new List<QuantitatGuardada>();
            comandes ??= new List<ComandaGuardada>();
            cua ??= new List<string>();
            pantans ??= new List<ControlDePanta>();
            foreach (ComandaGuardada c in comandes)
            {
                if (c == null) continue;
                c.linies ??= new List<LiniaDeComanda>();
                if (c.activa && c.numero == 0) c.numero = ++numeroDeComanda;
            }
            foreach (ControlDePanta c in pantans)
            {
                if (c == null) continue;
                c.seleccionats ??= new List<string>();
                c.granotes ??= new List<string>();
                c.progresDe ??= new List<string>();
                c.progres ??= new List<float>();
                c.ritmesFora ??= new List<float>();
            }
        }
    }
}
