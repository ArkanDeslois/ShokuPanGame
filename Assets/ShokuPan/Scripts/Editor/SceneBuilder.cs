using System.Collections.Generic;
using System.IO;
using ShokuPan.Core;
using ShokuPan.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShokuPan.EditorTools
{
    /// <summary>
    /// Genera la escena jugable del prototipo (Assets/ShokuPan/Scenes/Bakery.unity) con arte
    /// provisional: cámara pixel perfect, luces por fase, la cocina según KitchenLayout y la interfaz.
    /// Volver a generarla descarta los cambios hechos a mano en esa escena; los datos de balance
    /// (GameData.asset) no se tocan.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenePath = "Assets/ShokuPan/Scenes/Bakery.unity";
        public const string DataPath = "Assets/ShokuPan/Data/GameData.asset";
        public const string ArtLibraryPath = "Assets/ShokuPan/Data/ArtLibrary.asset";
        const string ArtFolder = "Assets/ShokuPan/Art/Placeholder";
        const string MaterialsPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/";

        const int OrderFloor = -100;
        const int OrderDecor = -50;
        const int OrderStation = 10;
        const int OrderPlayer = 40;
        const int OrderCounter = 60;

        static ArtLibrary art;
        static Material lit;
        static Material unlit;

        public static void Build()
        {
            ProjectSetup.Run();
            AssetDatabase.Refresh();

            GameDataAsset data = EnsureData();
            art = EnsureArtLibrary();

            // Tipografía pixel de todo el juego (también la de los textos que se crean en juego).
            TMPro.TMP_FontAsset font = FontSetup.Ensure();
            if (font != null)
            {
                art.font = font;
                art.fontOutline = FontSetup.OutlineMaterial(font);
                EditorUtility.SetDirty(art);
                FontSetup.MakeDefault(font);
            }
            UiFactory.UseFont(art);

            lit = AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath + "Sprite-Lit-Default.mat");
            unlit = AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath + "Sprite-Unlit-Default.mat");
            if (lit == null || unlit == null) Debug.LogWarning("[ShokuPan] No se encontraron los materiales de sprites de URP.");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera camera = BuildCamera();

            Light2D global;
            List<Light2D> lamps;
            BuildLights(out global, out lamps);
            BuildBackground();

            KitchenLayoutSource source;
            KitchenView kitchen;
            BuildKitchen(KitchenLayout.CreateDefault(), camera, out source, out kitchen);

            HudView hud;
            JoystickView joystick;
            ClosingMenuView closing;
            PopupView popup;
            DialogueView dialogue;
            SettingsView settings;
            BuildInterface(camera, out hud, out joystick, out closing, out popup, out dialogue, out settings);

            var game = new GameObject("Juego");
            Sfx sfx = game.AddComponent<Sfx>();
            MusicPlayer music = BuildMusic(game.transform);
            PhaseLighting lighting = game.AddComponent<PhaseLighting>();
            lighting.globalLight = global;
            lighting.lamps = lamps.ToArray();

            GameController controller = game.AddComponent<GameController>();
            controller.data = data;
            controller.art = art;
            controller.layout = source;
            controller.kitchen = kitchen;
            controller.hud = hud;
            controller.joystick = joystick;
            controller.popup = popup;
            controller.closingMenu = closing;
            controller.dialogue = dialogue;
            controller.settings = settings;
            controller.lighting = lighting;
            controller.sfx = sfx;
            controller.music = music;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------
        // Datos y arte
        // ------------------------------------------------------------------

        static GameDataAsset EnsureData()
        {
            var data = AssetDatabase.LoadAssetAtPath<GameDataAsset>(DataPath);
            if (data != null && !data.IsOutdated) return data;   // el balance editado a mano no se pisa

            if (data != null)
            {
                // Datos de una versión anterior (sin familias, plancha, etc.): se guarda una copia y se
                // ponen las tablas nuevas. Lo que se haya ajustado a mano queda en la copia.
                int old = data.config != null ? data.config.dataVersion : 0;
                string backup = Path.ChangeExtension(DataPath, null) + "_v" + old + "_respaldo.asset";
                AssetDatabase.DeleteAsset(backup);
                AssetDatabase.CopyAsset(DataPath, backup);
                data.config = GameConfig.CreateDefault();
                EditorUtility.SetDirty(data);
                Debug.LogWarning("[ShokuPan] GameData era de la versión " + old + "; se actualizó a la "
                                 + GameConfig.CurrentDataVersion + ". Copia de la anterior: " + backup);
                return data;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(DataPath));
            data = ScriptableObject.CreateInstance<GameDataAsset>();
            data.config = GameConfig.CreateDefault();
            AssetDatabase.CreateAsset(data, DataPath);
            return data;
        }

        static ArtLibrary EnsureArtLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<ArtLibrary>(ArtLibraryPath);
            if (library == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ArtLibraryPath));
                library = ScriptableObject.CreateInstance<ArtLibrary>();
                AssetDatabase.CreateAsset(library, ArtLibraryPath);
            }

            int found = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { ArtFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                library.Set(Path.GetFileNameWithoutExtension(path), sprite);
                found++;
            }

            if (found == 0)
                Debug.LogError("[ShokuPan] No hay sprites en " + ArtFolder + ". Corre Tools/placeholder_art.py y vuelve a generar la escena.");
            EditorUtility.SetDirty(library);
            return library;
        }

        // ------------------------------------------------------------------
        // Cámara, luces y fondo
        // ------------------------------------------------------------------

        static Camera BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);

            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = PixelSpace.ScreenHeight / PixelSpace.PixelsPerUnit * 0.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(0x2B, 0x1A, 0x10, 0xFF);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 50f;
            go.AddComponent<AudioListener>();

            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;

            // Resolución base de 180 × 320 escalada por enteros para que los píxeles queden nítidos.
            var pixel = go.AddComponent<PixelPerfectCamera>();
            pixel.assetsPPU = (int)PixelSpace.PixelsPerUnit;
            pixel.refResolutionX = PixelSpace.ScreenWidth;
            pixel.refResolutionY = PixelSpace.ScreenHeight;
            pixel.gridSnapping = PixelPerfectCamera.GridSnapping.None;
            pixel.cropFrame = PixelPerfectCamera.CropFrame.None;
            return camera;
        }

        static void BuildLights(out Light2D global, out List<Light2D> lamps)
        {
            Transform root = new GameObject("Luces").transform;

            var globalGo = new GameObject("Luz global");
            globalGo.transform.SetParent(root, false);
            global = globalGo.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            global.color = Color.white;
            global.intensity = 1f;

            // Lámparas cálidas: se encienden en la preparación.
            lamps = new List<Light2D>();
            Vector2[] spots = { Px(15f, 60f), Px(165f, 60f), Px(90f, 150f), Px(90f, 250f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var go = new GameObject("Lámpara " + (i + 1));
                go.transform.SetParent(root, false);
                go.transform.position = spots[i];

                var lamp = go.AddComponent<Light2D>();
                lamp.lightType = Light2D.LightType.Point;
                lamp.color = new Color(1f, 0.80f, 0.48f);
                lamp.intensity = 0f;
                lamp.pointLightInnerRadius = 0.8f;
                lamp.pointLightOuterRadius = 5.5f;
                lamp.falloffIntensity = 0.7f;
                lamp.shadowsEnabled = false;
                lamps.Add(lamp);

                if (i < 2) Sprite("Pantalla", go.transform, "lamp", spots[i], OrderDecor + 2, false);
            }
        }

        static void BuildBackground()
        {
            Transform root = new GameObject("Fondo").transform;

            // Con margen de sobra para pantallas más altas o más anchas que 9:16.
            Tiled("Pared", root, "wall", -64f, -96f, 308f, 170f, OrderFloor);
            Tiled("Piso", root, "floor", -64f, 74f, 308f, 170f, OrderFloor);
            Tiled("Calle", root, "street", -64f, 244f, 308f, 176f, OrderFloor);

            // El letrero de la tienda va a la izquierda: sobre las mesas de moldeado está la repisa
            // donde cada mesa muestra el pan que va a hacer.
            Sprite("Letrero", root, "sign", Px(30f, 34.5f), OrderDecor, true);
            Sprite("Repisa", root, "shelf", Px(108f, 44.5f), OrderDecor + 1, true);
            Sprite("Noren", root, "noren", Px(90f, 312f), OrderDecor, true);
        }

        // ------------------------------------------------------------------
        // Cocina
        // ------------------------------------------------------------------

        static void BuildKitchen(KitchenLayout defaults, Camera camera, out KitchenLayoutSource source, out KitchenView kitchen)
        {
            var root = new GameObject("Cocina");
            source = root.AddComponent<KitchenLayoutSource>();
            kitchen = root.AddComponent<KitchenView>();

            source.walkCenter = V(defaults.walkArea.Center);
            source.walkSize = new Vector2(defaults.walkArea.Width, defaults.walkArea.Height);

            Transform stations = Child("Estaciones", root.transform);
            List<FamilyDef> families = GameConfig.CreateDefault().families;
            for (int i = 0; i < defaults.stations.Count; i++)
            {
                StationPlacement place = defaults.stations[i];
                bool front = place.type == StationType.Vitrina || place.type == StationType.Counter;
                string name = StationName(place.type);
                if (place.type == StationType.Shaping)
                    name += " " + (place.index < families.Count ? families[place.index].name : (place.index + 1).ToString());
                else if (place.type == StationType.Kneading && place.index > 0)
                    name = "Puesto de matcha";

                SpriteRenderer body = Sprite(name, stations, StationSprite(place.type, place.index), V(place.body.Center),
                                             front ? OrderCounter : OrderStation, true);
                var view = body.gameObject.AddComponent<StationView>();
                view.type = place.type;
                view.index = place.index;
                view.body = body;
                view.bodySize = new Vector2(place.body.Width, place.body.Height);
                view.zoneOffset = V(place.zone.Center) - V(place.body.Center);
                view.zoneSize = new Vector2(place.zone.Width, place.zone.Height);
                source.stations.Add(view);
            }

            Transform marks = Child("Marcas", root.transform);
            source.playerStart = Marker("Inicio del panadero", marks, defaults.playerStart);
            source.customerEntry = Marker("Entrada de clientes", marks, defaults.customerEntry);
            for (int i = 0; i < defaults.queueSpots.Count; i++)
                source.queueSpots.Add(Marker("Fila " + (i + 1), marks, defaults.queueSpots[i]));

            var player = new GameObject("Panadero");
            player.transform.SetParent(root.transform, false);
            player.transform.position = V(defaults.playerStart);
            SpriteRenderer playerSprite = Sprite("Sprite", player.transform, "baker", V(defaults.playerStart), OrderPlayer, true);

            // Anillos, pedidos y avisos van en un canvas de mundo: nítidos y sin que los tiñan las luces.
            var world = new GameObject("InterfazDeMundo", typeof(RectTransform), typeof(Canvas));
            world.layer = LayerMask.NameToLayer("UI");
            world.transform.SetParent(root.transform, false);
            var canvas = world.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            canvas.sortingOrder = 500;
            var worldRect = (RectTransform)world.transform;
            worldRect.sizeDelta = new Vector2(PixelSpace.ScreenWidth * 2f, PixelSpace.ScreenHeight * 2f);
            worldRect.position = Vector3.zero;
            worldRect.localScale = Vector3.one / KitchenView.UiScale;

            kitchen.playerRoot = player.transform;
            kitchen.playerSprite = playerSprite;
            kitchen.worldUi = worldRect;
            kitchen.dynamicRoot = Child("Dinámico", root.transform);
            kitchen.litMaterial = lit;
            kitchen.unlitMaterial = unlit;
        }

        static string StationSprite(StationType type, int index)
        {
            switch (type)
            {
                case StationType.Kneading: return index > 0 ? "st_matcha" : "st_kneading";
                case StationType.Fermenter: return "st_fermenter";
                case StationType.Shaping: return "st_board";
                case StationType.Oven: return "st_oven";
                case StationType.Griddle: return "st_griddle";
                case StationType.Sink: return "st_sink";
                case StationType.Phone: return "st_phone";
                case StationType.Trash: return "st_trash";
                case StationType.Vitrina: return "st_vitrina";
                case StationType.Counter: return "st_counter";
                default: return "st_oven";
            }
        }

        static string StationName(StationType type)
        {
            switch (type)
            {
                case StationType.Kneading: return "Mesa de amasado";
                case StationType.Fermenter: return "Fermentadora";
                case StationType.Shaping: return "Moldeado";
                case StationType.Oven: return "Horno";
                case StationType.Griddle: return "Plancha";
                case StationType.Sink: return "Fregadero";
                case StationType.Phone: return "Teléfono";
                case StationType.Trash: return "Basura";
                case StationType.Vitrina: return "Vitrina";
                case StationType.Counter: return "Mostrador y caja";
                default: return type.ToString();
            }
        }

        // ------------------------------------------------------------------
        // Interfaz
        // ------------------------------------------------------------------

        static void BuildInterface(Camera camera, out HudView hud, out JoystickView joystick,
                                   out ClosingMenuView closing, out PopupView popup, out DialogueView dialogue,
                                   out SettingsView settings)
        {
            var go = new GameObject("Interfaz", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 1000;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PixelSpace.ScreenWidth * 2f, PixelSpace.ScreenHeight * 2f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            // El orden importa: lo último queda encima y recibe primero los toques.
            RectTransform joystickRect = UiFactory.Rect("Joystick", go.transform);
            UiFactory.Stretch(joystickRect);
            joystick = joystickRect.gameObject.AddComponent<JoystickView>();
            joystick.Build(art.Get("circle"));

            RectTransform hudRect = UiFactory.Rect("HUD", go.transform);
            UiFactory.Stretch(hudRect);
            hudRect.gameObject.AddComponent<SafeAreaFitter>();
            hud = hudRect.gameObject.AddComponent<HudView>();
            hud.Build(art);

            RectTransform closingRect = UiFactory.Rect("Menú del cierre", go.transform);
            UiFactory.Stretch(closingRect);
            closing = closingRect.gameObject.AddComponent<ClosingMenuView>();
            closing.Build(art);

            RectTransform popupRect = UiFactory.Rect("Novedades", go.transform);
            UiFactory.Stretch(popupRect);
            popup = popupRect.gameObject.AddComponent<PopupView>();
            popup.Build(art);

            // La abuela y la historia van encima de todo.
            RectTransform dialogueRect = UiFactory.Rect("Diálogo", go.transform);
            UiFactory.Stretch(dialogueRect);
            dialogue = dialogueRect.gameObject.AddComponent<DialogueView>();
            dialogue.Build(art);

            // Los ajustes, encima de todo: el engranaje se puede tocar en cualquier momento.
            RectTransform settingsRect = UiFactory.Rect("Ajustes", go.transform);
            UiFactory.Stretch(settingsRect);
            settingsRect.gameObject.AddComponent<SafeAreaFitter>();
            settings = settingsRect.gameObject.AddComponent<SettingsView>();
            settings.Build(art);
        }

        /// <summary>
        /// La música: las pistas de Assets/ShokuPan/Audio/Music, por nombre de archivo (abuela, cocina,
        /// lleno, cierre). Si falta alguna, ese momento queda en silencio (lleno usa cocina).
        /// </summary>
        static MusicPlayer BuildMusic(Transform parent)
        {
            var go = new GameObject("Música");
            go.transform.SetParent(parent, false);
            MusicPlayer music = go.AddComponent<MusicPlayer>();

            var clips = new Dictionary<string, AudioClip>();
            if (AssetDatabase.IsValidFolder(AudioImportSettings.MusicFolder))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioImportSettings.MusicFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip != null) clips[Path.GetFileNameWithoutExtension(path).ToLowerInvariant()] = clip;
                }
            }
            AudioClip found;
            music.grandma = clips.TryGetValue("abuela", out found) ? found : null;
            music.kitchen = clips.TryGetValue("cocina", out found) ? found : null;
            music.rush = clips.TryGetValue("lleno", out found) ? found : null;
            music.closing = clips.TryGetValue("cierre", out found) ? found : null;
            if (clips.Count == 0) Debug.LogWarning("[ShokuPan] No hay música en " + AudioImportSettings.MusicFolder + ".");
            return music;
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        static Vector2 V(Vec2 v)
        {
            return new Vector2(v.x, v.y);
        }

        /// <summary>Punto de la pantalla base (píxeles, origen arriba a la izquierda) en unidades de mundo.</summary>
        static Vector2 Px(float px, float py)
        {
            return V(PixelSpace.Point(px, py));
        }

        static Transform Child(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Transform Marker(string name, Transform parent, Vec2 position)
        {
            Transform marker = Child(name, parent);
            marker.position = V(position);
            return marker;
        }

        static SpriteRenderer Sprite(string name, Transform parent, string sprite, Vector2 position, int order, bool isLit)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = art.Get(sprite);
            renderer.sortingOrder = order;
            Material material = isLit ? lit : unlit;
            if (material != null) renderer.sharedMaterial = material;
            return renderer;
        }

        static void Tiled(string name, Transform parent, string sprite, float px, float py, float width, float height, int order)
        {
            RectF rect = PixelSpace.Rect(px, py, width, height);
            SpriteRenderer renderer = Sprite(name, parent, sprite, V(rect.Center), order, true);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.tileMode = SpriteTileMode.Continuous;
            renderer.size = new Vector2(rect.Width, rect.Height);
        }
    }
}
