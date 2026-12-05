using NUnit.Framework;
using ShokuPan.Core;

namespace ShokuPan.Tests
{
    /// <summary>Cadena de producción y anillo de tres estados (GDD: "Controles y verbo único", "Estaciones").</summary>
    [TestFixture]
    public class StationTests
    {
        [Test]
        public void Kneading_TakesFiveSeconds_AndSpendsOneDough()
        {
            var d = new SimDriver();
            Assert.AreEqual(2, d.Sim.GetStock("masa"), "El día 1 empieza con ingredientes para 2 masas");

            d.WalkTo(StationType.Kneading);
            d.Stand(0.3f);
            Assert.AreEqual(RingState.Filling, d.Slot(StationType.Kneading).ring);
            Assert.AreEqual(1, d.Sim.GetStock("masa"));

            d.Stand(4.3f);
            Assert.IsNull(d.Carried, "A los 4.6 s todavía está amasando");

            d.Stand(1.2f);
            Assert.IsTrue(d.HasCarried(ItemKind.Dough));
            Assert.AreEqual(RingState.Hidden, d.Slot(StationType.Kneading).ring);

            d.Stand(2f);
            Assert.AreEqual(1, d.Sim.GetStock("masa"), "Con la masa en la mano no empieza otra");
        }

        [Test]
        public void ActiveWork_PausesWhenThePlayerLeaves()
        {
            var d = new SimDriver();
            d.Use(StationType.Kneading, 2.5f);
            float progress = d.Slot(StationType.Kneading).t;
            Assert.Greater(progress, 1.5f);

            d.StepAway();
            d.Stand(6f);
            Assert.AreEqual(progress, d.Slot(StationType.Kneading).t, 0.001f, "El progreso se pausa: ni se pierde ni avanza");
            Assert.AreEqual(RingState.Filling, d.Slot(StationType.Kneading).ring);

            d.Knead();
            Assert.IsTrue(d.HasCarried(ItemKind.Dough));
        }

        [Test]
        public void WalkingPastAStation_DoesNotActivateIt()
        {
            var d = new SimDriver();
            // Cruza la zona de amasado sin detenerse.
            StationPlacement kneading = d.Station(StationType.Kneading).place;
            d.WalkTo(d.Sim.Layout.walkArea.Clamp(kneading.zone.Center));
            d.StepAway();
            Assert.AreEqual(RingState.Hidden, d.Slot(StationType.Kneading).ring);
            Assert.AreEqual(2, d.Sim.GetStock("masa"));
        }

        [Test]
        public void Fermenter_TenSeconds_ThenGreenTen_ThenRedFive_ThenSpoils()
        {
            var d = new SimDriver();
            d.Knead();
            d.Use(StationType.Fermenter, 0.3f);
            Assert.IsNull(d.Carried, "La masa queda en la fermentadora");

            SlotState slot = d.Slot(StationType.Fermenter);
            Assert.AreEqual(RingState.Filling, slot.ring);
            float deposited = d.Sim.DayTime - slot.t;

            d.StepAway();
            Assert.IsTrue(d.StandUntil(delegate { return slot.ring == RingState.Ready; }, 15f));
            Assert.AreEqual(10f, d.Sim.DayTime - deposited, 0.2f, "Fermenta en 10 s");
            Assert.AreEqual(ItemKind.FermentedDough, slot.content.kind);

            Assert.IsTrue(d.StandUntil(delegate { return slot.ring == RingState.Spoiling; }, 15f));
            Assert.AreEqual(20f, d.Sim.DayTime - deposited, 0.2f, "La ventana verde dura 10 s");

            Assert.IsTrue(d.StandUntil(delegate { return slot.ring == RingState.Spoiled; }, 10f));
            Assert.AreEqual(25f, d.Sim.DayTime - deposited, 0.2f, "El anillo rojo se vacía en 5 s");
            Assert.AreEqual(ItemKind.SpoiledDough, slot.content.kind);

            // El producto perdido estorba hasta que se lleva a la basura.
            d.Use(StationType.Fermenter, 0.3f);
            Assert.IsTrue(d.HasCarried(ItemKind.SpoiledDough));
            Assert.AreEqual(RingState.Hidden, slot.ring);

            d.Use(StationType.Trash, 0.6f);
            Assert.IsNull(d.Carried);
        }

        [Test]
        public void FullChain_PutsSixBreadsInTheVitrina_AndLeavesTheTrayDirty()
        {
            var d = new SimDriver();
            Assert.AreEqual(1, d.Sim.TraysClean, "Empiezas con 1 bandeja");

            d.BakeBatch();

            Assert.AreEqual(6, d.Sim.VitrinaCount("shokupan"), "Una masa rinde 6 panes");
            Assert.AreEqual(0, d.Sim.TraysClean);
            Assert.AreEqual(1, d.Sim.TraysDirty, "Cada bandeja horneada queda sucia");
            Assert.AreEqual(1, d.Sim.GetStock("masa"));
        }

