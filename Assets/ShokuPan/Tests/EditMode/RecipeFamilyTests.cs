using System;
using NUnit.Framework;
using ShokuPan.Core;

namespace ShokuPan.Tests
{
    /// <summary>
    /// Días 11 a 21 (decisiones del 5 dic 2026): mesas de moldeado por familia, puesto de matcha al
    /// amasar, plancha con el relleno aparte y el familiar (1 familiar y 2 Shokupan por masa).
    /// </summary>
    [TestFixture]
    public class RecipeFamilyTests
    {
        const int Panes = 0;
        const int Sandos = 1;
        const int Rellenos = 2;
        const int Plancha = 3;

        static SimDriver Start(int day, Action<SaveState> setup = null)
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 777);
            save.day = day;
            save.traysTotal = 3;
            save.AddStock("masa", 6 - save.GetStock("masa"));
            if (setup != null) setup(save);
            return new SimDriver(config, save);
        }

        // ------------------------------------------------------------------
        // Mesas por familia
        // ------------------------------------------------------------------

        [Test]
        public void Stations_ArriveWithTheirFirstRecipe()
        {
            SimDriver d = Start(4);
            Assert.IsTrue(d.Station(StationType.Shaping, Panes).unlocked);
            Assert.IsTrue(d.Station(StationType.Shaping, Sandos).unlocked);
            Assert.IsFalse(d.Station(StationType.Shaping, Rellenos).unlocked, "Rellenos llega con la Canela, el día 5");
            Assert.IsFalse(d.Station(StationType.Shaping, Plancha).unlocked);
            Assert.IsFalse(d.Station(StationType.Kneading, 1).unlocked, "El puesto de matcha llega el día 11");
            Assert.IsFalse(d.Station(StationType.Griddle).unlocked, "La plancha llega el día 13");

            d.Use(StationType.Shaping, 0.5f, Rellenos);
            Assert.AreEqual(BlockReason.RecipeLocked, d.Sim.Player.block);

            d = Start(13);
            for (int i = 0; i < d.Sim.Stations.Count; i++)
                Assert.IsTrue(d.Sim.Stations[i].unlocked, d.Sim.Stations[i].type + " " + d.Sim.Stations[i].place.index);
        }

        [Test]
        public void RellenosBoard_MakesWhatTheQueueAsksFor()
        {
            SimDriver d = Start(9, delegate (SaveState s)
            {
                s.AddStock("canela", 2);
                s.AddStock("anko", 2);
                s.AddStock("mozzarella", 2);
            });

            d.AddCustomer("queso");
            d.FermentToHand();
            d.ShapeAt(Rellenos);
            Assert.AreEqual("queso", d.Carried.recipeId, "Hace la receta de su familia que más falta");
            Assert.AreEqual(1, d.Sim.GetStock("mozzarella"), "Ahí se gasta el relleno");
            Assert.AreEqual(2, d.Sim.GetStock("canela"));

            d.Use(StationType.Trash, 0.6f);
            d.AddCustomer("anko");
            d.FermentToHand();
            d.ShapeAt(Rellenos);
            Assert.AreEqual("anko", d.Carried.recipeId);
        }

        [Test]
        public void Board_SkipsRecipesWithoutFilling()
        {
            SimDriver d = Start(9, delegate (SaveState s) { s.AddStock("canela", 1); });
            d.AddCustomer("queso");   // sin mozzarella no se puede

            d.FermentToHand();
            d.ShapeAt(Rellenos);
            Assert.AreEqual("canela", d.Carried.recipeId);
            Assert.AreEqual(0, d.Sim.GetStock("canela"));

            d.Use(StationType.Trash, 0.6f);
            d.FermentToHand();
            d.Use(StationType.Shaping, 0.5f, Rellenos);
            Assert.AreEqual(BlockReason.NoFilling, d.Sim.Player.block);
            Assert.IsTrue(d.HasCarried(ItemKind.FermentedDough));
        }

        [Test]
        public void ShapingBoard_SwapsDoughForTheReadyTray()
        {
            SimDriver d = Start(2);
            d.FermentToHand();
            d.WalkTo(StationType.Shaping, Panes);
            SlotState board = d.Slot(StationType.Shaping);
            Assert.IsTrue(d.StandUntil(delegate { return board.ring == RingState.Ready; }, 6f));
            d.StepAway();   // la bandeja moldeada queda en la mesa
            Assert.AreEqual(RingState.Ready, board.ring);

            d.FermentToHand();
            d.Use(StationType.Shaping, 0.4f, Panes);
            Assert.IsTrue(d.HasCarried(ItemKind.RawTray), "Sale con la bandeja moldeada");
            Assert.AreEqual(RingState.Filling, board.ring, "La masa nueva queda en la mesa");

            // Se termina de moldear al volver con las manos libres.
            d.Use(StationType.Oven, 0.4f);
            d.WalkTo(StationType.Shaping, Panes);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.RawTray); }, 6f));
        }

        // ------------------------------------------------------------------
        // Matcha
        // ------------------------------------------------------------------

        [Test]
        public void MatchaPuesto_MakesGreenDough_ThatOnlyThePanesBoardTakes()
        {
            SimDriver d = Start(11, delegate (SaveState s) { s.AddStock("matcha", 1); });
            int puesto = d.Sim.Layout.FindStation(StationType.Kneading, 1);
            Assert.IsTrue(d.Sim.StationNeedsGuide(puesto), "La flecha guía el primer uso del puesto nuevo");

            d.Knead(1);
            Assert.AreEqual("matcha", d.Carried.doughId);
            Assert.AreEqual(5, d.Sim.GetStock("masa"), "Gasta masa...");
            Assert.AreEqual(0, d.Sim.GetStock("matcha"), "...y matcha");
            Assert.IsFalse(d.Sim.StationNeedsGuide(puesto));

            d.WalkTo(StationType.Fermenter);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.FermentedDough); }, 20f));
            Assert.AreEqual("matcha", d.Carried.doughId);

            d.Use(StationType.Shaping, 0.5f, Sandos);
            Assert.AreEqual(BlockReason.WrongDough, d.Sim.Player.block);

            d.ShapeAt(Panes);
            Assert.AreEqual("matcha", d.Carried.recipeId);
        }

        [Test]
        public void MatchaPuesto_NeedsMatcha()
        {
            SimDriver d = Start(11);
            d.Use(StationType.Kneading, 0.5f, 1);
            Assert.AreEqual(BlockReason.NoDoughIngredient, d.Sim.Player.block);
            Assert.AreEqual(6, d.Sim.GetStock("masa"));
            Assert.AreEqual(RingState.Hidden, d.Station(StationType.Kneading, 1).slots[0].ring);
        }

        [Test]
        public void PlainDough_NeverBecomesMatcha()
        {
            SimDriver d = Start(11, delegate (SaveState s) { s.AddStock("matcha", 3); });
            d.AddCustomer("matcha");
            d.FermentToHand(0);
            d.ShapeAt(Panes);
            Assert.AreEqual("shokupan", d.Carried.recipeId);
            Assert.AreEqual(3, d.Sim.GetStock("matcha"));
        }

        // ------------------------------------------------------------------
        // Familiar
        // ------------------------------------------------------------------

        [Test]
        public void Familiar_GivesOneFamiliarAndTwoShokupan()
        {
            SimDriver d = Start(21);
            d.AddCustomer("familiar");
            d.FermentToHand();
            d.ShapeAt(Panes);

            Item tray = d.Carried;
            Assert.AreEqual("familiar", tray.recipeId);
            Assert.AreEqual(1, tray.count, "El molde usa 4 de las 6 porciones");
            Assert.AreEqual("shokupan", tray.sideRecipeId);
            Assert.AreEqual(2, tray.sideCount, "Las otras 2 salen como Shokupan");

            d.BakeCarriedAndStock();
            Assert.AreEqual(1, d.Sim.VitrinaCount("familiar"));
            Assert.AreEqual(2, d.Sim.VitrinaCount("shokupan"));
            Assert.AreEqual(1, d.Sim.TraysDirty);
        }

        // ------------------------------------------------------------------
        // Plancha
        // ------------------------------------------------------------------

        [Test]
        public void Griddle_CooksTheFilling_ThatWaitsAtThePlanchaBoardForTheDough()
        {
            SimDriver d = Start(13, delegate (SaveState s) { s.AddStock("chorizo", 1); });
            int griddle = d.Sim.FindStation(StationType.Griddle);
            Assert.IsTrue(d.Sim.StationNeedsGuide(griddle));

            d.Use(StationType.Griddle, 0.4f);
            SlotState slot = d.Slot(StationType.Griddle);
            Assert.AreEqual(RingState.Filling, slot.ring);
            Assert.AreEqual(ItemKind.CookedFilling, slot.content.kind);
            Assert.AreEqual("shoripan", slot.content.recipeId);
            Assert.AreEqual(0, d.Sim.GetStock("chorizo"), "El chorizo sale de la despensa al ponerlo en la plancha");
            Assert.IsNull(d.Carried);

            d.StepAway();
            float start = d.Sim.DayTime;
            Assert.IsTrue(d.StandUntil(delegate { return slot.ring == RingState.Ready; }, 8f));
            Assert.Less(d.Sim.DayTime - start, 5.5f, "La plancha tarda 5 s");

            d.WalkTo(StationType.Griddle);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.CookedFilling); }, 2f));

            d.Use(StationType.Shaping, 0.5f, Sandos);
            Assert.AreEqual(BlockReason.WrongItem, d.Sim.Player.block, "El chorizo va a la mesa de la Plancha");

            d.Use(StationType.Shaping, 0.4f, Plancha);
            Assert.IsNull(d.Carried);
            Assert.AreEqual(1, d.Station(StationType.Shaping, Plancha).deposits.Count);
            Assert.IsFalse(d.Sim.StationNeedsGuide(griddle), "Ya se usó la plancha");

            d.FermentToHand();
            d.ShapeAt(Plancha);
            Assert.AreEqual("shoripan", d.Carried.recipeId);
            Assert.AreEqual(0, d.Station(StationType.Shaping, Plancha).deposits.Count, "El relleno se gasta al moldear");
        }

        [Test]
        public void PlanchaBoard_WithoutTheFilling_AsksForIt()
        {
            SimDriver d = Start(13, delegate (SaveState s) { s.AddStock("chorizo", 1); });
            d.FermentToHand();
            d.Use(StationType.Shaping, 0.5f, Plancha);
            Assert.AreEqual(BlockReason.NeedGriddleFilling, d.Sim.Player.block);
            Assert.IsTrue(d.HasCarried(ItemKind.FermentedDough));
        }

        [Test]
        public void Griddle_BurnsTheFilling_WhenLeftTooLong()
        {
            SimDriver d = Start(13, delegate (SaveState s) { s.AddStock("chorizo", 1); });
            d.Use(StationType.Griddle, 0.4f);
            d.StepAway();
            SlotState slot = d.Slot(StationType.Griddle);
            Assert.IsTrue(d.StandUntil(delegate { return slot.ring == RingState.Spoiled; }, 25f), "5 s + 10 verdes + 5 rojos");
            Assert.AreEqual(ItemKind.BurntFilling, slot.content.kind);

            d.WalkTo(StationType.Griddle);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.BurntFilling); }, 2f));
            d.Use(StationType.Trash, 0.6f);
            Assert.IsNull(d.Carried);
        }

        [Test]
        public void Griddle_WithoutRawFilling_SaysSo()
        {
            SimDriver d = Start(13);
            d.Use(StationType.Griddle, 0.5f);
            Assert.AreEqual(BlockReason.NoFilling, d.Sim.Player.block);
            Assert.AreEqual(RingState.Hidden, d.Slot(StationType.Griddle).ring);
        }

        [Test]
        public void PlanchaDoble_CooksTwoFillingsAtOnce()
        {
            SimDriver d = Start(13, delegate (SaveState s)
            {
                s.upgrades.Add("plancha_doble");
                s.AddStock("chorizo", 2);
            });
            StationState griddle = d.Station(StationType.Griddle);
            Assert.AreEqual(2, griddle.slots.Count);

            d.Use(StationType.Griddle, 0.6f);
            Assert.AreEqual(2, griddle.CountSlots(RingState.Filling));
            Assert.AreEqual(0, d.Sim.GetStock("chorizo"));
        }

        [Test]
        public void PlanchaDoble_IsSoldFromTheClosingBeforeDay13()
        {
            GameConfig config = GameConfig.CreateDefault();
            foreach (int day in new[] { 12, 13 })
            {
                SaveState save = SaveState.NewGame(config, 1);
                save.day = day;          // en el cierre, Save.day ya es el día que viene
                save.coins = 50;
                save.pendingShop = true;
                var sim = new GameSim(config, KitchenLayout.CreateDefault(), save, null);
                sim.Resume();
                Assert.AreEqual(Phase.Closing, sim.Phase);
                Assert.AreEqual(day < 13 ? ShopBlock.Unavailable : ShopBlock.None, sim.CanBuyUpgrade("plancha_doble"), "Día " + day);
            }
        }

        [Test]
        public void Shop_OffersMatchaAndGriddleFillings()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1);
            save.day = 13;
            save.pendingShop = true;
            var sim = new GameSim(config, KitchenLayout.CreateDefault(), save, null);
            sim.Resume();

            var ids = new System.Collections.Generic.List<string>();
            foreach (IngredientDef ing in sim.ShopIngredients()) ids.Add(ing.id);
            Assert.IsTrue(ids.Contains("matcha"));
            Assert.IsTrue(ids.Contains("chorizo"));
            Assert.IsFalse(ids.Contains("chuleta"), "La chuleta llega con el Katsu, el día 15");
        }

        [Test]
        public void Phone_BuysTheGriddleFillingAWaitingCustomerNeeds()
        {
            SimDriver d = Start(13, delegate (SaveState s) { s.coins = 20; });
            d.AddCustomer("shoripan");
            Assert.AreEqual("chorizo", d.Sim.NextUrgentIngredient().id);

            d.Use(StationType.Phone, 3.6f);
            Assert.AreEqual(1, d.Sim.GetStock("chorizo"));
            Assert.AreEqual(16, d.Sim.Coins);
        }
    }
}
