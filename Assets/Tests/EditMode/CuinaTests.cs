using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using IdleFrogs.Game;

namespace IdleFrogs.Tests.EditMode
{
    // La lògica de la cuina i les comandes: quines mosques es poden caçar a
    // cada pantà, la recompensa, la cua de cuina i els llocs de comanda.
    public class CuinaTests
    {
        private ReceptariDeCuina _r;
        private static readonly DateTime Ara = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);

        [SetUp]
        public void Preparar()
        {
            var ingredients = new List<DefIngredient>
            {
                new DefIngredient("blava", 0, 0),
                new DefIngredient("vermella", 0, 2),
                new DefIngredient("escarabat", 1, 0),
            };
            var plats = new List<DefPlat>
            {
                new DefPlat("broqueta", new List<(string, int)> { ("blava", 2), ("vermella", 1) }, 6f),
                new DefPlat("taco", new List<(string, int)> { ("escarabat", 2), ("vermella", 1) }, 6f),
            };
            var rangs = new List<DefRang> { new DefRang("F", 0.5, 1), new DefRang("S", 3, 1) };
            _r = new ReceptariDeCuina(ingredients, plats, rangs, new ParametresDeCuina());
        }

        private static DadesDeCuina Amb(params (string id, int n)[] coses)
        {
            var d = new DadesDeCuina();
            foreach (var (id, n) in coses) d.Sumar(id, n);
            return d;
        }

        [Test]
        public void ElPrimerPantaNomesCacaLaPrimeraMosca()
        {
            Assert.IsTrue(ModelDeCuina.Permes(_r.ingredients[0], 0, 0));
            Assert.IsFalse(ModelDeCuina.Permes(_r.ingredients[1], 0, 0));
            Assert.IsFalse(ModelDeCuina.Permes(_r.ingredients[1], 0, 1));
            Assert.IsTrue(ModelDeCuina.Permes(_r.ingredients[1], 0, 2), "el tercer pantà ja caça la vermella");
        }

        [Test]
        public void UnTerritoriPosteriorCacaTotElDelsAnteriors()
        {
            Assert.IsTrue(ModelDeCuina.Permes(_r.ingredients[1], 1, 0));
            Assert.IsTrue(ModelDeCuina.Permes(_r.ingredients[2], 1, 0));
            Assert.IsFalse(ModelDeCuina.Permes(_r.ingredients[2], 0, 25), "l'escarabat no és del primer territori");
        }

        [Test]
        public void UnPlatEsDesbloquejaQuanTotsElsIngredientsHiSon()
        {
            DefPlat broqueta = _r.Plat("broqueta");
            Assert.IsFalse(ModelDeCuina.Desbloquejat(broqueta, _r, 0, 2));
            Assert.IsTrue(ModelDeCuina.Desbloquejat(broqueta, _r, 0, 3));
            Assert.IsFalse(ModelDeCuina.Desbloquejat(_r.Plat("taco"), _r, 0, 26));
            Assert.IsFalse(ModelDeCuina.Desbloquejat(_r.ingredients[0], 0, 0), "sense cap pantà, res");
        }

        [Test]
        public void LaRecompensaPagaLaFeinaPelMultiplicadorDelRang()
        {
            var linies = new List<LiniaDeComanda>
            {
                new LiniaDeComanda { id = "blava", quantitat = 2 },
                new LiniaDeComanda { id = "broqueta", quantitat = 1 },
            };
            // 2×40 + (3×40 + 6) × 2 de prima de plat = 332 s de feina, ×1,5 (k).
            Assert.AreEqual(332 * 1.5 * 0.5, ModelDeCuina.SegonsDeRecompensa(_r, linies, 0), 1e-9);
            Assert.AreEqual(332 * 1.5 * 3, ModelDeCuina.SegonsDeRecompensa(_r, linies, 1), 1e-9);
        }

