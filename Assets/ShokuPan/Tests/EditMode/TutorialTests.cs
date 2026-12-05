using NUnit.Framework;
using ShokuPan.Core;

namespace ShokuPan.Tests
{
    /// <summary>
    /// El tutorial de la abuela: antes del día 1, el niño hace un solo pan con ella, lo vende y cierra
    /// la caja. Después la panadería es suya y el día 1 empieza como si nada se hubiera gastado.
    /// </summary>
    [TestFixture]
    public class TutorialTests
    {
        static SimDriver NewGameWithTutorial(GameConfig config = null)
        {
            config = config ?? GameConfig.CreateDefault();
            return new SimDriver(config, SaveState.NewGame(config, 777, true));
        }

        [Test]
        public void NewGame_WithTutorial_IsOneBreadForOneCustomer()
        {
            SimDriver d = NewGameWithTutorial();

            Assert.IsTrue(d.Sim.InTutorial);
            Assert.AreEqual(1, d.Sim.Day, "El tutorial va antes del día 1, sin gastar su número");
            Assert.AreEqual(1, d.Sim.BreadsPerDough, "La masa del tutorial rinde un pan");
            Assert.AreEqual(1, d.Sim.TotalCustomers);
            Assert.AreEqual(Phase.Prep, d.Sim.Phase);
        }

        [Test]
        public void NewGame_WithoutTutorial_StartsOnDayOne()
        {
            GameConfig config = GameConfig.CreateDefault();
            Assert.IsFalse(SaveState.NewGame(config, 1).tutorialPending, "Las pruebas y el simulador arrancan en el día 1");

            config.rules.grandmaTutorial = false;
            Assert.IsFalse(SaveState.NewGame(config, 1, true).tutorialPending, "La regla apaga el tutorial");

            var d = new SimDriver();
            Assert.IsFalse(d.Sim.InTutorial);
            Assert.AreEqual(6, d.Sim.BreadsPerDough);
            Assert.AreEqual(5, d.Sim.TotalCustomers, "El día 1 trae 5 clientes");
        }

        [Test]
        public void Tutorial_OpensTheShop_OnlyWhenTheBreadIsInTheVitrina()
        {
            SimDriver d = NewGameWithTutorial();

            // Sin hacer nada, la preparación no se acaba por tiempo.
            d.Stand(d.Sim.Config.rules.prepSeconds + 20f);
            Assert.AreEqual(Phase.Prep, d.Sim.Phase, "La abuela espera a que el pan esté listo");
            Assert.AreEqual(0, d.Sim.Queue.Count);

            d.Knead();
            d.FermentToHand();
            d.ShapeAt(0);
            Assert.AreEqual(1, d.Carried.count, "Un solo pan en la bandeja");
            d.BakeCarriedAndStock();

            Assert.AreEqual(1, d.Sim.VitrinaTotal);
            Assert.AreEqual(Phase.Open, d.Sim.Phase, "Con el pan en la vitrina se abre la tienda");
        }

        [Test]
        public void Bot_FinishesTheTutorial_AndDayOneStartsFresh()
        {
            GameConfig config = GameConfig.CreateDefault();
            SimDriver d = NewGameWithTutorial(config);
            Rules r = config.rules;

            d.PlayDayWithBot();

            Assert.AreEqual(Phase.Closing, d.Sim.Phase);
            DayResult result = d.Sim.LastResult;
            Assert.IsTrue(result.tutorial, "El cierre del tutorial no es un resultado de día");
            Assert.AreEqual(1, result.served);
            Assert.AreEqual(0, result.lost);

            // Lo del tutorial era de la abuela: se vuelve a la partida nueva.
            SaveState save = d.Sim.Save;
            Assert.IsFalse(save.tutorialPending);
            Assert.IsFalse(save.pendingShop, "Después del tutorial no hay compras: sigue el día 1");
            Assert.AreEqual(1, save.day);
            Assert.AreEqual(r.startingCoins, save.coins);
            Assert.AreEqual(r.startingDoughs, save.GetStock(r.doughIngredientId));
            Assert.AreEqual(0, save.traysDirty);
            Assert.AreEqual(0, save.stars);
            Assert.IsTrue(save.seenNews.Contains("tutorial"), "La bienvenida ya se vio con la abuela");
            Assert.IsFalse(d.Sim.NightSnapshot.tutorialPending, "Si se pierde el día 1 no se vuelve al tutorial");

            d.Sim.FinishClosing();
            Assert.AreEqual(Phase.Prep, d.Sim.Phase);
            Assert.IsFalse(d.Sim.InTutorial);
            Assert.AreEqual(1, d.Sim.Day);
            Assert.AreEqual(6, d.Sim.BreadsPerDough);
            Assert.AreEqual(5, d.Sim.TotalCustomers);
            Assert.AreEqual(0, d.Sim.PendingNews.Count, "El día 1 ya no abre la ventana de bienvenida");
        }

        [Test]
        public void SaveClone_KeepsTheTutorialFlag()
        {
            SaveState save = SaveState.NewGame(GameConfig.CreateDefault(), 3, true);
            Assert.IsTrue(save.tutorialPending);
            Assert.IsTrue(save.Clone().tutorialPending);
        }
    }
}
