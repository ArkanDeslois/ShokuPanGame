using System.Collections.Generic;
using NUnit.Framework;
using ShokuPan.Core;

namespace ShokuPan.Tests
{
    /// <summary>Cierre del día, estrellas, compras, fiado, mejoras y guardado (GDD: "Economía", "Mejoras y skills").</summary>
    [TestFixture]
    public class DayFlowTests
    {
        static SimDriver ClosedDayOne()
        {
            var d = new SimDriver();
            d.PlayDayWithBot();
            Assert.AreEqual(Phase.Closing, d.Sim.Phase);
            return d;
        }

        [Test]
        public void DefaultData_MatchesTheGddTables()
        {
            GameConfig config = GameConfig.CreateDefault();

            Assert.AreEqual(11, config.recipes.Count);
            Assert.AreEqual(1, config.UnlockedRecipes(1).Count);
            Assert.AreEqual("shokupan", config.UnlockedRecipes(1)[0].id);
            Assert.AreEqual(2, config.UnlockedRecipes(3).Count);
            Assert.AreEqual(3, config.UnlockedRecipes(5).Count);
            Assert.AreEqual("canela", config.UnlockedRecipes(5)[2].id);

            Assert.AreEqual(4, config.GetRecipe("tamago").price);
            Assert.AreEqual(3, config.GetRecipe("canela").price);
            Assert.AreEqual(2, config.GetIngredient("masa").cost);
            Assert.AreEqual(1, config.GetIngredient("canela").cost);

            int[] customers = { 5, 8, 9, 10, 10, 11, 12, 12, 13, 14 };
            for (int day = 1; day <= 10; day++)
                Assert.AreEqual(customers[day - 1], config.GetDay(day).customers, "Día " + day);
            Assert.AreEqual(60f, config.GetDay(5).normalPatience, 0.01f);
            Assert.AreEqual(45f, config.GetDay(6).normalPatience, 0.01f);
            Assert.AreEqual(21, config.LastDefinedDay, "La tabla llega hasta el familiar");
            Assert.AreEqual(config.GetDay(21).customers, config.GetDay(25).customers, "Pasada la tabla se repite la última fila");

            // Una receta nueva cada dos días hasta el 21, todas activas, cada una en una familia que existe.
            Assert.AreEqual(11, config.EnabledRecipes().Count);
            int[] unlocks = { 1, 3, 5, 7, 9, 11, 13, 15, 17, 19, 21 };
            for (int i = 0; i < unlocks.Length; i++)
            {
                RecipeDef recipe = config.EnabledRecipes()[i];
                Assert.AreEqual(unlocks[i], recipe.unlockDay, recipe.name);
                Assert.IsNotNull(config.GetFamily(recipe.family), recipe.name + " no tiene familia");
                if (!string.IsNullOrEmpty(recipe.fillingId))
                    Assert.IsNotNull(config.GetIngredient(recipe.fillingId), recipe.name + " usa un relleno que no existe");
            }
            Assert.AreEqual(4, config.families.Count);
            Assert.AreEqual("matcha", config.GetRecipe("matcha").doughId);
            Assert.IsTrue(config.GetRecipe("shoripan").griddleFilling);
            Assert.AreEqual(4, config.GetRecipe("familiar").portions);
            Assert.AreEqual(13, config.GetUpgrade("plancha_doble").minDay);

            Assert.AreEqual(5f, config.GetStation(StationType.Kneading).seconds, 0.01f);
            Assert.AreEqual(10f, config.GetStation(StationType.Oven).seconds, 0.01f);
            Assert.AreEqual(9, config.upgrades.Count);
            Assert.AreEqual(4, config.skills.Count);
        }

        [Test]
        public void Layout_ZonesDoNotOverlap_AndAreReachable()
        {
            KitchenLayout layout = KitchenLayout.CreateDefault();
            for (int i = 0; i < layout.stations.Count; i++)
            {
                RectF a = layout.stations[i].zone;
                Vec2 center = layout.walkArea.Clamp(a.Center);
                Assert.AreEqual(i, layout.StationAt(center), "El centro de la zona " + layout.stations[i].type + " pertenece a otra estación");

                for (int k = i + 1; k < layout.stations.Count; k++)
                {
                    RectF b = layout.stations[k].zone;
                    bool overlap = a.xMin < b.xMax - 0.001f && b.xMin < a.xMax - 0.001f
                                   && a.yMin < b.yMax - 0.001f && b.yMin < a.yMax - 0.001f;
                    Assert.IsFalse(overlap, layout.stations[i].type + " y " + layout.stations[k].type + " se pisan");
                }
            }
            Assert.AreEqual(-1, layout.StationAt(layout.playerStart));
            Assert.AreEqual(4, layout.queueSpots.Count);
        }