        [Test]
        public void MesPantansMesClientsMesAlPrincipiQueAlFinal()
        {
            var p = new ParametresDeCuina();   // 1, 2, 4, 6, 8, 11, 14, 18, 23
            Assert.AreEqual(1, ModelDeCuina.Simultanies(p, 0));
            Assert.AreEqual(1, ModelDeCuina.Simultanies(p, 1));
            Assert.AreEqual(2, ModelDeCuina.Simultanies(p, 2), "amb el segon pantà, ja dos clients");
            Assert.AreEqual(5, ModelDeCuina.Simultanies(p, 8));
            Assert.AreEqual(8, ModelDeCuina.Simultanies(p, 22));
            Assert.AreEqual(9, ModelDeCuina.Simultanies(p, 26));
        }

        [Test]
        public void LesComandesNomesDemanenElQueEsPotAconseguir()
        {
            var atzar = new Random(7);
            for (int i = 0; i < 200; i++)
            {
                ComandaGuardada c = ModelDeCuina.Generar(atzar, _r, 0, 1);
                Assert.IsNotNull(c);
                // Un sol pantà que la caça, primer tram: d'1 a 2.
                Assert.IsTrue(c.linies.All(l => l.id == "blava" && l.quantitat >= 1 && l.quantitat <= 2));
                Assert.Greater(c.segonsDeRecompensa, 0);
            }
            Assert.IsNull(ModelDeCuina.Generar(atzar, _r, 0, 0));
        }

        [Test]
        public void LesLiniesNoEsRepeteixen()
        {
            var atzar = new Random(3);
            for (int i = 0; i < 200; i++)
            {
                ComandaGuardada c = ModelDeCuina.Generar(atzar, _r, 1, 26);
                Assert.AreEqual(c.linies.Count, c.linies.Select(l => l.id).Distinct().Count());
                Assert.LessOrEqual(c.linies.Count, 3);
            }
        }

        [Test]
        public void CadaIngredientTeElSeuTempsDeCaca()
        {
            var r = new ReceptariDeCuina(
                new List<DefIngredient> { new DefIngredient("blava", 0, 0, 60), new DefIngredient("grill", 1, 0, 7200), new DefIngredient("sense", 0, 0) },
                new List<DefPlat> { new DefPlat("plat", new List<(string, int)> { ("blava", 2), ("grill", 1) }, 6f) },
                new List<DefRang>(), new ParametresDeCuina());
            Assert.AreEqual(60, r.SegonsDeCaca("blava"));
            Assert.AreEqual(40, r.SegonsDeCaca("sense"), "sense temps propi, el de per defecte");
            Assert.AreEqual(2 * 60 + 7200 + 6, ModelDeCuina.SegonsDeFeina(r, "plat"));
            // Les lentes, poques per línia; les ràpides, fins al màxim.
            // Fàcil: d'1 a 4 per pantà que en fa. Difícil: d'1 a 5, no més que pantans. Plat: d'1 a 3.
            // Fàcil: d'1 a 2, 3 o 4 per pantà que en fa, segons el tram (i 4 als següents).
            Assert.AreEqual(1, ModelDeCuina.Quantitat(0, r, "blava", false, 1));
            Assert.AreEqual(2, ModelDeCuina.Quantitat(1, r, "blava", false, 1, 0));
            Assert.AreEqual(9, ModelDeCuina.Quantitat(1, r, "blava", false, 3, 1));
            Assert.AreEqual(12, ModelDeCuina.Quantitat(1, r, "blava", false, 3, 2));
            Assert.AreEqual(12, ModelDeCuina.Quantitat(1, r, "blava", false, 3, 5));
            Assert.AreEqual(1, ModelDeCuina.Quantitat(1, r, "grill", false, 1));
            Assert.AreEqual(3, ModelDeCuina.Quantitat(1, r, "grill", false, 3));
            Assert.AreEqual(5, ModelDeCuina.Quantitat(1, r, "grill", false, 9));
            Assert.AreEqual(1, ModelDeCuina.Quantitat(1, r, "plat", true, 0));
        }

        [Test]
        public void UnaComandaSempreCapAlRebost()
        {
            var atzar = new Random(5);
            for (int i = 0; i < 300; i++)
            {
                ComandaGuardada c = ModelDeCuina.Generar(atzar, _r, 1, 26, 6);
                Assert.LessOrEqual(c.linies.Sum(l => l.quantitat), 6);
                Assert.IsTrue(c.linies.All(l => l.quantitat >= 1));
            }
        }

