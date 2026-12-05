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
    /// Pruebas de punta a punta en la escena real: el bot juega el tutorial de la abuela y el día 1,
    /// pasa por el cierre, compra y empieza el día 2. De paso guarda capturas en Logs/captures para
    /// revisar cómo se ve cada fase.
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
        [Timeout(300000)]
        public IEnumerator GrandmaTutorial_ThenDayOne_ShopsAtTheClosing_AndStartsDayTwo()
        {
            // El bot arranca apagado para poder ver a la abuela antes de que pase sus páginas.
            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                botReactionDelay = 0f,
                botMenuSeconds = 0.4f,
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
            Assert.IsTrue(sim.InTutorial, "Una partida nueva empieza con la abuela");
            Assert.AreEqual(1, sim.Day);
            Assert.AreEqual(1, sim.PendingNews.Count);
            yield return null;
            Assert.IsNotNull(game.dialogue, "La escena tiene el cuadro de diálogo");
            Assert.IsTrue(game.dialogue.IsBlocking, "La abuela se presenta y espera un toque");
            Assert.IsFalse(game.popup.IsOpen, "Sin ventana de bienvenida: habla la abuela");

            // Mientras habla, el toque es para el diálogo, no para el joystick.
            EventSystem events = EventSystem.current;
            var hits = new List<RaycastResult>();
            events.RaycastAll(new PointerEventData(events) { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) }, hits);
            Assert.Greater(hits.Count, 0);
            Assert.IsNotNull(hits[0].gameObject.GetComponentInParent<DialogueView>(), "El diálogo debe tapar al joystick");

            yield return new WaitForSecondsRealtime(1.8f);   // la primera página se escribe letra por letra
            yield return Capture(game, "01-abuela-presentacion");

            game.botPlays = true;
            yield return WaitUntil(delegate { return sim.PendingNews.Count == 0 && !game.dialogue.IsBlocking; }, 20f, "pasar la presentación de la abuela");
            yield return WaitUntil(delegate { return sim.Player.station == sim.FindStation(StationType.Kneading) && game.dialogue.IsOpen; }, 20f, "ir a amasar con la abuela");
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture(game, "02-abuela-amasando");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Open; }, 60f, "que el pan llegue a la vitrina");
            Assert.AreEqual(1, sim.VitrinaTotal, "El tutorial hace un solo pan");
            yield return WaitUntil(delegate { return sim.Queue.Count >= 1; }, 30f, "que llegue el primer cliente");
            game.botPlays = false;
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture(game, "03-abuela-primer-cliente");
            game.botPlays = true;

            yield return WaitUntil(delegate { return sim.Phase == Phase.Closing; }, 60f, "cerrar la caja del tutorial");
            Assert.IsTrue(sim.LastResult.tutorial);
            Assert.AreEqual(1, sim.LastResult.served);
            game.botPlays = false;   // la historia se queda quieta mientras se revisa
            yield return null;
            yield return null;
            Assert.IsTrue(game.dialogue.ShowingStory, "Una historia lleva del tutorial al día 1");
            Assert.IsFalse(game.closingMenu.IsOpen, "El tutorial no tiene cierre ni compras");
            yield return new WaitForSecondsRealtime(2f);
            yield return Capture(game, "04-historia");

            game.botPlays = true;
            yield return WaitUntil(delegate { return !sim.InTutorial && sim.Phase == Phase.Prep; }, 30f, "terminar la historia");
            Assert.AreEqual(1, sim.Day);
            Assert.AreEqual(5, sim.TotalCustomers, "El día 1 trae 5 clientes");
            Assert.AreEqual(0, sim.PendingNews.Count, "La bienvenida ya la dio la abuela");
            Assert.AreEqual(sim.Config.rules.startingCoins, sim.Coins, "Lo del tutorial era de la abuela");
            yield return WaitGameSeconds(sim, 16f);
            yield return Capture(game, "05-dia1-preparacion");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Open; }, 30f, "abrir la tienda");
            game.botPlays = false;   // sin atender, los clientes del día 1 (que no se impacientan) hacen fila
            yield return WaitUntil(delegate { return sim.Queue.Count >= 3; }, 60f, "que se forme la fila");
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture(game, "06-dia1-fila");
            game.botPlays = true;

            yield return WaitUntil(delegate { return sim.Phase == Phase.Cleanup || sim.Phase == Phase.Closing; }, 90f, "atender a todos los clientes");
            if (sim.Phase == Phase.Cleanup) yield return Capture(game, "07-cierre-fregando");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Closing; }, 40f, "cerrar la caja");
            game.botPlays = false;   // el menú se queda quieto mientras se revisa
            Assert.IsTrue(sim.LastResult.passed);
            Assert.IsFalse(sim.LastResult.tutorial);
            Assert.AreEqual(5, sim.LastResult.served);
            Assert.AreEqual(0, sim.LastResult.lost);
            Assert.AreEqual(3, sim.LastResult.stars);
            yield return null;
            Assert.IsTrue(game.closingMenu.IsOpen, "El menú del cierre se abre al cerrar la caja");
            Assert.IsFalse(game.closingMenu.ShowingShop, "Primero se cuentan las ganancias");
            yield return new WaitForSeconds(2.5f);   // las estrellas aparecen una por una
            yield return Capture(game, "08-resultado");

            game.closingMenu.OpenShop();
            yield return null;
            Assert.IsTrue(game.closingMenu.ShowingShop);
            yield return Capture(game, "09-compras-antes");

            // Comprar una mejora con su botón, como el jugador, a velocidad normal para ver la celebración.
            // La interfaz se arma desde antes en el tamaño de la captura: así las monedas y el confeti
            // salen donde se dibujan las filas.
            Button upgrade = game.closingMenu.BuyButton("up:segunda_bandeja");
            Assert.IsNotNull(upgrade, "La tienda muestra la segunda bandeja");
            if (upgrade.interactable)
            {
                game.timeScale = 1f;
                CaptureMode capture = CaptureMode.Begin(game);
                yield return null;
                yield return null;
                int coins = sim.Coins;
                upgrade = game.closingMenu.BuyButton("up:segunda_bandeja");
                upgrade.onClick.Invoke();
                Assert.IsTrue(sim.Save.upgrades.Contains("segunda_bandeja"));
                Assert.Less(sim.Coins, coins);
                yield return new WaitForSeconds(0.25f);
                capture.Snap("10-compra-monedas");
                yield return new WaitForSeconds(0.5f);
                capture.Snap("11-compra-mejora");
                capture.End();
                game.timeScale = 8f;
            }
            else Debug.LogWarning("[ShokuPan] Sin monedas para la segunda bandeja: no se captura la celebración");

            BotPlayer.Shop(sim);
            game.closingMenu.RefreshShop();
            yield return new WaitForSeconds(1f);
            yield return Capture(game, "12-compras-despues");

            game.botPlays = true;
            yield return WaitUntil(delegate { return sim.Day == 2 && sim.Phase == Phase.Prep; }, 20f, "empezar el día 2");
            Assert.IsFalse(game.closingMenu.IsOpen);
            Assert.Greater(sim.GetStock("masa") + sim.Save.upgrades.Count, 0, "Se compró algo en el cierre");
            yield return WaitGameSeconds(sim, 4f);
            yield return Capture(game, "13-dia-2");
        }

        [UnityTest]
        [Timeout(120000)]
        public IEnumerator Joystick_MovesTheBaker_AndMenusBlockIt()
        {
            // Sin la abuela: el día 1 abre con la ventana de bienvenida (como cuando la regla está apagada).
            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                timeScale = 1f,
                ignoreSave = true,
                seed = 5,
                grandmaTutorial = false
            };

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameController game = GameController.Instance;
            GameSim sim = game.Sim;
            Assert.IsFalse(sim.InTutorial);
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
            Assert.IsFalse(game.dialogue.IsOpen, "Sin la abuela no hay cuadro de diálogo");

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
        [Timeout(300000)]
        public IEnumerator Settings_SwitchToEnglish_TurnThingsOff_AndTheMusicFollowsTheDay()
        {
            GameController.TestOverrides = new GameController.Overrides
            {
                botPlays = false,
                botReactionDelay = 0f,
                botMenuSeconds = 0.4f,
                timeScale = 1f,
                ignoreSave = true,
                seed = 1234,
                language = Language.Spanish
            };

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameController game = GameController.Instance;
            GameSim sim = game.Sim;
            SettingsView settings = game.settings;
            MusicPlayer music = game.music;
            Assert.IsNotNull(settings, "La escena tiene el menú de ajustes");
            Assert.IsNotNull(music, "La escena tiene la música");
            Assert.IsNotNull(music.grandma, "abuela.wav");
            Assert.IsNotNull(music.kitchen, "cocina.wav");
            Assert.IsNotNull(music.rush, "lleno.wav");
            Assert.IsNotNull(music.closing, "cierre.wav");
            Assert.AreEqual(Language.Spanish, Loc.Current);
            Assert.IsTrue(game.dialogue.IsBlocking, "La abuela se presenta");
            Assert.AreEqual(MusicCue.Grandma, music.Cue, "Con la abuela suena su música");
            Assert.AreSame(music.grandma, music.Playing);
            Assert.IsTrue(settings.gearButton.gameObject.activeInHierarchy, "El engranaje está a la vista");

            // El engranaje abre los ajustes encima de todo y el día se detiene.
            settings.gearButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(settings.IsOpen);
            Assert.IsTrue(sim.UserPaused, "Con los ajustes abiertos, el día se detiene");
            EventSystem events = EventSystem.current;
            var hits = new List<RaycastResult>();
            events.RaycastAll(new PointerEventData(events) { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f) }, hits);
            Assert.Greater(hits.Count, 0);
            Assert.IsNotNull(hits[0].gameObject.GetComponentInParent<SettingsView>(), "Los ajustes tapan el diálogo y el joystick");
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture(game, "50-ajustes");

            // Inglés: los ajustes, la abuela y su página se traducen al momento.
            settings.englishButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(Language.English, Loc.Current);
            Assert.AreEqual("Settings", settings.titleText.text);
            Assert.AreEqual("Grandma", game.dialogue.nameText.text);
            StringAssert.StartsWith("Good morning", game.dialogue.bodyText.text, "La página que se estaba leyendo pasa al inglés");
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture(game, "51-ajustes-ingles");

            // Música: la primera barrita sola y otra vez la apaga; el ícono la devuelve.
            Button[] musicBars = BarButtons(settings.musicBars);
            musicBars[0].onClick.Invoke();
            Assert.AreEqual(1, GameSettings.MusicLevel);
            musicBars[0].onClick.Invoke();
            Assert.AreEqual(0, GameSettings.MusicLevel, "Tocar la única barrita prendida apaga la música");
            settings.musicIcon.onClick.Invoke();
            Assert.AreEqual(1, GameSettings.MusicLevel, "El ícono vuelve a prenderla donde estaba");
            settings.musicIcon.onClick.Invoke();
            Assert.AreEqual(0, GameSettings.MusicLevel);

            // Efectos a 3 de 5.
            BarButtons(settings.soundBars)[2].onClick.Invoke();
            Assert.AreEqual(3, GameSettings.SfxLevel);
            Assert.AreEqual(0.6f, GameSettings.SfxVolume, 0.001f);

            // Vibración apagada: nada vibra; al volver a prenderla, vibra una vez para que se sienta.
            int vibrations = Haptics.Count;
            settings.vibrationButton.onClick.Invoke();
            Assert.IsFalse(GameSettings.Haptics);
            Haptics.Play(HapticKind.Heavy);
            Assert.AreEqual(vibrations, Haptics.Count, "Sin vibración no vibra");
            yield return null;
            yield return Capture(game, "52-ajustes-apagados");
            settings.vibrationButton.onClick.Invoke();
            Assert.IsTrue(GameSettings.Haptics);
            Assert.AreEqual(vibrations + 1, Haptics.Count);
            musicBars[3].onClick.Invoke();
            Assert.AreEqual(4, GameSettings.MusicLevel);

            settings.doneButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsFalse(settings.IsOpen);
            Assert.IsFalse(sim.UserPaused);

            // El tutorial, en inglés.
            game.timeScale = 8f;
            game.botPlays = true;
            yield return WaitUntil(delegate { return sim.PendingNews.Count == 0 && !game.dialogue.IsBlocking; }, 20f, "pasar la presentación de la abuela");
            yield return WaitUntil(delegate { return sim.Player.station == sim.FindStation(StationType.Kneading) && game.dialogue.IsOpen; }, 20f, "ir a amasar con la abuela");
            string said = game.dialogue.bodyText.text;
            Assert.IsTrue(said == Texts.Grandma(AdviceKind.Knead) || said == Texts.Grandma(AdviceKind.TakeDough), "La abuela explica en inglés: " + said);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture(game, "53-abuela-ingles");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Closing && sim.LastResult != null && sim.LastResult.tutorial; }, 90f, "terminar el tutorial");
            game.botPlays = false;
            yield return null;
            yield return null;
            Assert.IsTrue(game.dialogue.ShowingStory);
            Assert.IsFalse(settings.gearButton.gameObject.activeSelf, "Durante la historia no hay engranaje");
            Assert.AreEqual(MusicCue.Grandma, music.Cue, "La historia sigue con la música de la abuela");
            yield return new WaitForSecondsRealtime(2f);
            StringAssert.Contains("first bread", game.dialogue.storyText.text);
            yield return Capture(game, "54-historia-ingles");

            // Día 1: cocina al preparar, lleno con la tienda abierta y cierre al cerrar el local.
            game.botPlays = true;
            yield return WaitUntil(delegate { return !sim.InTutorial && sim.Phase == Phase.Prep; }, 30f, "terminar la historia");
            yield return null;
            Assert.AreEqual(MusicCue.Kitchen, music.Cue);
            Assert.AreSame(music.kitchen, music.Playing, "En la preparación suena cocina");
            Assert.AreEqual("Day 1", game.hud.dayText.text);
            yield return WaitGameSeconds(sim, 14f);
            yield return Capture(game, "55-dia1-ingles");

            int vibrationsBefore = Haptics.Count;
            yield return WaitUntil(delegate { return sim.Phase == Phase.Open; }, 30f, "abrir la tienda");
            yield return null;
            Assert.AreEqual(MusicCue.Rush, music.Cue);
            Assert.AreSame(music.rush, music.Playing, "Con la tienda abierta suena lleno");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Cleanup || sim.Phase == Phase.Closing; }, 120f, "atender a todos");
            yield return null;
            Assert.AreEqual(MusicCue.Closing, music.Cue, "Al cerrar el local suena cierre");
            Assert.AreSame(music.closing, music.Playing);
            Assert.Greater(Haptics.Count, vibrationsBefore, "Cobrar y los anillos listos vibran");

            yield return WaitUntil(delegate { return sim.Phase == Phase.Closing; }, 60f, "cerrar la caja");
            game.botPlays = false;
            yield return null;
            Assert.AreSame(music.closing, music.Playing, "El menú del cierre sigue con la misma pista");
            Assert.IsTrue(game.closingMenu.IsOpen);
            Assert.IsTrue(settings.gearButton.gameObject.activeInHierarchy, "El engranaje queda sobre la banda del cierre");
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual("Day 1 cleared", game.closingMenu.titleText.text);
            yield return Capture(game, "56-resultado-ingles");

            game.closingMenu.OpenShop();
            yield return null;
            Assert.AreEqual("Shopping for day 2", game.closingMenu.titleText.text);
            yield return Capture(game, "57-compras-ingles");

            // De vuelta al español desde el cierre: la tienda se vuelve a escribir.
            settings.gearButton.onClick.Invoke();
            yield return null;
            settings.spanishButton.onClick.Invoke();
            settings.doneButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(Language.Spanish, Loc.Current);
            Assert.AreEqual("Compras para el día 2", game.closingMenu.titleText.text);
            yield return Capture(game, "58-compras-espanol");
        }

        static Button[] BarButtons(Image[] bars)
        {
            var buttons = new Button[bars.Length];
            for (int i = 0; i < bars.Length; i++)
            {
                buttons[i] = bars[i].GetComponentInParent<Button>(true);
                Assert.IsNotNull(buttons[i], "Cada barrita se puede tocar");
            }
            return buttons;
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
            CaptureMode capture = CaptureMode.Begin(game);
            yield return null;
            capture.Snap(name);
            capture.End();
        }

        /// <summary>
        /// Pone la cámara y la interfaz en el tamaño de la captura (retrato, 540 × 960). En el modo batch
        /// la pantalla es apaisada: mientras dure, la interfaz se arma como en el teléfono.
        /// </summary>
        class CaptureMode
        {
            Camera camera;
            PixelPerfectCamera pixel;
            bool pixelWasOn;
            float size;
            RenderTexture target;
            CanvasScaler scaler;
            Canvas canvas;
            float scale;

            public static CaptureMode Begin(GameController game)
            {
                var c = new CaptureMode();
                c.camera = Camera.main;
                Assert.IsNotNull(c.camera, "Falta la cámara principal");

                c.pixel = c.camera.GetComponent<PixelPerfectCamera>();
                c.pixelWasOn = c.pixel != null && c.pixel.enabled;
                if (c.pixelWasOn) c.pixel.enabled = false;
                c.size = c.camera.orthographicSize;
                c.camera.orthographicSize = 10f;

                c.target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                c.camera.targetTexture = c.target;

                // La interfaz se escala a mano al tamaño de la captura.
                c.scaler = game.hud.GetComponentInParent<CanvasScaler>();
                c.canvas = c.scaler.GetComponent<Canvas>();
                c.scale = c.canvas.scaleFactor;
                c.scaler.enabled = false;
                c.canvas.scaleFactor = Width / 360f;
                return c;
            }

            public void Snap(string name)
            {
                Canvas.ForceUpdateCanvases();
                camera.Render();

                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;
                var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply();
                RenderTexture.active = previous;

                string folder = Path.Combine(Application.dataPath, "..", "Logs", "captures");
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
                UnityEngine.Object.Destroy(texture);
            }

            public void End()
            {
                camera.targetTexture = null;
                camera.orthographicSize = size;
                if (pixelWasOn) pixel.enabled = true;
                canvas.scaleFactor = scale;
                scaler.enabled = true;
                target.Release();
                UnityEngine.Object.Destroy(target);
            }
        }
    }
}
