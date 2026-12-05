// Estas pruebas necesitan Unity (JSON, assets y escena); fuera de Unity (Tools/CoreRunner) se omiten.
#if UNITY_5_3_OR_NEWER
using NUnit.Framework;
using ShokuPan.Core;
using ShokuPan.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShokuPan.Tests
{
    /// <summary>Lo que depende de Unity: el guardado en JSON, el asset de datos y la escena generada.</summary>
    [TestFixture]
    public class UnityDataTests
    {
        const string DataPath = "Assets/ShokuPan/Data/GameData.asset";
        const string ScenePath = "Assets/ShokuPan/Scenes/Bakery.unity";

        [Test]
        public void SaveFile_SurvivesTheJsonRoundTrip()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 77);
            save.day = 4;
            save.coins = -6;
            save.stars = 5;
            save.traysTotal = 2;
            save.traysDirty = 1;
            save.failStreak = 1;
            save.pendingShop = true;
            save.AddStock("huevo", 3);
            save.upgrades.Add("segunda_bandeja");
            save.skills.Add("pies_ligeros");
            save.seenNews.Add("tutorial");
            save.starsPerDay.Add(3);
            save.starsPerDay.Add(2);

            SaveState night = save.Clone();
            night.coins = 12;

            string json = JsonUtility.ToJson(new SaveStore.SaveFile { current = save, night = night });
            SaveStore.SaveFile back = JsonUtility.FromJson<SaveStore.SaveFile>(json);

            Assert.AreEqual(4, back.current.day);
            Assert.AreEqual(-6, back.current.coins, "El fiado (monedas negativas) se guarda");
            Assert.AreEqual(5, back.current.stars);
            Assert.AreEqual(2, back.current.traysTotal);
            Assert.AreEqual(1, back.current.traysDirty);
            Assert.AreEqual(1, back.current.failStreak);
            Assert.IsTrue(back.current.pendingShop);
            Assert.AreEqual(77, back.current.seed);
            Assert.AreEqual(2, back.current.GetStock("masa"));
            Assert.AreEqual(3, back.current.GetStock("huevo"));
            Assert.AreEqual("segunda_bandeja", back.current.upgrades[0]);
            Assert.AreEqual("pies_ligeros", back.current.skills[0]);
            Assert.AreEqual("tutorial", back.current.seenNews[0]);
            Assert.AreEqual(2, back.current.starsPerDay.Count);
            Assert.AreEqual(12, back.night.coins, "El estado de la noche anterior va aparte");

            // Una partida cargada así sigue en la tienda del cierre.
            var sim = new GameSim(config, KitchenLayout.CreateDefault(), back.current, back.night);
            sim.Resume();
            Assert.AreEqual(Phase.Closing, sim.Phase);
            Assert.AreEqual(4, sim.Day);
        }

        [Test]
        public void GameDataAsset_HoldsTheGddTables()
        {
            var data = AssetDatabase.LoadAssetAtPath<GameDataAsset>(DataPath);
            Assert.IsNotNull(data, "Falta " + DataPath + " (ShokuPan > Regenerar escena del prototipo)");

            GameConfig config = data.config;
            Assert.IsNotNull(config);
            Assert.GreaterOrEqual(config.recipes.Count, 3);
            Assert.GreaterOrEqual(config.days.Count, 5);
            Assert.IsNotNull(config.GetRecipe("shokupan"));
            Assert.IsNotNull(config.GetIngredient(config.rules.doughIngredientId));
            Assert.IsNotNull(config.rules.newRecipeWeights);

            foreach (StationType type in new[]
                     {
                         StationType.Kneading, StationType.Fermenter, StationType.Shaping, StationType.Oven,
                         StationType.Vitrina, StationType.Sink, StationType.Counter, StationType.Phone, StationType.Trash
                     })
                Assert.IsNotNull(config.GetStation(type), "Falta la estación " + type + " en los datos");

            // Toda receta activa tiene un ingrediente de relleno que existe (o ninguno).
            foreach (RecipeDef recipe in config.EnabledRecipes())
            {
                if (string.IsNullOrEmpty(recipe.fillingId)) continue;
                Assert.IsNotNull(config.GetIngredient(recipe.fillingId), recipe.name + " usa un relleno que no existe");
            }
        }

        [Test]
        public void GeneratedScene_HasEveryStation_AndZonesDoNotOverlap()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                KitchenLayoutSource source = null;
                GameController controller = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (source == null) source = root.GetComponentInChildren<KitchenLayoutSource>(true);
                    if (controller == null) controller = root.GetComponentInChildren<GameController>(true);
                }
                Assert.IsNotNull(source, "La escena no tiene KitchenLayoutSource");
                Assert.IsNotNull(controller, "La escena no tiene GameController");
                Assert.IsNotNull(controller.data);
                Assert.IsNotNull(controller.art);

                KitchenLayout layout = source.Build();
                Assert.AreEqual(4, layout.queueSpots.Count);
                foreach (StationType type in new[]
                         {
                             StationType.Kneading, StationType.Fermenter, StationType.Shaping, StationType.Oven,
                             StationType.Vitrina, StationType.Sink, StationType.Counter, StationType.Phone, StationType.Trash
                         })
                    Assert.GreaterOrEqual(layout.FindStation(type), 0, "Falta la estación " + type + " en la escena");

                // Cada familia necesita su puesto de moldeado y cada masa especial su puesto de amasado.
                GameConfig config = controller.data.config;
                Assert.GreaterOrEqual(layout.CountStations(StationType.Shaping), config.families.Count,
                                      "Hay más familias de recetas que puestos de moldeado");
                Assert.GreaterOrEqual(layout.CountStations(StationType.Kneading), 1 + config.doughs.Count,
                                      "Falta el puesto de amasado de una masa especial");
                foreach (RecipeDef recipe in config.EnabledRecipes())
                {
                    Assert.IsNotNull(config.GetFamily(recipe.family), recipe.name + " no tiene familia");
                    if (recipe.griddleFilling)
                        Assert.GreaterOrEqual(layout.FindStation(StationType.Griddle), 0, "Falta la plancha en la escena");
                }

                for (int i = 0; i < layout.stations.Count; i++)
                {
                    RectF a = layout.stations[i].zone;
                    Vec2 center = layout.walkArea.Clamp(a.Center);
                    Assert.AreEqual(i, layout.StationAt(center), "No se puede llegar a " + layout.stations[i].type);

                    for (int k = i + 1; k < layout.stations.Count; k++)
                    {
                        RectF b = layout.stations[k].zone;
                        bool overlap = a.xMin < b.xMax - 0.001f && b.xMin < a.xMax - 0.001f
                                       && a.yMin < b.yMax - 0.001f && b.yMin < a.yMax - 0.001f;
                        Assert.IsFalse(overlap, layout.stations[i].type + " y " + layout.stations[k].type + " se pisan");
                    }
                }
                Assert.AreEqual(-1, layout.StationAt(layout.playerStart), "El panadero no debe empezar frente a una estación");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
#endif