        [Test]
        public void ElsPantansQueEnFanCompten()
        {
            // La vermella, des del tercer pantà: amb 5 comprats, 3 la fan.
            Assert.AreEqual(3, ModelDeCuina.PantansQueEnFan(_r.ingredients[1], 0, 5));
            Assert.AreEqual(0, ModelDeCuina.PantansQueEnFan(_r.ingredients[2], 0, 26), "l'escarabat no és d'aquest territori");
            Assert.AreEqual(4, ModelDeCuina.PantansQueEnFan(_r.ingredients[2], 1, 4));
        }

        [Test]
        public void ElRebostEsDe100INoSAmplia()
        {
            var p = new ParametresDeCuina();
            Assert.AreEqual(100, ModelDeCuina.Capacitat(p, 0));
            Assert.AreEqual(100, ModelDeCuina.Capacitat(p, 5), "sense ampliacions");
            Assert.AreEqual(-1, ModelDeCuina.PreuDAmpliar(p, 0, 10));
            // Si algun dia es vol ampliar, la fórmula hi és.
            p.nivellsDelRebost = 20;
            Assert.AreEqual(150, ModelDeCuina.Capacitat(p, 2));
            Assert.AreEqual(10 * 600 * 1.5, ModelDeCuina.PreuDAmpliar(p, 1, 10), 1e-9);
        }

        [Test]
        public void CadaGranotaFaDinersOCacaLaSevaMosca()
        {
            var c = new ControlDePanta();
            Assert.AreEqual("", ModelDeCuina.Assignacio(c, 0), "de bon principi, diners");
            ModelDeCuina.Assignar(c, 2, "blava");
            Assert.AreEqual("blava", ModelDeCuina.Assignacio(c, 2));
            Assert.AreEqual("", ModelDeCuina.Assignacio(c, 1));
            ModelDeCuina.Assignar(c, 2, "");
            Assert.AreEqual("", ModelDeCuina.Assignacio(c, 2));
            // Una mosca cada el seu temps.
            Assert.AreEqual(1.0 / 60, ModelDeCuina.Ritme(60), 1e-12);
            Assert.AreEqual(0, ModelDeCuina.Ritme(0));
        }

        [Test]
        public void LesPartidesVellesPassenAGranotes()
        {
            // Control cap als ingredients, dues triades i tres granotes: per torns.
            var c = new ControlDePanta { ingredients = 0.75f, seleccionats = { "blava", "vermella" } };
            ModelDeCuina.Migrar(c, 3);
            CollectionAssert.AreEqual(new[] { "blava", "vermella", "blava" }, c.granotes);
            ModelDeCuina.Migrar(c, 3);
            Assert.AreEqual(3, c.granotes.Count, "un sol cop");

            // Control a tot diners: totes a diners.
            var d = new ControlDePanta { ingredients = 0f, seleccionats = { "blava" } };
            ModelDeCuina.Migrar(d, 2);
            CollectionAssert.AreEqual(new[] { "", "" }, d.granotes);
        }

        [Test]
        public void LaCacaVaPerRellotgeITambeCorreFora()
        {
            var c = new ControlDePanta();
            Assert.IsFalse(ModelDeCuina.Comencada(c, 1));
            Assert.AreEqual(0, ModelDeCuina.Progres(c, 1, 60, Ara), "sense començar, res");
            ModelDeCuina.Comencar(c, 1, Ara);
            Assert.AreEqual(0.5, ModelDeCuina.Progres(c, 1, 60, Ara.AddSeconds(30)), 1e-9);
            Assert.AreEqual(30, ModelDeCuina.SegonsQueFalten(c, 1, 60, Ara.AddSeconds(30)), 1e-9);
            // Amb el joc tancat el rellotge corre, però no passa d'1: una mosca per granota.
            Assert.AreEqual(1, ModelDeCuina.Progres(c, 1, 60, Ara.AddHours(5)), 1e-9);
            Assert.AreEqual(0, ModelDeCuina.Progres(c, 0, 60, Ara.AddHours(5)), "cada granota la seva");
        }

