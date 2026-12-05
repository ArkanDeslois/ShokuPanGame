using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// Ajustes: un engranaje arriba a la derecha (debajo de la barra; en el cierre queda sobre la
    /// banda del título) abre un panel con la música, los efectos, la vibración y el idioma. Mientras
    /// está abierto el día se detiene. El volumen va en cinco barritas; tocar el ícono lo apaga y
    /// lo vuelve a prender.
    /// </summary>
    public class SettingsView : MonoBehaviour
    {
        [Header("Engranaje")]
        public Button gearButton;

        [Header("Panel")]
        public GameObject panel;
        public RectTransform card;
        public Button dimButton;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI musicLabel;
        public TextMeshProUGUI soundsLabel;
        public TextMeshProUGUI vibrationLabel;
        public TextMeshProUGUI languageLabel;
        public Button musicIcon;
        public Button soundsIcon;
        public Image vibrationIcon;
        public Image[] musicBars;
        public Image[] soundBars;
        public Button vibrationButton;
        public Button spanishButton;
        public Button englishButton;
        public Button doneButton;

        const float BarWidth = 16f;
        const float BarGap = 6f;
        const float RowHeight = 52f;

        ArtLibrary art;
        Sfx sfx;
        bool bound;

        public bool IsOpen { get { return panel != null && panel.activeSelf; } }

        // ------------------------------------------------------------------
        // Jerarquía (se arma al generar la escena, en el editor)
        // ------------------------------------------------------------------

        public void Build(ArtLibrary art)
        {
            Sprite panelSprite = art.Get("panel");
            Sprite white = art.Get("white");

            // El engranaje, del color de la barra de arriba.
            gearButton = UiFactory.Button("Engranaje", transform, panelSprite, "", 10f, new Color(0.24f, 0.15f, 0.09f, 0.9f), Palette.Cream);
            UiFactory.Place((RectTransform)gearButton.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -63f), new Vector2(30f, 30f));
            Image gear = UiFactory.Image("Icono", gearButton.transform, art.Get("ui_gear"), Color.white);
            UiFactory.Place(gear.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));

            // El panel: fondo oscuro que cierra al tocarlo y la tarjeta encima (hermanos, para que un
            // toque en la tarjeta no llegue al fondo).
            RectTransform root = UiFactory.Rect("Panel", transform);
            UiFactory.Stretch(root);
            panel = root.gameObject;

            Image dim = UiFactory.Image("Fondo", root, white, Palette.Dim);
            dim.raycastTarget = true;
            UiFactory.Stretch(dim.rectTransform);
            dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            Navigation none = dimButton.navigation;
            none.mode = Navigation.Mode.None;
            dimButton.navigation = none;

            Image cardImage = UiFactory.Image("Tarjeta", root, panelSprite, Palette.Paper, true);
            cardImage.raycastTarget = true;
            card = cardImage.rectTransform;
            UiFactory.Place(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(300f, 380f));

            Image band = UiFactory.Image("Banda", card, panelSprite, Palette.Orange, true);
            UiFactory.Band(band.rectTransform, true, 0f, 44f);
            titleText = UiFactory.Text("Titulo", band.transform, Texts.SettingsTitle, 18f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.Stretch(titleText.rectTransform, 8f, 8f);

            // Música y efectos: ícono (apaga y prende), nombre y barritas.
            musicIcon = IconButton("Musica", card, art.Get("icon_music"), Row(0));
            musicLabel = RowLabel("Musica", card, Texts.Music, Row(0));
            musicBars = Bars("Musica", card, white, Row(0));

            soundsIcon = IconButton("Efectos", card, art.Get("icon_sound"), Row(1));
            soundsLabel = RowLabel("Efectos", card, Texts.Sounds, Row(1));
            soundBars = Bars("Efectos", card, white, Row(1));

            // Vibración: un botón Sí / No.
            vibrationIcon = UiFactory.Image("VibracionIcono", card, art.Get("icon_vibration"), Color.white);
            UiFactory.Place(vibrationIcon.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, Row(2)), new Vector2(24f, 24f));
            vibrationLabel = RowLabel("Vibracion", card, Texts.Vibration, Row(2));
            vibrationButton = UiFactory.Button("Vibracion", card, panelSprite, Texts.On, 14f, Palette.Orange, Color.white);
            UiFactory.Place((RectTransform)vibrationButton.transform, new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-16f, Row(2)), new Vector2(104f, 34f));

            // Idioma: el nombre arriba y los dos idiomas debajo, cada uno escrito en su idioma.
            Image globe = UiFactory.Image("IdiomaIcono", card, art.Get("icon_language"), Color.white);
            UiFactory.Place(globe.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, Row(3)), new Vector2(24f, 24f));
            languageLabel = RowLabel("Idioma", card, Texts.LanguageLabel, Row(3));
            float languageY = Row(3) - 42f;
            spanishButton = UiFactory.Button("Espanol", card, panelSprite, Loc.NativeName(Language.Spanish), 14f, Palette.Orange, Color.white);
            UiFactory.Place((RectTransform)spanishButton.transform, new Vector2(0.5f, 1f), new Vector2(1f, 0.5f), new Vector2(-6f, languageY), new Vector2(124f, 36f));
            englishButton = UiFactory.Button("English", card, panelSprite, Loc.NativeName(Language.English), 14f, Palette.Disabled, Palette.Ink);
            UiFactory.Place((RectTransform)englishButton.transform, new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(6f, languageY), new Vector2(124f, 36f));

            doneButton = UiFactory.Button("Listo", card, panelSprite, Texts.Done, 16f, Palette.Orange, Color.white);
            UiFactory.Place((RectTransform)doneButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(150f, 38f));

            panel.SetActive(false);
        }

        /// <summary>Centro de la fila i, medido desde arriba de la tarjeta.</summary>
        static float Row(int i)
        {
            return -72f - i * RowHeight;
        }

        static Button IconButton(string name, Transform card, Sprite icon, float y)
        {
            Image image = UiFactory.Image(name + "Icono", card, icon, Color.white);
            image.raycastTarget = true;
            UiFactory.Place(image.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, y), new Vector2(24f, 24f));
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            Navigation none = button.navigation;
            none.mode = Navigation.Mode.None;
            button.navigation = none;
            image.gameObject.AddComponent<ButtonJuice>();
            return button;
        }

        static TextMeshProUGUI RowLabel(string name, Transform card, string text, float y)
        {
            TextMeshProUGUI label = UiFactory.Text(name + "Nombre", card, text, 13f, Palette.Ink, TextAlignmentOptions.Left);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = label.fontSize * 0.7f;
            UiFactory.Place(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(48f, y), new Vector2(128f, 24f));
            return label;
        }

        /// <summary>Cinco barritas que crecen hacia la derecha; cada una se toca en toda la altura de la fila.</summary>
        static Image[] Bars(string name, Transform card, Sprite white, float y)
        {
            var bars = new Image[GameSettings.MaxLevel];
            float width = GameSettings.MaxLevel * BarWidth + (GameSettings.MaxLevel - 1) * BarGap;
            for (int i = 0; i < bars.Length; i++)
            {
                Image hit = UiFactory.Image(name + "Nivel" + (i + 1), card, white, new Color(1f, 1f, 1f, 0f));
                hit.raycastTarget = true;
                float x = -16f - width + i * (BarWidth + BarGap) - BarGap * 0.5f;
                UiFactory.Place(hit.rectTransform, new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(x, y), new Vector2(BarWidth + BarGap, 40f));
                var button = hit.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                Navigation none = button.navigation;
                none.mode = Navigation.Mode.None;
                button.navigation = none;

                float height = 10f + i * 4f;
                Image bar = UiFactory.Image("Barra", hit.transform, white, Palette.Orange);
                UiFactory.Place(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), new Vector2(0f, -13f), new Vector2(BarWidth, height));
                bars[i] = bar;
            }
            return bars;
        }

        // ------------------------------------------------------------------
        // En juego
        // ------------------------------------------------------------------

        public void Bind(ArtLibrary art, Sfx sfx)
        {
            this.art = art;
            this.sfx = sfx;
            if (!bound)
            {
                bound = true;
                gearButton.onClick.AddListener(Open);
                dimButton.onClick.AddListener(Close);
                doneButton.onClick.AddListener(Close);
                musicIcon.onClick.AddListener(delegate { GameSettings.ToggleMusic(); Tap(); });
                soundsIcon.onClick.AddListener(delegate { GameSettings.ToggleSfx(); Preview(); });
                for (int i = 0; i < musicBars.Length; i++)
                {
                    int level = i + 1;
                    Click(musicBars[i], delegate { GameSettings.SetMusicLevel(NextLevel(GameSettings.MusicLevel, level)); Tap(); });
                }
                for (int i = 0; i < soundBars.Length; i++)
                {
                    int level = i + 1;
                    Click(soundBars[i], delegate { GameSettings.SetSfxLevel(NextLevel(GameSettings.SfxLevel, level)); Preview(); });
                }
                vibrationButton.onClick.AddListener(ToggleVibration);
                spanishButton.onClick.AddListener(delegate { ChooseLanguage(Language.Spanish); });
                englishButton.onClick.AddListener(delegate { ChooseLanguage(Language.English); });
                GameSettings.Changed += Refresh;
            }
            panel.SetActive(false);
            Relocalize();
        }

        void OnDestroy()
        {
            if (bound) GameSettings.Changed -= Refresh;
        }

        static void Click(Image bar, UnityAction action)
        {
            Button button = bar.GetComponentInParent<Button>(true);
            if (button != null) button.onClick.AddListener(action);
        }

        /// <summary>Tocar la primera barrita cuando es la única prendida apaga el sonido.</summary>
        static int NextLevel(int current, int tapped)
        {
            return current == tapped && tapped == 1 ? 0 : tapped;
        }

        public void Open()
        {
            if (IsOpen) return;
            panel.SetActive(true);
            Refresh();
            Juice.PopIn(card, 0.25f);
            Tap();
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            Tap();
        }

        /// <summary>El engranaje se esconde durante la historia a pantalla completa.</summary>
        public void SetGearVisible(bool visible)
        {
            if (gearButton != null && gearButton.gameObject.activeSelf != visible) gearButton.gameObject.SetActive(visible);
        }

        void ToggleVibration()
        {
            GameSettings.SetHaptics(!GameSettings.Haptics);
            if (GameSettings.Haptics) Haptics.Play(HapticKind.Medium);   // se siente que volvió
            Tap();
        }

        void ChooseLanguage(Language language)
        {
            GameSettings.SetLanguage(language);
            Refresh();
            Tap();
        }

        void Tap()
        {
            if (sfx != null) sfx.Tap();
        }

        void Preview()
        {
            if (sfx != null) sfx.Preview();
        }

        /// <summary>Cambió el idioma: los nombres de las filas y los botones.</summary>
        public void Relocalize()
        {
            titleText.text = Texts.SettingsTitle;
            musicLabel.text = Texts.Music;
            soundsLabel.text = Texts.Sounds;
            vibrationLabel.text = Texts.Vibration;
            languageLabel.text = Texts.LanguageLabel;
            SetLabel(doneButton, Texts.Done);
            Refresh();
        }

        void Refresh()
        {
            if (art == null) return;
            PaintBars(musicBars, GameSettings.MusicLevel);
            PaintBars(soundBars, GameSettings.SfxLevel);
            SetIcon(musicIcon.targetGraphic as Image, GameSettings.MusicLevel > 0 ? "icon_music" : "icon_music_off");
            SetIcon(soundsIcon.targetGraphic as Image, GameSettings.SfxLevel > 0 ? "icon_sound" : "icon_sound_off");
            SetIcon(vibrationIcon, GameSettings.Haptics ? "icon_vibration" : "icon_vibration_off");

            bool on = GameSettings.Haptics;
            Paint(vibrationButton, on, on ? Texts.On : Texts.Off);
            Paint(spanishButton, Loc.Current == Language.Spanish, Loc.NativeName(Language.Spanish));
            Paint(englishButton, Loc.Current == Language.English, Loc.NativeName(Language.English));
        }

        static void PaintBars(Image[] bars, int level)
        {
            for (int i = 0; i < bars.Length; i++) bars[i].color = i < level ? Palette.Orange : Palette.Disabled;
        }

        void SetIcon(Image image, string sprite)
        {
            if (image == null) return;
            Sprite s = art.TryGet(sprite);
            if (s != null && image.sprite != s) image.sprite = s;
        }

        /// <summary>Elegido: naranja con letra blanca; si no, gris con letra oscura.</summary>
        static void Paint(Button button, bool selected, string text)
        {
            if (button == null) return;
            Graphic background = button.targetGraphic;
            if (background != null) background.color = selected ? Palette.Orange : Palette.Disabled;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = text;
                label.color = selected ? Color.white : Palette.Ink;
            }
        }

        static void SetLabel(Button button, string text)
        {
            TextMeshProUGUI label = button != null ? button.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (label != null) label.text = text;
        }
    }
}
