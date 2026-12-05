// Estas pruebas usan el ensamblado del juego (Texts, Loc, GameSettings); fuera de Unity (Tools/CoreRunner) se omiten.
#if UNITY_5_3_OR_NEWER
using System;
using NUnit.Framework;
using ShokuPan.Core;
using ShokuPan.Game;
using UnityEngine;

namespace ShokuPan.Tests
{
    /// <summary>Los textos del juego en los dos idiomas, y los ajustes que no se guardan en las pruebas.</summary>
    [TestFixture]
    public class TextsTests
    {
        Language before;

        [SetUp]
        public void Remember()
        {
            before = Loc.Current;
        }

        [TearDown]
        public void Restore()
        {
            GameSettings.Load(false, before);
        }

        [Test]
        public void EveryAdviceAndBlock_HasTextInBothLanguages()
        {
            foreach (Language language in new[] { Language.Spanish, Language.English })
            {
                Loc.Set(language);
                foreach (AdviceKind kind in Enum.GetValues(typeof(AdviceKind)))
                {
                    if (kind == AdviceKind.None) continue;
                    Assert.IsNotEmpty(Texts.Advice(kind), language + ": " + kind);
                    Assert.IsNotEmpty(Texts.Grandma(kind), language + ": la abuela, " + kind);
                }
                foreach (BlockReason reason in Enum.GetValues(typeof(BlockReason)))
                {
                    if (reason == BlockReason.None || reason == BlockReason.WrongItem) continue;
                    Assert.IsNotEmpty(Texts.Block(reason), language + ": " + reason);
                }
                foreach (ShopBlock block in Enum.GetValues(typeof(ShopBlock)))
                {
                    if (block == ShopBlock.None || block == ShopBlock.NotInShop || block == ShopBlock.Unavailable) continue;
                    Assert.IsNotEmpty(Texts.ShopBlockText(block), language + ": " + block);
                }
            }
        }

        [Test]
        public void TopBarLines_FitInBothLanguages()
        {
            // La línea de la barra de arriba muestra unos 41 caracteres de monogram; lo que sobra se corta con "…".
            const int max = 40;
            foreach (Language language in new[] { Language.Spanish, Language.English })
            {
                Loc.Set(language);
                foreach (AdviceKind kind in Enum.GetValues(typeof(AdviceKind)))
                {
                    if (kind == AdviceKind.None) continue;
                    string advice = Texts.Advice(kind);
                    Assert.LessOrEqual(advice.Length, max, language + ": " + advice);
                }
                foreach (Phase phase in new[] { Phase.Prep, Phase.Open, Phase.Cleanup })
                {
                    string line = Texts.PhaseLine(phase, 120, 30, 30);
                    string tutorial = Texts.TutorialPhaseLine(phase);
                    Assert.LessOrEqual(line.Length, max, language + ": " + line);
                    Assert.LessOrEqual(tutorial.Length, max, language + ": " + tutorial);
                }
            }
        }

        [Test]
        public void Counts_UseSingularForOne()
        {
            Loc.Set(Language.Spanish);
            Assert.AreEqual("Sobró 1 pan (no se guarda).", Texts.Leftover(1));
            StringAssert.StartsWith("Sobraron 3 panes", Texts.Leftover(3));
            Assert.AreEqual("-1 pan", Texts.BreadLost(1));
            StringAssert.StartsWith("Se fue 1 cliente.", Texts.FailedBody(1));
            Loc.Set(Language.English);
            Assert.AreEqual("1 bread left over (it doesn't keep).", Texts.Leftover(1));
            StringAssert.StartsWith("3 breads left over", Texts.Leftover(3));
            Assert.AreEqual("-2 breads", Texts.BreadLost(2));
            StringAssert.StartsWith("4 customers walked out.", Texts.FailedBody(4));
        }

        [Test]
        public void English_IsReallyEnglish_AndThePagesMatch()
        {
            Loc.Set(Language.Spanish);
            string knead = Texts.Advice(AdviceKind.Knead);
            int intro = Texts.GrandmaIntro.Length;
            int story = Texts.Story.Length;
            Assert.AreEqual("Día 3", Texts.DayLabel(3));

            Loc.Set(Language.English);
            Assert.AreNotEqual(knead, Texts.Advice(AdviceKind.Knead));
            Assert.AreEqual(intro, Texts.GrandmaIntro.Length, "Las páginas de la abuela se corresponden");
            Assert.AreEqual(story, Texts.Story.Length);
            Assert.AreEqual("Day 3", Texts.DayLabel(3));
            Assert.AreEqual("With Grandma", Texts.DayLabel(0));
            Assert.AreEqual("1 coin", Texts.Coins(1));
            Assert.AreEqual("3 coins", Texts.Coins(3));
        }

        [Test]
        public void DataTexts_FollowTheLanguage_AndFallBackToSpanish()
        {
            GameConfig config = GameConfig.CreateDefault();
            RecipeDef canela = config.GetRecipe("canela");
            Loc.Set(Language.Spanish);
            Assert.AreEqual("Shokupan Canela", Texts.Name(canela));
            Loc.Set(Language.English);
            Assert.AreEqual("Cinnamon Shokupan", Texts.Name(canela));
            Assert.AreEqual("Second tray", Texts.Name(config.GetUpgrade("segunda_bandeja")));

            // El aviso del día se busca por su día, aunque la simulación guardó el texto en español.
            var news = new NewsItem { key = "day:5", kind = NewsKind.DayNote, text = config.GetDay(5).popup, day = 5 };
            StringAssert.Contains("2 items", Texts.NewsBody(news, config));
            Assert.AreEqual("Day 5", Texts.NewsTitle(news, config, 9));

            // Un dato sin traducir (editado a mano en el asset) queda en español.
            canela.nameEn = "";
            Assert.AreEqual("Shokupan Canela", Texts.Name(canela));
        }

        [Test]
        public void Settings_InTests_AreNotSaved()
        {
            const string key = "shokupan.music";
            bool had = PlayerPrefs.HasKey(key);
            int stored = PlayerPrefs.GetInt(key, -1);

            GameSettings.Load(false, Language.English);
            Assert.AreEqual(Language.English, Loc.Current);
            Assert.AreEqual(GameSettings.DefaultMusicLevel, GameSettings.MusicLevel);
            Assert.IsTrue(GameSettings.Haptics);

            GameSettings.SetMusicLevel(2);
            GameSettings.ToggleMusic();
            Assert.AreEqual(0, GameSettings.MusicLevel);
            GameSettings.ToggleMusic();
            Assert.AreEqual(2, GameSettings.MusicLevel, "Al prenderla vuelve al nivel de antes");

            Assert.AreEqual(had, PlayerPrefs.HasKey(key), "Las pruebas no tocan los ajustes del editor");
            Assert.AreEqual(stored, PlayerPrefs.GetInt(key, -1));
        }
    }
}
#endif