        [Test]
        public void AcabarAraIBombolla()
        {
            var c = new ControlDePanta();
            ModelDeCuina.Comencar(c, 0, Ara);
            ModelDeCuina.Acabar(c, 0, 600, Ara.AddSeconds(10));
            Assert.AreEqual(1, ModelDeCuina.Progres(c, 0, 600, Ara.AddSeconds(10)), 1e-9);
            Assert.AreEqual("", ModelDeCuina.Pendent(c, 0));
            ModelDeCuina.PosarPendent(c, 0, "blava");
            ModelDeCuina.Aturar(c, 0);
            Assert.AreEqual("blava", ModelDeCuina.Pendent(c, 0));
            Assert.IsFalse(ModelDeCuina.Comencada(c, 0));
        }

        [Test]
        public void CanviarDeMoscaTornaAComencar()
        {
            var c = new ControlDePanta();
            ModelDeCuina.Assignar(c, 1, "blava");
            ModelDeCuina.Comencar(c, 1, Ara);
            ModelDeCuina.Assignar(c, 1, "blava");
            Assert.IsTrue(ModelDeCuina.Comencada(c, 1), "la mateixa: segueix");
            ModelDeCuina.Assignar(c, 1, "vermella");
            Assert.IsFalse(ModelDeCuina.Comencada(c, 1), "una altra: torna a començar");
        }

        [Test]
        public void ElQueFaltaIQuantaFeinaEs()
        {
            DadesDeCuina d = Amb(("blava", 1), ("vermella", 5));
            var c = new ComandaGuardada { activa = true, linies =
            {
                new LiniaDeComanda { id = "blava", quantitat = 3 },
                new LiniaDeComanda { id = "vermella", quantitat = 2 },
                new LiniaDeComanda { id = "broqueta", quantitat = 1 },
            } };
            CollectionAssert.AreEqual(new[] { ("blava", 2), ("broqueta", 1) }, ModelDeCuina.QueFalta(d, c));
            // 2 blaves (40 s) + una broqueta (3 x 40 + 6).
            Assert.AreEqual(2 * 40 + 126, ModelDeCuina.FeinaQueFalta(_r, d, c), 1e-9);
        }

        [Test]
        public void ElQueJaNoExisteixSurtDeLaPartida()
        {
            DadesDeCuina d = Amb(("blava", 2), ("antiga", 5));
            d.cua.Add("antiga");
            d.cua.Add("broqueta");
            var c = new ControlDePanta();
            ModelDeCuina.Assignar(c, 1, "antiga");
            ModelDeCuina.Assignar(c, 2, "blava");
            d.pantans.Add(c);
            d.comandes.Add(new ComandaGuardada { activa = true, numero = 1, linies = { new LiniaDeComanda { id = "antiga", quantitat = 1 } } });
            d.comandes.Add(new ComandaGuardada { activa = true, numero = 2, linies = { new LiniaDeComanda { id = "blava", quantitat = 1 } } });

            ModelDeCuina.Netejar(d, _r);

            Assert.AreEqual(0, d.Quantitat("antiga"));
            Assert.AreEqual(2, d.Quantitat("blava"));
            CollectionAssert.AreEqual(new[] { "broqueta" }, d.cua);
            Assert.AreEqual("", ModelDeCuina.Assignacio(c, 1));
            Assert.AreEqual("blava", ModelDeCuina.Assignacio(c, 2));
            Assert.IsFalse(d.comandes[0].activa, "la que demanava una cosa que ja no hi és, fora");
            Assert.IsTrue(d.comandes[1].activa);
        }

        [Test]
        public void ServirTreuElsIngredients()
        {
            DadesDeCuina d = Amb(("blava", 5));
            var c = new ComandaGuardada { activa = true, linies = { new LiniaDeComanda { id = "blava", quantitat = 3 } } };
            Assert.IsTrue(ModelDeCuina.Servir(d, c));
            Assert.AreEqual(2, d.Quantitat("blava"));
            Assert.IsFalse(ModelDeCuina.Servir(d, c), "només en queden 2");
        }

        [Test]
        public void LInventariNoPassaDeLaCapacitat()
        {
            DadesDeCuina d = Amb(("blava", 298));
            Assert.AreEqual(2, ModelDeCuina.Afegir(d, "vermella", 5, 300));
            Assert.AreEqual(0, ModelDeCuina.Afegir(d, "blava", 1, 300));
            Assert.AreEqual(300, d.Total);
        }

