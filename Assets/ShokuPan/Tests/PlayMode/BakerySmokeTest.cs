using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ShokuPan.Core;
using ShokuPan.Game;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ShokuPan.Tests.PlayMode
{
    /// <summary>
    /// Prueba de punta a punta en la escena real: el bot juega el día 1, pasa por el cierre, compra
    /// y empieza el día 2. De paso guarda capturas en Logs/captures para revisar cómo se ve cada fase.
    /// </summary>
    public class BakerySmokeTest
    {
        const string SceneName = "Bakery";
        const int Width = 540;
        const int Height = 960;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameController.TestOverrides = null;
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator BotPlaysDayOne_ShopsAtTheClosing_AndStartsDayTwo()
        {
            // El bot arranca apagado para poder ver la ventana del tutorial antes de que la cierre.
            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                botReactionDelay = 0f,
                botMenuSeconds = 0.5f,
                timeScale = 8f,
                ignoreSave = true,
                seed = 1234
            };

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;

            GameController game = GameController.Instance;
            Assert.IsNotNull(game, "La escena debe tener un GameController");
            GameSim sim = game.Sim;
            Assert.IsNotNull(sim);
            Assert.AreEqual(1, sim.Day);
            Assert.AreEqual(1, sim.PendingNews.Count, "El día 1 abre con la ventana del tutorial");
            yield return null;
            Assert.IsTrue(game.popup.IsOpen, "La ventana del tutorial está abierta");
            yield return Capture(game, "01-tutorial");

            game.botPlays = true;
            yield return WaitUntil(delegate { return sim.PendingNews.Count == 0 && sim.Phase == Phase.Prep; }, 15f, "cerrar la ventana del tutorial");
            Assert.IsFalse(game.popup.IsOpen);
            yield return WaitGameSeconds(sim, 16f);
            yield return Capture(game, "02-preparacion");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Open; }, 30f, "abrir la tienda");
            yield return WaitUntil(delegate { return sim.Queue.Count >= 2 || sim.Stats.served >= 2; }, 40f, "que lleguen clientes");
            yield return Capture(game, "03-tienda-abierta");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Cleanup || sim.Phase == Phase.Closing; }, 90f, "atender a todos los clientes");
            if (sim.Phase == Phase.Cleanup) yield return Capture(game, "04-cierre-fregando");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Closing; }, 40f, "cerrar la caja");
            game.botPlays = false;   // el menú se queda quieto mientras se revisa
            Assert.IsTrue(sim.LastResult.passed);
            Assert.AreEqual(6, sim.LastResult.served);
            Assert.AreEqual(0, sim.LastResult.lost);
            Assert.AreEqual(3, sim.LastResult.stars);
            yield return null;
            Assert.IsTrue(game.closingMenu.IsOpen, "El menú del cierre se abre al cerrar la caja");
            Assert.IsFalse(game.closingMenu.ShowingShop, "Primero se cuentan las ganancias");
            yield return new WaitForSeconds(2.5f);   // las estrellas aparecen una por una
            yield return Capture(game, "05-resultado");

            game.closingMenu.OpenShop();
            yield return null;
            Assert.IsTrue(game.closingMenu.ShowingShop);
            yield return Capture(game, "06-compras-antes");

            BotPlayer.Shop(sim);
            game.closingMenu.RefreshShop();
            yield return null;
            yield return Capture(game, "07-compras-despues");

            game.botPlays = true;
            yield return WaitUntil(delegate { return sim.Day == 2 && sim.Phase == Phase.Prep; }, 20f, "empezar el día 2");
            Assert.IsFalse(game.closingMenu.IsOpen);
            Assert.Greater(sim.GetStock("masa") + sim.Save.upgrades.Count, 0, "El bot compró algo en el cierre");
            yield return WaitGameSeconds(sim, 4f);
            yield return Capture(game, "08-dia-2");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Joystick_MovesTheBaker_AndMenusBlockIt()
        {
            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                timeScale = 1f,
                ignoreSave = true,
                seed = 5
            };

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameController game = GameController.Instance;
            GameSim sim = game.Sim;
            EventSystem events = EventSystem.current;
            Assert.IsNotNull(events, "El juego crea su EventSystem al arrancar");

            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var hits = new List<RaycastResult>();
            var probe = new PointerEventData(events) { position = center };

            // Con la ventana del tutorial abierta, el toque no llega al joystick.
            Assert.IsTrue(game.popup.IsOpen);
            events.RaycastAll(probe, hits);
            Assert.Greater(hits.Count, 0, "Ningún elemento de la interfaz recibe el toque");
            Assert.IsNull(hits[0].gameObject.GetComponentInParent<JoystickView>(), "El menú debe tapar al joystick");
            Assert.IsNotNull(hits[0].gameObject.GetComponentInParent<PopupView>());

            game.popup.Confirm();
            yield return null;
            yield return null;
            Assert.IsFalse(sim.IsPaused);

            // Sin menús, el toque en el centro de la pantalla es del joystick.
            hits.Clear();
            events.RaycastAll(probe, hits);
            Assert.Greater(hits.Count, 0, "El joystick no recibe el toque");
            Assert.AreSame(game.joystick.gameObject, hits[0].gameObject);

            // Arrastrar a la derecha mueve al panadero a la derecha.
            float startX = sim.Player.pos.x;
            var pointer = new PointerEventData(events) { position = center, pointerId = 1 };
            pointer.pointerPressRaycast = hits[0];
            ExecuteEvents.Execute(game.joystick.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            Assert.IsTrue(game.joystick.Held);

            pointer.position = center + new Vector2(Screen.width * 0.3f, 0f);
            ExecuteEvents.Execute(game.joystick.gameObject, pointer, ExecuteEvents.dragHandler);
            Assert.Greater(game.joystick.Value.x, 0.9f);
            Assert.Less(Mathf.Abs(game.joystick.Value.y), 0.1f);

            float deadline = Time.realtimeSinceStartup + 5f;
            while (sim.Player.pos.x < startX + 1f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.Greater(sim.Player.pos.x, startX + 0.99f, "El panadero debe caminar hacia donde apunta el joystick");
            Assert.IsTrue(sim.Player.moving);

            // Al soltar, se detiene.
            ExecuteEvents.Execute(game.joystick.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            Assert.IsFalse(game.joystick.Held);
            yield return null;
            yield return null;
            Assert.IsFalse(sim.Player.moving);
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator DayFive_ShowsTheQueue_AndTheBotHandlesThreeRecipes()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 4321);
            save.day = 5;
            save.coins = 20;
            save.traysTotal = 2;
            save.upgrades.Add("segunda_bandeja");
            save.AddStock("masa", 4);
            save.AddStock("huevo", 2);
            save.AddStock("canela", 1);

            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                botMenuSeconds = 0.4f,
                timeScale = 8f,
                ignoreSave = true,
                seed = 4321,
                save = save
            };

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            GameController game = GameController.Instance;
            GameSim sim = game.Sim;
            Assert.AreEqual(5, sim.Day);

            // Novedades del día 5: Shokupan Canela y pedidos de hasta 2 artículos.
            Assert.AreEqual(2, sim.PendingNews.Count);
            Assert.AreEqual(NewsKind.NewRecipe, sim.PendingNews[0].kind);
            yield return null;
            Assert.IsTrue(game.popup.IsOpen);
            yield return Capture(game, "10-dia5-receta-nueva");

            game.popup.Confirm();
            yield return null;
            yield return null;
            Assert.AreEqual(1, sim.PendingNews.Count);
            Assert.IsTrue(game.popup.IsOpen, "La segunda novedad se muestra después de la primera");
            game.popup.Confirm();
            yield return null;
            yield return null;
            Assert.AreEqual(0, sim.PendingNews.Count);
            Assert.IsFalse(game.popup.IsOpen);

            // Sin atender a nadie, la fila se llena: se ven los pedidos y la paciencia de cada cliente.
            yield return WaitUntil(delegate { return sim.Phase == Phase.Open && sim.Queue.Count >= 3; }, 60f, "que se llene la fila");
            yield return WaitGameSeconds(sim, 6f);
            yield return Capture(game, "11-dia5-fila");

            game.botPlays = true;
            yield return WaitGameSeconds(sim, 40f);
            yield return Capture(game, "12-dia5-bot");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Closing || sim.Phase == Phase.Failed; }, 150f, "terminar el día 5");
            game.botPlays = false;
            yield return null;
            Assert.IsTrue(game.closingMenu.IsOpen);
            yield return new WaitForSeconds(2.5f);
            yield return Capture(game, "13-dia5-fin");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator DayThirteen_ThePlanchaArrives_AndTheBotCooksTheChorizo()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 1313);
            save.day = 13;
            save.coins = 60;
            save.traysTotal = 3;
            save.upgrades.AddRange(new[] { "segunda_bandeja", "tercera_bandeja", "amasadora", "fermentadora_doble", "segundo_horno", "vitrina_grande" });
            save.usedStations.Add("kneading:1");   // el matcha ya se usó el día 11
            save.seenNews.Add("recipe:matcha");
            save.AddStock("masa", 6);
            save.AddStock("chorizo", 2);
            save.AddStock("huevo", 1);
            save.AddStock("canela", 1);
            save.AddStock("matcha", 1);

            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                botMenuSeconds = 0.4f,
                timeScale = 8f,
                ignoreSave = true,
                seed = 1313,
                save = save
            };

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            GameController game = GameController.Instance;
            GameSim sim = game.Sim;
            Assert.AreEqual(13, sim.Day);
            int griddle = sim.FindStation(StationType.Griddle);
            Assert.IsTrue(sim.IsStationUnlocked(griddle), "La plancha llega el día 13");
            Assert.IsTrue(sim.StationNeedsGuide(griddle));

            Assert.AreEqual(NewsKind.NewRecipe, sim.PendingNews[0].kind);
            yield return null;
            Assert.IsTrue(game.popup.IsOpen);
            yield return Capture(game, "30-dia13-shoripan");

            game.botPlays = true;
            int board = sim.BoardOf("plancha");
            yield return WaitUntil(delegate { return sim.Stations[board].deposits.Count > 0 || !sim.StationNeedsGuide(griddle); }, 120f,
                                   "que el bot cocine el chorizo y lo deje en la mesa de la Plancha");
            game.botPlays = false;
            yield return null;
            yield return Capture(game, "31-dia13-relleno-en-la-mesa");
            Assert.IsFalse(sim.StationNeedsGuide(griddle), "Tras el primer uso la flecha deja de guiar la plancha");

            game.botPlays = true;
            yield return WaitUntil(delegate { return sim.Phase == Phase.Closing || sim.Phase == Phase.Failed; }, 150f, "terminar el día 13");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator DayTwentyOne_FullKitchen()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 2121);
            save.day = 21;
            save.coins = 120;
            save.traysTotal = 3;
            save.upgrades.AddRange(new[]
            {
                "segunda_bandeja", "tercera_bandeja", "amasadora", "fermentadora_doble", "segundo_horno",
                "vitrina_grande", "plancha_doble", "robot_lavaplatos", "banca_espera"
            });
            save.usedStations.Add("kneading:1");
            save.usedStations.Add("griddle");
            foreach (RecipeDef recipe in config.EnabledRecipes())
                if (recipe.unlockDay < 21) save.seenNews.Add("recipe:" + recipe.id);
            save.AddStock("masa", 8);
            foreach (string ing in new[] { "huevo", "canela", "anko", "mozzarella", "matcha", "chorizo", "chuleta", "chorizo_tableno", "crema_fruta" })
                save.AddStock(ing, 2);

            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                botMenuSeconds = 0.4f,
                timeScale = 8f,
                ignoreSave = true,
                seed = 2121,
                save = save
            };

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            GameController game = GameController.Instance;
            GameSim sim = game.Sim;
            Assert.AreEqual(21, sim.Day);
            yield return null;
            yield return Capture(game, "40-dia21-familiar");

            game.popup.Confirm();
            game.botPlays = true;
            yield return WaitUntil(delegate { return sim.Phase == Phase.Open && sim.VitrinaTotal >= 10 && sim.Queue.Count >= 2; }, 120f,
                                   "llenar la vitrina con la tienda abierta");
            game.botPlays = false;
            yield return null;
            yield return Capture(game, "41-dia21-cocina-completa");

            game.botPlays = true;
            yield return WaitGameSeconds(sim, 25f);
            game.botPlays = false;
            yield return null;
            yield return Capture(game, "42-dia21-mas-tarde");
        }

        [UnityTest]
        [Timeout(240000)]
        public IEnumerator IdlePlayer_LosesTheDay_AndGoesBackToThePreviousNight()
        {
            GameConfig config = GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 99);
            save.day = 2;
            save.coins = 7;

            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                timeScale = 16f,
                ignoreSave = true,
                seed = 99,
                save = save
            };

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            GameController game = GameController.Instance;
            GameSim sim = game.Sim;
            Assert.AreEqual(2, sim.Day);
            Assert.AreEqual(0, sim.PendingNews.Count);

            yield return WaitUntil(delegate { return sim.Stats.lost >= 2 || sim.Phase == Phase.Failed; }, 90f, "perder clientes");
            yield return Capture(game, "20-clientes-perdidos");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Failed; }, 90f, "perder el día");
            yield return null;
            Assert.IsTrue(game.closingMenu.IsOpen, "Se muestra el día perdido");
            yield return Capture(game, "21-dia-perdido");

            game.closingMenu.Retry();
            yield return null;
            Assert.AreEqual(Phase.Closing, sim.Phase);
            Assert.IsTrue(game.closingMenu.ShowingShop, "Vuelve a la tienda de la noche anterior");
            Assert.AreEqual(7, sim.Coins, "Con las monedas de entonces");
            Assert.AreEqual(2, sim.GetStock("masa"));
            yield return Capture(game, "22-reintento-compras");

            game.closingMenu.OpenNextDay();
            yield return null;
            Assert.AreEqual(2, sim.Day, "El día se repite");
            Assert.AreEqual(Phase.Prep, sim.Phase);
            Assert.IsFalse(game.closingMenu.IsOpen);
        }

        // ------------------------------------------------------------------

        static IEnumerator WaitUntil(Func<bool> condition, float realSeconds, string what)
        {
            float deadline = Time.realtimeSinceStartup + realSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail("Se acabó el tiempo esperando: " + what);
                yield return null;
            }
        }

        static IEnumerator WaitGameSeconds(GameSim sim, float seconds)
        {
            float target = sim.DayTime + seconds;
            float deadline = Time.realtimeSinceStartup + 30f;
            while (sim.DayTime < target && !sim.IsPaused && Time.realtimeSinceStartup < deadline) yield return null;
        }

        /// <summary>Dibuja la cámara del juego (mundo e interfaz) a un PNG en Logs/captures.</summary>
        static IEnumerator Capture(GameController game, string name)
        {
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "Falta la cámara principal");

            var pixel = camera.GetComponent<PixelPerfectCamera>();
            bool pixelWasOn = pixel != null && pixel.enabled;
            if (pixelWasOn) pixel.enabled = false;
            float size = camera.orthographicSize;
            camera.orthographicSize = 10f;

            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;

            // La interfaz se escala a mano al tamaño de la captura.
            CanvasScaler scaler = game.hud.GetComponentInParent<CanvasScaler>();
            Canvas canvas = scaler.GetComponent<Canvas>();
            float scale = canvas.scaleFactor;
            scaler.enabled = false;
            canvas.scaleFactor = Width / 360f;

            yield return null;
            Canvas.ForceUpdateCanvases();
            camera.Render();

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;

            camera.targetTexture = null;
            camera.orthographicSize = size;
            if (pixelWasOn) pixel.enabled = true;
            canvas.scaleFactor = scale;
            scaler.enabled = true;

            string folder = Path.Combine(Application.dataPath, "..", "Logs", "captures");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());

            UnityEngine.Object.Destroy(texture);
            target.Release();
            UnityEngine.Object.Destroy(target);
        }
    }
}
