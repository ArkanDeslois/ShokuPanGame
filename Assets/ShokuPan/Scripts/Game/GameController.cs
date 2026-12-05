using System.Collections.Generic;
using ShokuPan.Core;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace ShokuPan.Game
{
    /// <summary>
    /// Une todo: carga los datos y el guardado, crea la simulación, le pasa el joystick en cada frame
    /// y avisa a las vistas. Las reglas están en ShokuPan.Core.GameSim.
    /// </summary>
    public class GameController : MonoBehaviour
    {
        [Header("Datos")]
        public GameDataAsset data;
        public ArtLibrary art;

        [Header("Escena")]
        public KitchenLayoutSource layout;
        public KitchenView kitchen;
        public HudView hud;
        public JoystickView joystick;
        public PopupView popup;
        public ClosingMenuView closingMenu;
        public DialogueView dialogue;
        public SettingsView settings;
        public PhaseLighting lighting;
        public Sfx sfx;
        public MusicPlayer music;

        [Header("Pruebas")]
        [Tooltip("El bot juega solo: modo demo y pruebas automáticas.")]
        public bool botPlays;
        [Tooltip("Segundos que tarda el bot en reaccionar a cada cambio (0 = experto).")]
        public float botReactionDelay = 0.3f;
        [Tooltip("Segundos que el bot deja ver cada menú antes de seguir.")]
        public float botMenuSeconds = 1.5f;
        [Range(0.25f, 16f)] public float timeScale = 1f;
        [Tooltip("No lee ni escribe el guardado.")]
        public bool ignoreSave;
        [Tooltip("Semilla de los clientes de una partida nueva; 0 = al azar.")]
        public int seed;

        /// <summary>Opciones que las pruebas automáticas fijan antes de cargar la escena.</summary>
        public class Overrides
        {
            public bool botPlays = true;
            public float botReactionDelay;
            public float botMenuSeconds = 0.4f;
            public float timeScale = 1f;
            public bool ignoreSave = true;
            public int seed = 1234;
            /// <summary>Partida con la que arrancar (por ejemplo, un día avanzado); null = partida nueva.</summary>
            public SaveState save;
            /// <summary>La partida nueva empieza con el tutorial de la abuela (como la del jugador).</summary>
            public bool grandmaTutorial = true;
            /// <summary>Idioma con el que arranca (las pruebas no leen ni guardan los ajustes del editor).</summary>
            public Language language = Language.Spanish;
        }

        public static Overrides TestOverrides;
        public static GameController Instance { get; private set; }
        public GameSim Sim { get; private set; }

        BotPlayer bot;
        NewsItem shownNews;
        float menuTimer;
        bool botShopped;
        DayResult storyFor;
        bool withTutorial = true;

        void Awake()
        {
            Instance = this;
            Application.targetFrameRate = 60;
            EnsureEventSystem();

            if (TestOverrides != null)
            {
                botPlays = TestOverrides.botPlays;
                botReactionDelay = TestOverrides.botReactionDelay;
                botMenuSeconds = TestOverrides.botMenuSeconds;
                timeScale = TestOverrides.timeScale;
                ignoreSave = TestOverrides.ignoreSave;
                seed = TestOverrides.seed;
                withTutorial = TestOverrides.grandmaTutorial;
            }

            // Los ajustes del jugador (idioma, volumen, vibración) van antes de que las vistas escriban.
            GameSettings.Load(!ignoreSave, TestOverrides != null ? TestOverrides.language : (Language?)null);

            GameConfig config = data != null && !data.IsOutdated ? data.config : GameConfig.CreateDefault();
            if (data != null && data.IsOutdated)
                Debug.LogWarning("[ShokuPan] GameData es de una versión anterior; se usan las tablas por defecto. "
                                 + "Corre ShokuPan > Regenerar escena del prototipo para actualizarlo.", data);
            KitchenLayout kitchenLayout = layout != null ? layout.Build() : KitchenLayout.CreateDefault();

            SaveStore.SaveFile file = ignoreSave ? null : SaveStore.Load();
            // Una partida nueva empieza con la abuela: el tutorial va antes del día 1.
            SaveState save = file != null
                ? file.current
                : SaveState.NewGame(config, seed != 0 ? seed : System.Environment.TickCount, withTutorial);
            if (TestOverrides != null && TestOverrides.save != null) save = TestOverrides.save;

            Sim = new GameSim(config, kitchenLayout, save, file != null ? file.night : null);
            Sim.SaveRequested = WriteSave;
            bot = new BotPlayer { reactionDelay = botReactionDelay };

            UiFactory.UseFont(art);   // antes de que las vistas creen textos en juego
            hud.Bind(art);
            if (dialogue != null) dialogue.Bind(sfx);
            kitchen.Bind(Sim, art, hud, dialogue, layout != null ? layout.stations : new List<StationView>());
            closingMenu.Bind(Sim, art, sfx);
            if (settings != null) settings.Bind(art, sfx);
            popup.Hide();
            Loc.Changed += OnLanguageChanged;

            Sim.Resume();
            if (lighting != null) lighting.Apply(Sim.Phase, 0f, true);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Loc.Changed -= OnLanguageChanged;
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (Sim == null) return;
            if (!Mathf.Approximately(Time.timeScale, timeScale)) Time.timeScale = timeScale;

            // Con los ajustes abiertos el día se detiene; durante la historia no hay engranaje.
            bool settingsOpen = settings != null && settings.IsOpen;
            Sim.UserPaused = settingsOpen;
            if (settings != null) settings.SetGearVisible(dialogue == null || !dialogue.ShowingStory);

            SyncMenus();
            if (music != null) music.SetCue(CueNow());

            // Pasos cortos para que el juego se comporte igual aunque el frame sea largo o esté acelerado.
            float remaining = Mathf.Min(Time.deltaTime, 0.5f);
            Vector2 stick = ReadStick();
            for (int guard = 0; remaining > 0.0001f && guard < 32 && !Sim.IsPaused; guard++)
            {
                float step = Mathf.Min(remaining, 0.05f);
                remaining -= step;
                Vec2 input = botPlays ? bot.Decide(Sim, step) : new Vec2(stick.x, stick.y);
                Sim.Tick(step, input);
            }

            float dt = Time.deltaTime;
            kitchen.Refresh(dt);
            hud.Refresh(Sim);
            if (lighting != null) lighting.Apply(Sim.Phase, dt, false);
            DrainEvents();
        }

        void DrainEvents()
        {
            List<GameEvent> events = Sim.Events;
            for (int i = 0; i < events.Count; i++)
            {
                if (sfx != null) sfx.Play(events[i]);
                Haptics.Play(events[i], Sim);
                kitchen.OnEvent(events[i]);
                hud.OnEvent(events[i]);
            }
            events.Clear();
        }

        // ------------------------------------------------------------------
        // Menús: novedades y cierre
        // ------------------------------------------------------------------

        void SyncMenus()
        {
            if (Sim.PendingNews.Count > 0)
            {
                NewsItem news = Sim.PendingNews[0];
                if (news != shownNews)
                {
                    shownNews = news;
                    menuTimer = 0f;
                    ShowNews(news);
                }
            }
            else if (shownNews != null)
            {
                shownNews = null;
                popup.Hide();
            }

            // Al terminar el tutorial de la abuela no hay cierre: una historia lleva al día 1.
            DayResult result = Sim.LastResult;
            if (Sim.Phase == Phase.Closing && result != null && result.tutorial && storyFor != result)
            {
                storyFor = result;
                menuTimer = 0f;
                if (dialogue != null) dialogue.ShowStory(Texts.Story, StoryPictures(), delegate { Sim.FinishClosing(); });
                else Sim.FinishClosing();
            }

            closingMenu.Sync();

            bool menuOpen = popup.IsOpen || closingMenu.IsOpen || (dialogue != null && dialogue.IsBlocking);
            if (!menuOpen) menuTimer = 0f;
            else if (botPlays && (settings == null || !settings.IsOpen)) BotMenus();
        }

        /// <summary>
        /// La música de cada momento: la abuela en el tutorial (y su historia), cocina en la
        /// preparación, lleno con la tienda abierta y cierre al cerrar el local y en el menú del cierre.
        /// </summary>
        MusicCue CueNow()
        {
            DayResult result = Sim.LastResult;
            if (Sim.InTutorial || (Sim.Phase == Phase.Closing && result != null && result.tutorial)) return MusicCue.Grandma;
            switch (Sim.Phase)
            {
                case Phase.Prep: return MusicCue.Kitchen;
                case Phase.Open: return MusicCue.Rush;
                default: return MusicCue.Closing;   // cerrar el local, el menú del cierre y el día perdido
            }
        }

        /// <summary>Cambió el idioma en los ajustes: cada vista vuelve a escribir lo que muestra.</summary>
        void OnLanguageChanged()
        {
            hud.Relocalize();
            closingMenu.Relocalize();
            if (dialogue != null) dialogue.Relocalize(dialogue.ShowingStory ? Texts.Story : Texts.GrandmaIntro);
            if (popup.IsOpen && shownNews != null)
                popup.SetTexts(Texts.NewsTitle(shownNews, Sim.Config, Sim.Day), Texts.NewsBody(shownNews, Sim.Config));
            if (settings != null) settings.Relocalize();
        }

        /// <summary>Un dibujo por página de la historia: el primer pan, nada, la abuela y el panadero.</summary>
        Sprite[] StoryPictures()
        {
            return new[] { art.Bread("shokupan") ?? art.Get("bread"), null, art.TryGet("grandma_face"), art.TryGet("baker_down_0") ?? art.Get("baker") };
        }

        void ShowNews(NewsItem news)
        {
            // Con la abuela, la bienvenida es ella hablando.
            if (news.kind == NewsKind.Tutorial && Sim.InTutorial && dialogue != null)
            {
                dialogue.ShowPages(Texts.GrandmaIntro, delegate { Sim.DismissNews(); });
                return;
            }

            Sprite icon = null;
            Color color = Color.white;
            switch (news.kind)
            {
                case NewsKind.NewRecipe:
                {
                    // El pan de la receta, grande: así se reconoce después en la vitrina y en los pedidos.
                    RecipeDef recipe = Sim.Config.GetRecipe(news.recipeId);
                    icon = art.Bread(news.recipeId);
                    if (icon == null)
                    {
                        icon = art.Get("bread");
                        color = Palette.FromHex(recipe != null ? recipe.colorHex : null, Palette.Gold);
                    }
                    break;
                }
                case NewsKind.Vip:
                    icon = art.Get("crown");
                    break;
                case NewsKind.Tutorial:
                    icon = art.Get("baker");
                    break;
                default:
                    icon = art.Get("coin");
                    break;
            }

            popup.Show(Texts.NewsTitle(news, Sim.Config, Sim.Day), Texts.NewsBody(news, Sim.Config), icon, color,
                       delegate { Sim.DismissNews(); });
        }

        /// <summary>El bot también pasa los menús, dejándolos ver un momento.</summary>
        void BotMenus()
        {
            menuTimer += Mathf.Min(Time.unscaledDeltaTime, 0.1f);   // un frame largo no debe saltarse el menú
            if (menuTimer < botMenuSeconds) return;
            menuTimer = 0f;

            if (dialogue != null && dialogue.IsBlocking)
            {
                dialogue.Advance();   // un toque completa la página; el siguiente pasa a la otra
                return;
            }

            if (popup.IsOpen)
            {
                popup.Confirm();
                return;
            }

            if (Sim.Phase == Phase.Failed)
            {
                closingMenu.Retry();
                botShopped = false;
                return;
            }

            if (Sim.Phase != Phase.Closing) return;
            if (!closingMenu.ShowingShop)
            {
                closingMenu.OpenShop();
                botShopped = false;
            }
            else if (!botShopped)
            {
                BotPlayer.Shop(Sim);
                closingMenu.RefreshShop();
                botShopped = true;
            }
            else
            {
                botShopped = false;
                closingMenu.OpenNextDay();
            }
        }

        // ------------------------------------------------------------------
        // Entrada
        // ------------------------------------------------------------------

        Vector2 ReadStick()
        {
            Vector2 value = joystick != null ? joystick.Value : Vector2.zero;
            Vector2 keys = ReadKeyboard();
            return keys.sqrMagnitude > 0.01f ? keys.normalized : value;
        }

        /// <summary>WASD o flechas, para probar en el editor sin tocar la pantalla.</summary>
        static Vector2 ReadKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;
            if (k == null) return Vector2.zero;
            float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f)
                      - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
            float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f)
                      - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#else
            return Vector2.zero;
#endif
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        // ------------------------------------------------------------------
        // Guardado
        // ------------------------------------------------------------------

        void WriteSave()
        {
            if (!ignoreSave) SaveStore.Save(Sim.Save, Sim.NightSnapshot);
        }

        [ContextMenu("Borrar guardado")]
        void DeleteSave()
        {
            SaveStore.Delete();
            Debug.Log("Guardado borrado: " + SaveStore.Path);
        }
    }
}