        [Test]
        public void EncuarTreuElsIngredientsIDesencuarElsTornaMenysElQueEsCuina()
        {
            DadesDeCuina d = Amb(("blava", 4), ("vermella", 2));
            DefPlat broqueta = _r.Plat("broqueta");
            Assert.IsTrue(ModelDeCuina.Encuar(d, broqueta, 100, Ara));
            Assert.IsTrue(ModelDeCuina.Encuar(d, broqueta, 100, Ara));
            Assert.AreEqual(0, d.Total);
            Assert.IsFalse(ModelDeCuina.Encuar(d, broqueta, 100, Ara), "ja no hi ha ingredients");
            // El primer ja es cuina: no es pot treure. El segon, que espera, sí.
            Assert.IsFalse(ModelDeCuina.Desencuar(d, _r, 0, Ara));
            Assert.IsTrue(ModelDeCuina.Desencuar(d, _r, 1, Ara));
            Assert.AreEqual(2, d.Quantitat("blava"));
            Assert.AreEqual(1, d.Quantitat("vermella"));
            Assert.AreEqual(1, d.cua.Count);
        }

        [Test]
        public void LaCuaTeUnMaxim()
        {
            DadesDeCuina d = Amb(("blava", 20), ("vermella", 10));
            DefPlat broqueta = _r.Plat("broqueta");
            Assert.IsTrue(ModelDeCuina.Encuar(d, broqueta, 2, Ara));
            Assert.IsTrue(ModelDeCuina.Encuar(d, broqueta, 2, Ara));
            Assert.IsFalse(ModelDeCuina.Encuar(d, broqueta, 2, Ara));
        }

        [Test]
        public void LaCuaAvancaUnPlatCadaSisSegonsTambeFora()
        {
            DadesDeCuina d = Amb(("blava", 6), ("vermella", 3));
            DefPlat broqueta = _r.Plat("broqueta");
            for (int i = 0; i < 3; i++) ModelDeCuina.Encuar(d, broqueta, 100, Ara);

            Assert.AreEqual(0, ModelDeCuina.AvancarLaCua(d, _r, Ara.AddSeconds(5)));
            Assert.AreEqual(5.0 / 6.0, ModelDeCuina.ProgresDelPrimer(d, _r, Ara.AddSeconds(5)), 1e-6);
            Assert.AreEqual(1, ModelDeCuina.AvancarLaCua(d, _r, Ara.AddSeconds(7)));
            // El segon ja porta 1 s (no comença de zero en avançar).
            Assert.AreEqual(1.0 / 6.0, ModelDeCuina.ProgresDelPrimer(d, _r, Ara.AddSeconds(7)), 1e-6);
            Assert.AreEqual(2, ModelDeCuina.AvancarLaCua(d, _r, Ara.AddHours(1)));
            Assert.AreEqual(3, d.Quantitat("broqueta"));
            Assert.AreEqual(0, d.cua.Count);
        }

        [Test]
        public void ElsPlatsQueFaltenRestenElQueTensIElQueEsCuina()
        {
            DadesDeCuina d = Amb(("broqueta", 1));
            d.cua.Add("broqueta");
            d.comandes.Add(new ComandaGuardada { activa = true, linies = { new LiniaDeComanda { id = "broqueta", quantitat = 4 } } });
            d.comandes.Add(new ComandaGuardada { activa = true, linies = { new LiniaDeComanda { id = "blava", quantitat = 9 } } });
            d.comandes.Add(new ComandaGuardada { activa = false, linies = { new LiniaDeComanda { id = "taco", quantitat = 9 } } });
            CollectionAssert.AreEqual(new[] { "broqueta", "broqueta" }, ModelDeCuina.PlatsQueFalten(d, _r));
        }