        [Test]
        public void Bot_PassesDayOne_WithThreeStars()
        {
            SimDriver d = ClosedDayOne();
            DayResult result = d.Sim.LastResult;

            Assert.IsTrue(result.passed);
            Assert.AreEqual(5, result.served);
            Assert.AreEqual(0, result.lost);
            Assert.AreEqual(3, result.stars);
            Assert.AreEqual(5, result.sales);
            Assert.AreEqual(3, result.bonus, "0 clientes perdidos: 3 estrellas y bono de 3 monedas");
            Assert.AreEqual(2, d.Sim.Day, "Tras el cierre toca el día 2");
            Assert.AreEqual(result.earnings, d.Sim.Coins);
            Assert.AreEqual(3, d.Sim.Save.stars);
            Assert.AreEqual(0, d.Sim.Save.traysDirty, "El bot friega antes de cerrar la caja");
        }

        [Test]
        public void Closing_DiscardsLeftoverBread_KeepsIngredients_AndUnwashedTraysStayDirty()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.GetDay(2).customers = 1;
            SimDriver d = SimDriver.AtDay(2, config, 4);

            d.BakeBatch();
            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Queue.Count == 1; }, 60f));
            d.ServeOne();
            Assert.AreEqual(Phase.Cleanup, d.Sim.Phase, "El día termina cuando se va el último cliente");

            // Justo después de la última entrega la caja no cierra sola.
            d.Stand(2f);
            Assert.AreEqual(Phase.Cleanup, d.Sim.Phase);
            d.Stand(3f);
            Assert.AreEqual(Phase.Closing, d.Sim.Phase);

            Assert.AreEqual(5, d.Sim.LastResult.leftoverBreads);
            Assert.AreEqual(0, d.Sim.VitrinaTotal, "Los panes que sobran no se guardan");
            Assert.AreEqual(3, d.Sim.GetStock("masa"), "Los ingredientes sin usar sí");
            Assert.AreEqual(1, d.Sim.Save.traysDirty);
            Assert.AreEqual(3, d.Sim.LastResult.stars);
            Assert.AreEqual(5, d.Sim.Coins, "1 de venta + 1 de propina + 3 de bono");

            d.Sim.FinishClosing();
            d.Sim.DismissAllNews();
            Assert.AreEqual(3, d.Sim.Day);
            Assert.AreEqual(0, d.Sim.TraysClean, "La bandeja sin fregar amanece sucia");
            Assert.AreEqual(1, d.Sim.TraysDirty);
        }

        [Test]
        public void Stars_DependOnLostCustomers()
        {
            // Cuatro clientes bien separados: se deja ir a los primeros y el bot atiende al resto.
            foreach (int toLose in new[] { 1, 3 })
            {
                GameConfig config = GameConfig.CreateDefault();
                config.GetDay(2).customers = 4;
                config.rules.arrivalJitter = 0f;
                SimDriver d = SimDriver.AtDay(2, config);
                d.BakeBatch();

                Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Stats.lost >= toLose; }, 400f), "Perdidos: " + toLose);
                d.PlayDayWithBot();

                DayResult result = d.Sim.LastResult;
                Assert.AreEqual(Phase.Closing, d.Sim.Phase, "Perdidos: " + toLose);
                Assert.AreEqual(toLose, result.lost);
                Assert.IsTrue(result.passed);
                Assert.AreEqual(toLose <= 2 ? 2 : 0, result.stars, "Perdidos: " + toLose);
                Assert.AreEqual(0, result.bonus, "El bono es solo para 3 estrellas");
                // Cada cliente perdido resta 1 moneda de las ganancias del día, sin llegar a generar deuda.
                Assert.AreEqual(System.Math.Max(0, result.sales + result.tips - toLose), result.earnings);
            }
        }

        [Test]
        public void Shop_SellsIngredientsOnCredit_ButNotUpgrades()
        {
            SimDriver d = ClosedDayOne();
            GameSim sim = d.Sim;
            int coins = sim.Coins;
            int doughBefore = sim.GetStock("masa");

            int bought = 0;
            while (sim.BuyIngredient("masa")) bought++;

            Assert.AreEqual((coins + 10) / 2, bought, "Se puede fiar hasta 10 monedas de deuda");
            Assert.AreEqual(coins - bought * 2, sim.Coins);
            Assert.Less(sim.Coins, 0);
            Assert.AreEqual(doughBefore + bought, sim.GetStock("masa"));
            Assert.AreEqual(ShopBlock.NoCredit, sim.CanBuyIngredient("masa"));
            Assert.AreEqual(ShopBlock.InDebt, sim.CanBuyUpgrade("segunda_bandeja"), "Con deuda no se compran mejoras");

            sim.ResetPurchases();
            Assert.AreEqual(coins, sim.Coins);
            Assert.AreEqual(doughBefore, sim.GetStock("masa"));
            Assert.AreEqual(ShopBlock.None, sim.CanBuyUpgrade("segunda_bandeja"));
        }

        [Test]
        public void Shop_AllowsOneUpgradePerDay_AndItIsThereNextMorning()
        {
            SimDriver d = ClosedDayOne();
            GameSim sim = d.Sim;
            sim.Save.coins = 40;

            Assert.AreEqual(ShopBlock.MissingRequirement, sim.CanBuyUpgrade("tercera_bandeja"));
            Assert.AreEqual(ShopBlock.Unavailable, sim.CanBuyUpgrade("plancha_doble"), "La plancha queda para después");

            Assert.IsTrue(sim.BuyUpgrade("segunda_bandeja"));
            Assert.AreEqual(35, sim.Coins);
            Assert.AreEqual(ShopBlock.DailyLimit, sim.CanBuyUpgrade("amasadora"));
            Assert.AreEqual(ShopBlock.AlreadyOwned, sim.CanBuyUpgrade("segunda_bandeja"));

            sim.FinishClosing();
            sim.DismissAllNews();
            Assert.AreEqual(2, sim.TraysClean);
        }

        [Test]
        public void Shop_OffersTomorrowsFillings()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 5);
            save.day = 3;            // cierre del día 2: mañana llega el Tamago sando
            save.pendingShop = true;
            var sim = new GameSim(config, KitchenLayout.CreateDefault(), save, null);
            sim.Resume();

            Assert.AreEqual(Phase.Closing, sim.Phase);
            List<IngredientDef> offered = sim.ShopIngredients();
            Assert.AreEqual(2, offered.Count);
            Assert.AreEqual("masa", offered[0].id);
            Assert.AreEqual("huevo", offered[1].id);
        }

        [Test]
        public void Skills_AreBoughtWithStars()
        {
            SimDriver d = ClosedDayOne();
            GameSim sim = d.Sim;
            Assert.AreEqual(3, sim.Save.stars);

            Assert.AreEqual(ShopBlock.NotEnoughStars, sim.CanBuySkill("sonrisa"));
            Assert.AreEqual(ShopBlock.Unavailable, sim.CanBuySkill("manos_grandes"));
            Assert.IsTrue(sim.BuySkill("pies_ligeros"));
            Assert.AreEqual(0, sim.Save.stars);

            sim.FinishClosing();
            sim.DismissAllNews();
            Assert.AreEqual(1.15f, sim.SpeedMultiplier, 0.001f);
        }

        [Test]
        public void Amasadora_KneadsWithoutThePlayer()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1);
            save.upgrades.Add("amasadora");
            var d = new SimDriver(config, save);
            Assert.IsTrue(d.Sim.PassiveKneading);

            d.Use(StationType.Kneading, 0.4f);   // la enciende
            d.StepAway();
            SlotState slot = d.Slot(StationType.Kneading);
            Assert.IsTrue(d.StandUntil(delegate { return slot.ring == RingState.Ready; }, 8f));

            d.Stand(20f);
            Assert.AreEqual(RingState.Ready, slot.ring, "La masa amasada espera sin echarse a perder");

            d.Knead();
            Assert.IsTrue(d.HasCarried(ItemKind.Dough));
        }

        [Test]
        public void Upgrades_ChangeTheKitchen()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1);
            save.upgrades.Add("vitrina_grande");
            save.upgrades.Add("fermentadora_doble");
            save.upgrades.Add("segundo_horno");
            save.upgrades.Add("banca_espera");
            save.skills.Add("buen_ojo");
            save.skills.Add("sonrisa");
            save.day = 2;
            var d = new SimDriver(config, save);

            Assert.AreEqual(18, d.Sim.VitrinaCapacity);
            Assert.AreEqual(2, d.Station(StationType.Fermenter).slots.Count);
            Assert.AreEqual(2, d.Station(StationType.Oven).slots.Count);
            Assert.AreEqual(15f, d.Sim.ReadyWindow, 0.001f);
            Assert.AreEqual(2, d.Sim.TipCoins);

            d.Stand(33f);
            Assert.AreEqual(1, d.Sim.Queue.Count);
            Assert.AreEqual(70f, d.Sim.Queue[0].patienceMax, 0.01f, "La banca da 10 s más de paciencia");
        }

        [Test]
        public void RobotLavaplatos_WashesAlone()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1);
            save.upgrades.Add("robot_lavaplatos");
            save.traysTotal = 2;
            save.traysDirty = 2;
            var d = new SimDriver(config, save);

            Assert.AreEqual(0, d.Sim.TraysClean);
            d.Stand(3.2f);
            Assert.AreEqual(1, d.Sim.TraysClean);
            d.Stand(3.2f);
            Assert.AreEqual(2, d.Sim.TraysClean);
        }

        [Test]
        public void Save_ClonesAreIndependent()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState a = SaveState.NewGame(config, 3);
            a.upgrades.Add("amasadora");
            SaveState b = a.Clone();

            b.coins = 99;
            b.AddStock("masa", 5);
            b.upgrades.Add("segunda_bandeja");

            Assert.AreEqual(0, a.coins);
            Assert.AreEqual(2, a.GetStock("masa"));
            Assert.AreEqual(1, a.upgrades.Count);
            Assert.AreEqual(7, b.GetStock("masa"));
        }

        [Test]
        public void ClosingAsksToSave_WithTheShopPending_AndAgainWhenItIsConfirmed()
        {
            var d = new SimDriver();
            int saves = 0;
            bool pendingAtFirstSave = false;
            d.Sim.SaveRequested = delegate
            {
                saves++;
                if (saves == 1) pendingAtFirstSave = d.Sim.Save.pendingShop;
            };

            d.PlayDayWithBot();
            Assert.AreEqual(1, saves);
            Assert.IsTrue(pendingAtFirstSave);

            // Una partida cargada en ese punto vuelve a la tienda del cierre.
            var resumed = new GameSim(d.Sim.Config, d.Sim.Layout, d.Sim.Save.Clone(), d.Sim.NightSnapshot.Clone());
            resumed.Resume();
            Assert.AreEqual(Phase.Closing, resumed.Phase);
            Assert.IsTrue(resumed.ShopOnly);

            d.Sim.FinishClosing();
            Assert.AreEqual(2, saves, "Guardado al terminar cada cierre");
            Assert.IsFalse(d.Sim.Save.pendingShop);
        }

        [Test]
        public void Bot_PlaysTheFirstFiveDays_WithoutRepeatingAny()
        {
            List<BalanceDayReport> reports = BalanceSimulator.Run(
                GameConfig.CreateDefault(), KitchenLayout.CreateDefault(), 5, 1234, 0f);
            TestContext.WriteLine(BalanceSimulator.Format(reports));

            Assert.AreEqual(5, reports.Count);
            for (int i = 0; i < reports.Count; i++)
            {
                Assert.IsTrue(reports[i].passed, "Día " + reports[i].day);
                Assert.AreEqual(1, reports[i].attempts, "Día " + reports[i].day);
            }
        }

        [Test]
        public void Bot_PlaysTwentyOneDays_WithoutGettingStuck()
        {
            List<BalanceDayReport> reports = BalanceSimulator.Run(
                GameConfig.CreateDefault(), KitchenLayout.CreateDefault(), 21, 77, 0.6f);
            TestContext.WriteLine(BalanceSimulator.Format(reports));

            Assert.AreEqual(21, reports.Count, "El bot debe llegar al día 21 (repitiendo días si hace falta)");
            for (int i = 0; i < reports.Count; i++)
            {
                Assert.IsTrue(reports[i].passed, "Día " + reports[i].day + " no se pudo superar");
                Assert.Less(reports[i].seconds, 600f, "Día " + reports[i].day + " se quedó atascado");
            }
        }
    }
}
