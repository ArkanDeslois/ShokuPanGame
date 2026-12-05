using NUnit.Framework;
using ShokuPan.Core;

namespace ShokuPan.Tests
{
    /// <summary>
    /// El juego va en español y en inglés: todo texto de los datos que ve el jugador tiene su versión
    /// en inglés. Y la pausa de los ajustes detiene el día.
    /// </summary>
    [TestFixture]
    public class LocalizationTests
    {
        [Test]
        public void EveryTextThePlayerSees_HasAnEnglishVersion()
        {
            GameConfig config = GameConfig.CreateDefault();
            foreach (RecipeDef r in config.recipes)
            {
                Assert.IsFalse(string.IsNullOrEmpty(r.nameEn), r.id + ": falta el nombre en inglés");
                Assert.IsFalse(string.IsNullOrEmpty(r.originEn), r.id + ": falta el origen en inglés");
                Assert.IsFalse(string.IsNullOrEmpty(r.howToEn), r.id + ": falta cómo se hace en inglés");
            }
            foreach (IngredientDef i in config.ingredients)
                Assert.IsFalse(string.IsNullOrEmpty(i.nameEn), i.id + ": falta el nombre en inglés");
            foreach (UpgradeDef u in config.upgrades)
            {
                Assert.IsFalse(string.IsNullOrEmpty(u.nameEn), u.id + ": falta el nombre en inglés");
                Assert.IsFalse(string.IsNullOrEmpty(u.descriptionEn), u.id + ": falta la descripción en inglés");
            }
            foreach (SkillDef s in config.skills)
            {
                Assert.IsFalse(string.IsNullOrEmpty(s.nameEn), s.id + ": falta el nombre en inglés");
                Assert.IsFalse(string.IsNullOrEmpty(s.descriptionEn), s.id + ": falta la descripción en inglés");
            }
            foreach (DayDef d in config.days)
            {
                if (!string.IsNullOrEmpty(d.popup))
                    Assert.IsFalse(string.IsNullOrEmpty(d.popupEn), "Día " + d.day + ": falta el aviso en inglés");
            }
        }

        [Test]
        public void DayNews_RemembersItsDay()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 4242);
            save.day = 5;
            var sim = new GameSim(config, KitchenLayout.CreateDefault(), save, null);
            sim.Resume();   // sin descartar las novedades, como SimDriver
            NewsItem note = sim.PendingNews.Find(delegate (NewsItem n) { return n.kind == NewsKind.DayNote; });
            Assert.IsNotNull(note, "El día 5 avisa que los pedidos pueden ser de 2");
            Assert.AreEqual(5, note.day, "Con el día se busca el aviso en el idioma del jugador");
        }

        [Test]
        public void UserPause_StopsTheDay_UntilItIsLifted()
        {
            var d = new SimDriver();
            while (d.Sim.PendingNews.Count > 0) d.Sim.DismissNews();
            Assert.AreEqual(Phase.Prep, d.Sim.Phase);
            d.Stand(1f);
            float time = d.Sim.PhaseTime;
            Assert.Greater(time, 0.5f);

            d.Sim.UserPaused = true;
            Assert.IsTrue(d.Sim.IsPaused);
            d.Stand(5f);
            Assert.AreEqual(time, d.Sim.PhaseTime, 0.0001f, "Con los ajustes abiertos no corre el reloj del día");

            d.Sim.UserPaused = false;
            d.Stand(1f);
            Assert.Greater(d.Sim.PhaseTime, time + 0.5f);
        }
    }
}