        [Test]
        public void LaPrimeraComandaArribaJaILesAltresEsperen()
        {
            _r.p.pantansPerClient = new[] { 1, 1 };
            var d = new DadesDeCuina();
            Assert.IsTrue(ModelDeCuina.OmplirComandes(d, _r, 0, 1, Ara, 45, new Random(1)));
            Assert.AreEqual(2, d.comandes.Count);
            Assert.IsTrue(d.comandes[0].activa);
            Assert.IsFalse(d.comandes[1].activa);

            Assert.IsFalse(ModelDeCuina.OmplirComandes(d, _r, 0, 1, Ara.AddSeconds(44), 45, new Random(1)));
            Assert.IsTrue(ModelDeCuina.OmplirComandes(d, _r, 0, 1, Ara.AddSeconds(45), 45, new Random(1)));
            Assert.IsTrue(d.comandes[1].activa);
        }

        [Test]
        public void CadaComandaNovaTeUnNumeroNou()
        {
            var d = new DadesDeCuina();
            d.comandes.Add(new ComandaGuardada { activa = false, properaUtc = 0 });
            ModelDeCuina.OmplirComandes(d, _r, 0, 1, Ara, 45, new Random(1));
            long primer = d.comandes[0].numero;
            Assert.Greater(primer, 0);
            d.comandes[0].activa = false;
            d.comandes[0].properaUtc = 0;
            ModelDeCuina.OmplirComandes(d, _r, 0, 1, Ara, 45, new Random(1));
            Assert.AreNotEqual(primer, d.comandes[0].numero, "un client nou");
        }

        [Test]
        public void LesComandesFixesSurtenEnOrdreITornenSiEsRebutgen()
        {
            var fixes = new List<ModelDeCuina.ComandaFixa>
            {
                new ModelDeCuina.ComandaFixa("blava", 1), new ModelDeCuina.ComandaFixa("blava", 2), new ModelDeCuina.ComandaFixa("broqueta", 1),
            };
            var disponibles = new List<bool> { true, true, false };   // la del pa, encara no
            var d = new DadesDeCuina();
            d.comandes.Add(new ComandaGuardada { activa = false, properaUtc = 0 });
            ModelDeCuina.OmplirComandes(d, _r, 0, 3, Ara, 45, new Random(1), 0, fixes, disponibles);
            Assert.AreEqual(1, d.comandes[0].guiada);
            Assert.AreEqual(1, d.comandes[0].linies[0].quantitat);

            // Rebutjada: torna la mateixa.
            d.comandes[0].activa = false; d.comandes[0].guiada = 0;
            ModelDeCuina.OmplirComandes(d, _r, 0, 3, Ara, 45, new Random(1), 0, fixes, disponibles);
            Assert.AreEqual(1, d.comandes[0].guiada);

            // Servida: la següent.
            d.guiadesFetes.Add(1);
            d.comandes[0].activa = false; d.comandes[0].guiada = 0;
            ModelDeCuina.OmplirComandes(d, _r, 0, 3, Ara, 45, new Random(1), 0, fixes, disponibles);
            Assert.AreEqual(2, d.comandes[0].guiada);
            Assert.AreEqual(2, d.comandes[0].linies[0].quantitat);

            // Feta la segona i la tercera no disponible: una de normal.
            d.guiadesFetes.Add(2);
            d.comandes[0].activa = false; d.comandes[0].guiada = 0;
            ModelDeCuina.OmplirComandes(d, _r, 0, 3, Ara, 45, new Random(1), 0, fixes, disponibles);
            Assert.AreEqual(0, d.comandes[0].guiada);
        }

        [Test]
        public void SenseRestaurantNoEsDemanenPlats()
        {
            var atzar = new Random(11);
            for (int i = 0; i < 300; i++)
            {
                ComandaGuardada c = ModelDeCuina.Generar(atzar, _r, 0, 26, int.MaxValue, 0, ambPlats: false);
                Assert.IsTrue(c.linies.All(l => _r.Plat(l.id) == null));
            }
        }

        [Test]
        public void UnLlocBuitSenseEsperaSOmpleAlMoment()
        {
            // Així queda un lloc després de servir la comanda.
            var d = new DadesDeCuina();
            d.comandes.Add(new ComandaGuardada { activa = false, properaUtc = 0 });
            Assert.IsTrue(ModelDeCuina.OmplirComandes(d, _r, 0, 1, Ara, 45, new Random(1)));
            Assert.IsTrue(d.comandes[0].activa);
        }