        [Test]
        public void Shaping_NeedsACleanTray_AndTheSinkWorksWithFullHands()
        {
            var d = new SimDriver();
            d.BakeBatch();   // la única bandeja queda sucia

            d.Knead();
            d.WalkTo(StationType.Fermenter);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.FermentedDough); }, 20f));

            d.Use(StationType.Shaping, 0.5f);
            Assert.AreEqual(BlockReason.NoCleanTray, d.Sim.Player.block);
            Assert.IsTrue(d.HasCarried(ItemKind.FermentedDough));

            d.Use(StationType.Sink, 3.5f);   // el fregadero no requiere nada: friega sin soltar la masa
            Assert.AreEqual(1, d.Sim.TraysClean);
            Assert.AreEqual(0, d.Sim.TraysDirty);
            Assert.IsTrue(d.HasCarried(ItemKind.FermentedDough));

            d.WalkTo(StationType.Shaping);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.RawTray); }, 6f));
            Assert.AreEqual(6, d.Carried.count);
            Assert.AreEqual("shokupan", d.Carried.recipeId);
        }

        [Test]
        public void Shaping_ChoosesTheRecipeByWhereYouStand_AndSpendsTheFilling()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1);
            save.day = 3;                    // Tamago sando desbloqueado
            save.AddStock("huevo", 1);
            var d = new SimDriver(config, save);

            d.Knead();
            d.WalkTo(StationType.Fermenter);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.FermentedDough); }, 20f));

            // Puesto 2 = Shokupan Canela, que se desbloquea el día 5.
            d.Use(StationType.Shaping, 0.5f, 2);
            Assert.AreEqual(BlockReason.RecipeLocked, d.Sim.Player.block);

            // Puesto 1 = Tamago sando.
            d.WalkTo(StationType.Shaping, 1);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.RawTray); }, 6f));
            Assert.AreEqual("tamago", d.Carried.recipeId);
            Assert.AreEqual(0, d.Sim.GetStock("huevo"), "El relleno se gasta al moldear");
        }

        [Test]
        public void Shaping_WithoutFilling_IsBlocked()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1);
            save.day = 3;
            var d = new SimDriver(config, save);

            d.Knead();
            d.WalkTo(StationType.Fermenter);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.FermentedDough); }, 20f));

            d.Use(StationType.Shaping, 0.5f, 1);
            Assert.AreEqual(BlockReason.NoFilling, d.Sim.Player.block);
            Assert.IsTrue(d.HasCarried(ItemKind.FermentedDough));
        }

        [Test]
        public void Oven_SwapsARawTrayForTheBakedOne_InOneStop()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1);
            save.traysTotal = 2;
            var d = new SimDriver(config, save);

            d.Knead();
            d.WalkTo(StationType.Fermenter);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.FermentedDough); }, 20f));
            d.WalkTo(StationType.Shaping);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.RawTray); }, 6f));
            d.Use(StationType.Oven, 0.3f);
            Assert.IsNull(d.Carried);

            // Segunda bandeja mientras la primera se hornea.
            d.Knead();
            d.WalkTo(StationType.Fermenter);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.FermentedDough); }, 20f));
            d.WalkTo(StationType.Shaping);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.RawTray); }, 6f));

            d.Use(StationType.Oven, 0.3f);
            Assert.IsTrue(d.HasCarried(ItemKind.BakedTray), "Deja la cruda y sale con la horneada");
            Assert.AreEqual(RingState.Filling, d.Slot(StationType.Oven).ring);
        }

        [Test]
        public void Trash_IsInstant_AndTheTrayComesBackDirty()
        {
            var d = new SimDriver();
            d.Knead();
            d.WalkTo(StationType.Fermenter);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.FermentedDough); }, 20f));
            d.WalkTo(StationType.Shaping);
            Assert.IsTrue(d.StandUntil(delegate { return d.HasCarried(ItemKind.RawTray); }, 6f));

            d.Use(StationType.Trash, 0.6f);
            Assert.IsNull(d.Carried);
            Assert.AreEqual(1, d.Sim.TraysDirty, "La bandeja no se pierde: queda sucia");
            Assert.AreEqual(0, d.Sim.TraysClean);
        }

        [Test]
        public void Vitrina_TakesOnlyWhatFits()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.rules.vitrinaCapacity = 8;
            SaveState save = SaveState.NewGame(config, 1);
            save.traysTotal = 2;
            var d = new SimDriver(config, save);

            d.BakeBatch();
            d.BakeToHand();
            d.Use(StationType.Vitrina, 0.4f);

            Assert.AreEqual(8, d.Sim.VitrinaTotal);
            Assert.IsTrue(d.HasCarried(ItemKind.BakedTray));
            Assert.AreEqual(4, d.Carried.count);
            Assert.AreEqual(BlockReason.VitrinaFull, d.Sim.Player.block);
        }

        [Test]
        public void Vitrina_MakesRoomForAnotherRecipe_WhenFull()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.rules.vitrinaCapacity = 6;
            config.GetDay(3).customers = 0;   // sin clientes: nadie está pidiendo nada
            SaveState save = SaveState.NewGame(config, 1);
            save.day = 3;
            save.traysTotal = 2;
            save.AddStock("huevo", 1);
            var d = new SimDriver(config, save);

            d.BakeBatch(0);
            Assert.AreEqual(6, d.Sim.VitrinaCount("shokupan"));

            // La vitrina está llena de Shokupan; una bandeja de Tamago entra igual.
            d.BakeBatch(1);
            Assert.AreEqual(6, d.Sim.VitrinaCount("tamago"));
            Assert.AreEqual(0, d.Sim.VitrinaCount("shokupan"), "Sale el pan que nadie está pidiendo");
            Assert.AreEqual(6, d.Sim.Stats.discarded);
            Assert.IsNull(d.Carried);
        }

        [Test]
        public void Phone_OffersTheFillingAWaitingCustomerNeeds_BeforeTheDough()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.rules.newRecipeWeights = new[] { 1000f, 1f };   // el día 3 casi todos piden Tamago sando
            config.rules.startingDoughs = 0;
            SaveState save = SaveState.NewGame(config, 1);
            save.day = 3;
            save.coins = 20;
            var d = new SimDriver(config, save);

            Assert.AreEqual("masa", d.Sim.NextUrgentIngredient().id, "Sin clientes, lo primero que falta es la masa");

            Assert.IsTrue(d.StandUntil(delegate { return d.Sim.Queue.Count > 0; }, 60f));
            Assert.IsTrue(d.Sim.Queue[0].order.Contains("tamago"));
            Assert.AreEqual("huevo", d.Sim.NextUrgentIngredient().id, "Con un cliente esperando Tamago, primero el huevo");

            d.Use(StationType.Phone, 3.6f);
            Assert.AreEqual(1, d.Sim.GetStock("huevo"));
            Assert.AreEqual(16, d.Sim.Coins);
            Assert.AreEqual("masa", d.Sim.NextUrgentIngredient().id);
        }

        [Test]
        public void Phone_BuysDoughAtDoublePrice_OnlyWhenItRanOut()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1);
            save.coins = 10;
            var d = new SimDriver(config, save);

            d.Use(StationType.Phone, 4f);
            Assert.AreEqual(BlockReason.NothingToBuy, d.Sim.Player.block, "Con masa en la despensa no pide nada");
            Assert.AreEqual(10, d.Sim.Coins);

            d.Knead();
            d.Use(StationType.Trash, 0.6f);
            d.Knead();
            d.Use(StationType.Trash, 0.6f);
            Assert.AreEqual(0, d.Sim.GetStock("masa"));

            d.Use(StationType.Phone, 3.6f);
            Assert.AreEqual(1, d.Sim.GetStock("masa"), "Llega al instante");
            Assert.AreEqual(6, d.Sim.Coins, "La compra urgente cuesta el doble: 4 monedas");
            Assert.AreEqual(4, d.Sim.Stats.urgentSpend);
        }

        [Test]
        public void Phone_SellsOnCredit_UpToTheDebtLimit()
        {
            GameConfig config = GameConfig.CreateDefault();
            config.rules.startingDoughs = 0;
            var d = new SimDriver(config, SaveState.NewGame(config, 1));
            Assert.AreEqual(0, d.Sim.Coins);

            d.Use(StationType.Phone, 3.6f);
            Assert.AreEqual(-4, d.Sim.Coins, "Fiado: el contador pasa a negativo");
            d.Knead();
            d.Use(StationType.Trash, 0.6f);

            d.Use(StationType.Phone, 3.6f);
            Assert.AreEqual(-8, d.Sim.Coins);
            d.Knead();
            d.Use(StationType.Trash, 0.6f);

            d.Use(StationType.Phone, 3.6f);
            Assert.AreEqual(BlockReason.NoCredit, d.Sim.Player.block, "Otra compra pasaría de 10 monedas de deuda");
            Assert.AreEqual(-8, d.Sim.Coins);
            Assert.AreEqual(0, d.Sim.GetStock("masa"));
        }
    }
}
