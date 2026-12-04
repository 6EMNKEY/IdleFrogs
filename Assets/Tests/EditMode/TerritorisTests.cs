using NUnit.Framework;
using UnityEngine;
using IdleFrogs.Game;

namespace IdleFrogs.Tests.EditMode
{
    // Els territoris: índexs de zona, la cartera per país i el pas de les
    // partides d'una zona per país (versió 4) a territoris (versió 5).
    public class TerritorisTests
    {
        [Test]
        public void LaZona_EsPaisPerDeuMesTerritori()
        {
            Assert.AreEqual(0, Territoris.Zona(0, 0));
            Assert.AreEqual(23, Territoris.Zona(2, 3));
            Assert.AreEqual(2, Territoris.PaisDe(23));
            Assert.AreEqual(3, Territoris.TerritoriDe(23));
        }

        [Test]
        public void LaMeitat_DeVintISisPantansEsTretze()
        {
            Assert.IsFalse(Territoris.HaArribatALaMeitat(12, 26));
            Assert.IsTrue(Territoris.HaArribatALaMeitat(13, 26));
            Assert.IsFalse(Territoris.HaArribatALaMeitat(0, 0));
        }

        [Test]
        public void Cartera_EsPerPaisIPerDefecteZero()
        {
            var d = new DadesDePartida();
            Assert.AreEqual(0, d.Cartera(3), 1e-9);
            d.PosarCartera(3, 50);
            Assert.AreEqual(50, d.Cartera(3), 1e-9);
            Assert.AreEqual(1, d.TerritorisOberts(5));
            d.PosarTerritorisOberts(1, 4);
            Assert.AreEqual(4, d.TerritorisOberts(1));
        }

        [Test]
        public void PartidaV4_CadaPaisPassaASerElSeuPrimerTerritori()
        {
            var v4 = new DadesDePartida { versio = 4, zonaActual = 1, paisosDesbloquejats = 2 };
            ZonaGuardada z0 = v4.Zona(0);
            z0.nivellsDePanta = new[] { 5, 1 };
            z0.doblers = 100;
            z0.estrelles = 2;
            ZonaGuardada z1 = v4.Zona(1);
            z1.nivellsDePanta = new[] { 3 };
            z1.doblers = 7;

            DadesDePartida d = MigracioDePartida.Llegir(JsonUtility.ToJson(v4));

            Assert.AreEqual(DadesDePartida.VersioActual, d.versio);
            Assert.AreEqual(10, d.zonaActual);
            Assert.IsTrue(d.TeZona(0));
            Assert.IsTrue(d.TeZona(10));
            Assert.IsFalse(d.TeZona(1));
            Assert.AreEqual(5, d.zones[0].nivellsDePanta[0]);
            Assert.AreEqual(2, d.zones[0].estrelles);
            Assert.AreEqual(3, d.zones[10].nivellsDePanta[0]);
            // Els doblers, a la cartera del país.
            Assert.AreEqual(100, d.Cartera(0), 1e-9);
            Assert.AreEqual(7, d.Cartera(1), 1e-9);
            Assert.AreEqual(0, d.zones[0].doblers, 1e-9);
        }

        [Test]
        public void PartidaV5_NoEsTornaAMoure()
        {
            var v5 = new DadesDePartida { zonaActual = 12 };
            v5.Zona(12).nivellsDePanta = new[] { 1 };
            DadesDePartida d = MigracioDePartida.Llegir(JsonUtility.ToJson(v5));
            Assert.AreEqual(12, d.zonaActual);
            Assert.IsTrue(d.TeZona(12));
        }

        [Test]
        public void DoblersQueniQuedinAUnaZona_VanALaCarteraDelSeuPais()
        {
            var d = new DadesDePartida();
            d.Zona(21).doblers = 30;
            d.PosarCartera(2, 5);
            MigracioDePartida.PassarDoblersAlsPaisos(d);
            Assert.AreEqual(35, d.Cartera(2), 1e-9);
            Assert.AreEqual(0, d.zones[21].doblers, 1e-9);
            MigracioDePartida.PassarDoblersAlsPaisos(d);
            Assert.AreEqual(35, d.Cartera(2), 1e-9);
        }
    }
}