        // Acabar amb gemes: per hores de feina que falten, arrodonit amunt, amb un mínim.
        [Test]
        public void GemesDeTemps_SegonsElQueFalta()
        {
            Assert.AreEqual(0, ModelDeCuina.GemesDeTemps(0, 60, 1));
            Assert.AreEqual(1, ModelDeCuina.GemesDeTemps(10, 60, 1));
            Assert.AreEqual(1, ModelDeCuina.GemesDeTemps(60, 60, 1));
            Assert.AreEqual(2, ModelDeCuina.GemesDeTemps(61, 60, 1));
            Assert.AreEqual(120, ModelDeCuina.GemesDeTemps(7200, 60, 1));
            Assert.AreEqual(5, ModelDeCuina.GemesDeTemps(30, 60, 5));
        }
    

        // La mosca d'ou substitueix la vermella: el que en tenies passa a la nova.
        [Test]
        public void ElQueHaCanviatDeNomPassaAlNou()
        {
            DadesDeCuina d = Amb(("ing_vermella", 3), ("ing_ou", 2), ("plat_broqueta", 1));
            d.cua.Add("plat_broqueta");
            var c = new ControlDePanta();
            c.granotes.Add("ing_vermella");
            d.pantans.Add(c);
            var comanda = new ComandaGuardada { activa = true };
            comanda.linies.Add(new LiniaDeComanda { id = "ing_vermella", quantitat = 2 });
            d.comandes.Add(comanda);

            ModelDeCuina.Reanomenar(d, ModelDeCuina.NomsNous);

            Assert.AreEqual(5, d.Quantitat("ing_ou"));
            Assert.AreEqual(0, d.Quantitat("ing_vermella"));
            Assert.AreEqual(1, d.Quantitat("plat_torrada"));
            CollectionAssert.AreEqual(new[] { "plat_torrada" }, d.cua);
            Assert.AreEqual("ing_ou", c.granotes[0]);
            Assert.AreEqual("ing_ou", comanda.linies[0].id);
        }
    

        // La guia atura la caça: moure l'inici endavant el temps que passa la deixa on era.
        [Test]
        public void EndarrerirAturaElRellotge()
        {
            var c = new ControlDePanta();
            ModelDeCuina.Comencar(c, 0, Ara);
            Assert.AreEqual(0.5, ModelDeCuina.Progres(c, 0, 60, Ara.AddSeconds(30)), 1e-9);
            ModelDeCuina.Endarrerir(c, 0, 30);
            Assert.AreEqual(0.5, ModelDeCuina.Progres(c, 0, 60, Ara.AddSeconds(60)), 1e-9);
        }
    

        // Treure un plat de la cua amb el rebost ple: el que no hi cap es perd (i es pot saber abans).
        [Test]
        public void DesencuarAmbElRebostPlePerdElQueNoHiCap()
        {
            DadesDeCuina d = Amb(("blava", 4), ("vermella", 2));
            DefPlat broqueta = _r.Plat("broqueta");          // 2 blaves i 1 vermella
            Assert.IsTrue(ModelDeCuina.Encuar(d, broqueta, 100, Ara));
            Assert.IsTrue(ModelDeCuina.Encuar(d, broqueta, 100, Ara));
            // Queden 0 blaves i 0 vermelles; hi posem 9 coses més en un rebost de 10.
            d.Sumar("escarabat", 9);
            var perduts = ModelDeCuina.PerdutsEnDesencuar(d, _r, 1, 10);
            CollectionAssert.AreEqual(new[] { ("blava", 1), ("vermella", 1) }, perduts);
            Assert.IsTrue(ModelDeCuina.Desencuar(d, _r, 1, Ara, 10));
            Assert.AreEqual(1, d.Quantitat("blava"));
            Assert.AreEqual(0, d.Quantitat("vermella"));
            Assert.AreEqual(10, d.Total);
        }

        // L'habilitat de l'encarregat: el rellotge de la caça corre més.
        [Test]
        public void AvancarFaCorrerLaCaca()
        {
            var c = new ControlDePanta();
            ModelDeCuina.Comencar(c, 0, Ara);
            ModelDeCuina.Avancar(c, 0, 15);
            Assert.AreEqual(0.5, ModelDeCuina.Progres(c, 0, 60, Ara.AddSeconds(15)), 1e-9);
        }
    }
}
