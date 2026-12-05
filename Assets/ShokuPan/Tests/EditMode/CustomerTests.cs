using NUnit.Framework;
using ShokuPan.Core;

namespace ShokuPan.Tests
{
    /// <summary>Clientes, pedidos, paciencia y fila (GDD: "Clientes, pedidos y estrellas").</summary>
    [TestFixture]
    public class CustomerTests
    {
        [Test]
        public void DayOne_HasSixCustomers_WhoNeverLosePatience()
        {
            var d = new SimDriver();
            Assert.AreEqual(6, d.Sim.TotalCustomers);

            d.Stand(30f + 130f);   // toda la preparación y la tienda abierta sin atender a nadie

            Assert.AreEqual(Phase.Open, d.Sim.Phase);
            Assert.AreEqual(0, d.Sim.Stats.lost, "En el tutorial los clientes no pierden la paciencia");
            Assert.AreEqual(4, d.Sim.Queue.Count, "La fila admite 4 clientes como máximo");
            Assert.AreEqual(2, d.Sim.PendingCount, "No entra otro hasta que haya lugar");
        }

        [Test]
        public void UnlimitedPatience_EndsWhenTheBakeryRunsOutOfOptions()
        {
            // Sin masa y sin crédito no hay forma de atender a nadie: el día no puede quedar trabado.
            GameConfig config = GameConfig.CreateDefault();
            config.rules.startingDoughs = 0;
            config.rules.debtLimit = 0;
            var d = new SimDriver(config, SaveState.NewGame(config, 1));

            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Queue.Count > 0; }, 60f));
            Assert.IsTrue(d.Sim.Queue[0].infinitePatience);
            Assert.IsFalse(d.Sim.CanStillServe(d.Sim.Queue[0]));

            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Phase == Phase.Failed; }, 400f));
            Assert.AreEqual(5, d.Sim.LastResult.lost);

            // El reintento vuelve a empezar el día 1 desde cero.
            d.Sim.RetryAfterFail();
            d.Sim.FinishClosing();
            Assert.AreEqual(1, d.Sim.Day);
            Assert.AreEqual(Phase.Prep, d.Sim.Phase);
        }

        [Test]
        public void Preparation_LastsThirtySeconds_WithoutCustomers()
        {
            SimDriver d = SimDriver.AtDay(2);
            d.Stand(29.5f);
            Assert.AreEqual(Phase.Prep, d.Sim.Phase);
            Assert.AreEqual(0, d.Sim.Queue.Count);

            d.Stand(1f);
            Assert.AreEqual(Phase.Open, d.Sim.Phase);

            d.Stand(3f);
            Assert.AreEqual(1, d.Sim.Queue.Count, "El primer cliente llega al abrir");
        }

        [Test]
        public void IdleDay_LosesFiveCustomers_AndRepeatsFromThePreviousNight()
        {
            SimDriver d = SimDriver.AtDay(2);
            int doughBefore = d.Sim.GetStock("masa");
            Assert.AreEqual(8, d.Sim.TotalCustomers);

            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Stats.lost >= 1; }, 200f));
            Assert.AreEqual(Phase.Open, d.Sim.Phase);
            Assert.AreEqual(0, d.Sim.Coins, "Un cliente perdido resta de la ganancia del día; nunca genera deuda");

            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Phase == Phase.Failed; }, 300f));
            Assert.AreEqual(5, d.Sim.LastResult.lost);
            Assert.IsFalse(d.Sim.LastResult.passed);
            Assert.AreEqual(2, d.Sim.Day, "El día se repite");
            Assert.AreEqual(1, d.Sim.Save.failStreak);
            Assert.AreEqual(doughBefore, d.Sim.GetStock("masa"));

            d.Sim.RetryAfterFail();
            Assert.AreEqual(Phase.Closing, d.Sim.Phase, "Vuelve al cierre de la noche anterior para comprar distinto");
            Assert.IsTrue(d.Sim.ShopOnly);
            d.Sim.FinishClosing();
            d.Sim.DismissAllNews();
            Assert.AreEqual(Phase.Prep, d.Sim.Phase);
            Assert.AreEqual(8, d.Sim.TotalCustomers);

            // Tras 2 fallos seguidos, el día trae 2 clientes menos.
            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Phase == Phase.Failed; }, 400f));
            Assert.AreEqual(2, d.Sim.Save.failStreak);
            d.Sim.RetryAfterFail();
            d.Sim.FinishClosing();
            Assert.AreEqual(1, d.Sim.PendingNews.Count);
            Assert.AreEqual(NewsKind.Relief, d.Sim.PendingNews[0].kind);
            d.Sim.DismissAllNews();
            Assert.AreEqual(6, d.Sim.TotalCustomers);
        }

        [Test]
        public void Serving_PaysTheMenuPrice_PlusATipWhenFast()
        {
            SimDriver d = SimDriver.AtDay(2);
            d.BakeBatch();
            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Queue.Count > 0; }, 60f));

            d.ServeOne();

            Assert.AreEqual(1, d.Sim.Stats.served);
            Assert.AreEqual(1, d.Sim.Stats.sales, "Shokupan: 1 moneda");
            Assert.AreEqual(1, d.Sim.Stats.tips, "Propina por entregar con más de la mitad de la paciencia");
            Assert.AreEqual(2, d.Sim.Coins);
            Assert.AreEqual(5, d.Sim.VitrinaCount("shokupan"));
        }

        [Test]
        public void SlowService_GivesNoTip()
        {
            SimDriver d = SimDriver.AtDay(2);
            d.BakeBatch();
            Assert.IsTrue(d.StandUntil(delegate
            {
                return d.Sim.Queue.Count > 0 && d.Sim.Queue[0].PatienceFraction < 0.45f;
            }, 120f));

            d.ServeOne();

            Assert.AreEqual(1, d.Sim.Stats.served);
            Assert.AreEqual(0, d.Sim.Stats.tips);
            Assert.AreEqual(0, d.Sim.Stats.lost);
        }

        [Test]
        public void Counter_TakesOneSecondPerItem()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.rules.extraItemChance = 1f;   // todos los pedidos llegan al máximo del día
            config.GetDay(2).maxOrderSize = 3;
            SimDriver d = SimDriver.AtDay(2, config);

            d.BakeBatch();
            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Queue.Count > 0; }, 60f));
            Assert.AreEqual(3, d.Sim.Queue[0].order.Count);

            d.WalkTo(StationType.Vitrina);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.Order); }, 3f));
            Assert.AreEqual(3, d.Sim.VitrinaCount("shokupan"), "El pedido completo sale de la vitrina");

            d.WalkTo(StationType.Counter);
            d.Stand(2.8f);
            Assert.IsTrue(d.HasCarried(ItemKind.Order), "3 artículos tardan 3 s");
            d.Stand(0.8f);
            Assert.IsNull(d.Carried);
            Assert.AreEqual(3, d.Sim.Stats.sales);
        }

        [Test]
        public void Vip_PaysDouble_AndWaitsThirtySeconds()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.rules.vipFirstDay = 1;
            config.rules.vipChance = 1f;
            SimDriver d = SimDriver.AtDay(2, config);

            d.BakeBatch();
            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Queue.Count > 0; }, 60f));
            Customer vip = d.Sim.Queue[0];
            Assert.IsTrue(vip.vip);
            Assert.AreEqual(30f, vip.patienceMax, 0.01f);

            d.ServeOne();
            Assert.AreEqual(2, d.Sim.Stats.sales, "El VIP paga el doble");
        }

        [Test]
        public void OrderGoesBackToTheVitrina_WhenTheCustomerLeaves()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.GetDay(2).customers = 1;
            SimDriver d = SimDriver.AtDay(2, config);

            d.BakeBatch();
            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Queue.Count == 1; }, 60f));
            d.WalkTo(StationType.Vitrina);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.Order); }, 3f));
            Assert.AreEqual(5, d.Sim.VitrinaCount("shokupan"));

            d.StepAway();
            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Stats.lost == 1; }, 90f));

            d.Use(StationType.Vitrina, 0.4f);
            Assert.IsNull(d.Carried);
            Assert.AreEqual(6, d.Sim.VitrinaCount("shokupan"));
        }

        [Test]
        public void NewRecipeDay_ShowsAWindow_AndItsFirstOrderWaitsWithoutLimit()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 7);
            save.day = 3;
            var sim = new GameSim(config, KitchenLayout.CreateDefault(), save, null);
            sim.Resume();

            Assert.AreEqual(1, sim.PendingNews.Count);
            Assert.AreEqual(NewsKind.NewRecipe, sim.PendingNews[0].kind);
            Assert.AreEqual("tamago", sim.PendingNews[0].recipeId);
            Assert.IsTrue(sim.IsPaused, "El día no corre mientras la ventana está abierta");

            sim.Tick(1f, Vec2.Zero);
            Assert.AreEqual(0f, sim.PhaseTime, 0.0001f);

            sim.DismissNews();
            Assert.IsFalse(sim.IsPaused);

            // Sin atender a nadie: el primer cliente que pide la receta nueva nunca se va.
            Customer patient = null;
            for (int i = 0; i < 6000 && sim.Phase != Phase.Failed; i++)
            {
                sim.Tick(SimDriver.Dt, Vec2.Zero);
                foreach (Customer c in sim.Queue)
                    if (c.infinitePatience) patient = c;
            }
            Assert.IsNotNull(patient);
            Assert.IsTrue(patient.order.Contains("tamago"));
            Assert.AreEqual(CustomerStatus.Waiting, patient.status);
        }

        [Test]
        public void VipDay_ShowsAWindow_AndTheFirstVipWaitsWithoutLimit()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 7);
            save.day = 4;
            var sim = new GameSim(config, KitchenLayout.CreateDefault(), save, null);
            sim.Resume();

            Assert.AreEqual(1, sim.PendingNews.Count);
            Assert.AreEqual(NewsKind.Vip, sim.PendingNews[0].kind);
            sim.DismissAllNews();

            Customer firstVip = null;
            for (int i = 0; i < 6000 && sim.Phase != Phase.Failed && firstVip == null; i++)
            {
                sim.Tick(SimDriver.Dt, Vec2.Zero);
                foreach (Customer c in sim.Queue)
                    if (c.vip) firstVip = c;
            }
            Assert.IsNotNull(firstVip, "El día del VIP siempre viene al menos uno");
            Assert.IsTrue(firstVip.infinitePatience);
        }

        [Test]
        public void OrderSize_FollowsTheDayTable()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.rules.extraItemChance = 1f;

            foreach (int day in new[] { 1, 4, 5, 9, 10, 14 })
            {
                SaveState save = SaveState.NewGame(config, 99);
                save.day = day;
                var sim = new GameSim(config, KitchenLayout.CreateDefault(), save, null);
                sim.Resume();
                sim.DismissAllNews();

                int expected = day < 5 ? 1 : (day < 10 ? 2 : 3);
                int max = 0;
                for (int i = 0; i < 4000 && sim.Phase != Phase.Failed; i++)
                {
                    sim.Tick(SimDriver.Dt, Vec2.Zero);
                    foreach (Customer c in sim.Queue) max = System.Math.Max(max, c.order.Count);
                }
                Assert.AreEqual(expected, max, "Día " + day);
            }
        }
    }
}
