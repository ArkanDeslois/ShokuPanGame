using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// Cuadro de diálogo al estilo de los RPG de 16 bits: retrato, nombre y un texto que se escribe
    /// letra por letra con su tecleo. Tiene tres usos:
    /// - consejo: lo que dice la abuela durante el tutorial (no detiene el juego ni tapa el joystick);
    /// - páginas: la presentación de la abuela, que espera un toque entre página y página;
    /// - historia: texto a pantalla completa, en negro, que lleva del tutorial al día 1.
    /// Corre con el tiempo real: no depende de la velocidad del juego.
    /// </summary>
    public class DialogueView : MonoBehaviour
    {
        [Header("Cuadro")]
        public RectTransform box;
        public Image portrait;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI bodyText;
        public Image nextIcon;
        [Tooltip("Tapa la pantalla mientras se esperan toques: el toque avanza el texto y no llega al joystick.")]
        public Image catcher;

        [Header("Historia")]
        public RectTransform storyPanel;
        public CanvasGroup storyGroup;
        public Image storyIcon;
        public TextMeshProUGUI storyText;
        public Image storyNext;

        [Tooltip("Letras por segundo.")]
        public float charsPerSecond = 40f;

        enum Mode { None, Hint, Pages, Story }

        const float StoryFadeSeconds = 0.7f;
        const float LingerSeconds = 0.2f;

        Mode mode = Mode.None;
        Sfx sfx;
        string[] pages;
        Sprite[] icons;
        int page;
        Action onDone;
        string current = "";
        float typed;          // letras ya escritas (con fracción)
        int total;            // letras de la página
        float pause;          // pausa tras un signo de puntuación
        float blink;
        float linger = -1f;   // el cuadro espera un momento antes de cerrarse, por si llega otro consejo
        float storyAlpha;
        int storyFade;        // +1 aparece, -1 se desvanece, 0 quieta

        /// <summary>Espera toques (páginas o historia): el juego queda en pausa y el joystick tapado.</summary>
        public bool IsBlocking { get { return mode == Mode.Pages || mode == Mode.Story; } }

        /// <summary>Todavía se está escribiendo la página (la abuela "habla").</summary>
        public bool IsTyping { get { return mode != Mode.None && typed < total; } }

        public bool IsOpen { get { return mode != Mode.None; } }

        public bool ShowingStory { get { return mode == Mode.Story || storyFade != 0; } }

        // ------------------------------------------------------------------
        // Jerarquía (se arma al generar la escena, en el editor)
        // ------------------------------------------------------------------

        public void Build(ArtLibrary art)
        {
            Sprite white = art.Get("white");
            Sprite frame = art.Get("dialog");

            // Lo que tapa la pantalla va primero: el cuadro y la historia se dibujan encima.
            catcher = UiFactory.Image("Toque", transform, white, new Color(0f, 0f, 0f, 0.22f));
            catcher.raycastTarget = true;
            UiFactory.Stretch(catcher.rectTransform);
            var button = catcher.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            catcher.gameObject.SetActive(false);

            // El cuadro, abajo a la izquierda: deja ver al primero de la fila, frente a la caja.
            RectTransform safe = UiFactory.Rect("ZonaSegura", transform);
            UiFactory.Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            Image back = UiFactory.Image("Cuadro", safe, frame, Color.white, true);
            back.pixelsPerUnitMultiplier = 3.125f;   // 1 píxel del marco = 2 unidades del canvas, como el mundo
            box = back.rectTransform;
            UiFactory.Place(box, Vector2.zero, Vector2.zero, new Vector2(8f, 8f), new Vector2(232f, 124f));

            Image portraitFrame = UiFactory.Image("Marco", box, frame, Color.white, true);
            portraitFrame.pixelsPerUnitMultiplier = 3.125f;
            UiFactory.Place(portraitFrame.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -8f), new Vector2(46f, 46f));
            portrait = UiFactory.Image("Retrato", portraitFrame.transform, art.Get("grandma_face"), Color.white);
            portrait.preserveAspect = true;
            UiFactory.Place(portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));

            nameText = UiFactory.Text("Nombre", box, Texts.GrandmaName, 10f, Palette.Gold, TextAlignmentOptions.TopLeft);
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.Place(nameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60f, -9f), new Vector2(160f, 18f));

            bodyText = UiFactory.Text("Texto", box, "", 10f, Palette.Cream, TextAlignmentOptions.TopLeft);
            RectTransform body = bodyText.rectTransform;
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(60f, 12f);
            body.offsetMax = new Vector2(-10f, -28f);
            bodyText.lineSpacing = -8f;

            nextIcon = UiFactory.Image("Seguir", box, art.Get("ui_next"), Palette.Gold);
            UiFactory.Place(nextIcon.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 8f), new Vector2(14f, 8f));
            nextIcon.enabled = false;
            box.gameObject.SetActive(false);

            // La historia: pantalla negra con un dibujo y el texto al centro.
            Image story = UiFactory.Image("Historia", transform, white, new Color(0.07f, 0.05f, 0.04f, 1f));
            storyPanel = story.rectTransform;
            UiFactory.Stretch(storyPanel);
            storyGroup = story.gameObject.AddComponent<CanvasGroup>();
            storyGroup.blocksRaycasts = false;
            storyGroup.interactable = false;

            storyIcon = UiFactory.Image("Dibujo", storyPanel, art.Get("bread"), Color.white);
            storyIcon.preserveAspect = true;
            UiFactory.Place(storyIcon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 74f), new Vector2(72f, 72f));

            storyText = UiFactory.Text("Texto", storyPanel, "", 14f, Palette.Cream, TextAlignmentOptions.Top);
            UiFactory.Place(storyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, 14f), new Vector2(300f, 140f));

            storyNext = UiFactory.Image("Seguir", storyPanel, art.Get("ui_next"), Palette.Gold);
            UiFactory.Place(storyNext.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(21f, 12f));
            storyNext.enabled = false;
            storyPanel.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        // En juego
        // ------------------------------------------------------------------

        public void Bind(Sfx sfx)
        {
            this.sfx = sfx;
            if (nameText != null) nameText.text = Texts.GrandmaName;
        }

        /// <summary>
        /// Cambió el idioma: el nombre y, si hay páginas o historia esperando, la página actual se
        /// vuelven a escribir con el texto nuevo (mismas páginas, en el otro idioma).
        /// </summary>
        public void Relocalize(string[] samePages)
        {
            if (nameText != null) nameText.text = Texts.GrandmaName;
            if (!IsBlocking || pages == null || samePages == null || samePages.Length != pages.Length) return;
            pages = samePages;
            bool complete = typed >= total;
            StartText(CurrentLabel, pages[page]);
            if (complete)
            {
                typed = total;
                pause = 0f;
                CurrentLabel.maxVisibleCharacters = total;
            }
        }

        void Awake()
        {
            if (catcher != null)
            {
                Button button = catcher.GetComponent<Button>();
                if (button != null) button.onClick.AddListener(Advance);
            }
        }

        /// <summary>
        /// Consejo que no detiene el juego. Vacío lo cierra. Mientras haya páginas o historia no hace
        /// nada: la cocina lo vuelve a pedir en cada frame, así que aparece cuando terminan.
        /// </summary>
        public void Say(string text)
        {
            text = text ?? "";
            if (IsBlocking) return;
            if (text.Length == 0)
            {
                if (mode == Mode.Hint) Close();
                return;
            }
            if (mode == Mode.Hint && text == current) return;

            bool opening = !box.gameObject.activeSelf;
            mode = Mode.Hint;
            pages = null;
            linger = -1f;
            catcher.gameObject.SetActive(false);
            box.gameObject.SetActive(true);
            if (opening) Juice.PopIn(box, 0.22f);
            StartText(bodyText, text);
            Juice.Punch(portrait.transform, 0.15f, 0.22f);
        }

        /// <summary>Páginas que esperan un toque cada una; al terminar llama a onDone.</summary>
        public void ShowPages(string[] texts, Action onDone)
        {
            if (texts == null || texts.Length == 0)
            {
                if (onDone != null) onDone();
                return;
            }
            bool opening = !box.gameObject.activeSelf;
            mode = Mode.Pages;
            pages = texts;
            icons = null;
            page = 0;
            this.onDone = onDone;
            linger = -1f;
            catcher.gameObject.SetActive(true);
            box.gameObject.SetActive(true);
            if (opening) Juice.PopIn(box, 0.25f);
            ShowPage();
        }

        /// <summary>Historia a pantalla completa (un dibujo opcional por página); al terminar llama a onDone y se desvanece.</summary>
        public void ShowStory(string[] texts, Sprite[] pictures, Action onDone)
        {
            if (texts == null || texts.Length == 0)
            {
                if (onDone != null) onDone();
                return;
            }
            mode = Mode.Story;
            pages = texts;
            icons = pictures;
            page = 0;
            this.onDone = onDone;
            linger = -1f;
            box.gameObject.SetActive(false);
            catcher.gameObject.SetActive(true);
            storyPanel.gameObject.SetActive(true);
            storyFade = 1;
            storyGroup.alpha = storyAlpha;
            ShowPage();
        }

        /// <summary>Un toque: completa la página que se está escribiendo o pasa a la siguiente.</summary>
        public void Advance()
        {
            if (!IsBlocking) return;
            if (typed < total)
            {
                typed = total;
                pause = 0f;
                CurrentLabel.maxVisibleCharacters = total;
                return;
            }
            page++;
            if (page < pages.Length)
            {
                ShowPage();
                if (sfx != null) sfx.Blip();
                return;
            }
            Finish();
        }

        TextMeshProUGUI CurrentLabel { get { return mode == Mode.Story ? storyText : bodyText; } }

        void ShowPage()
        {
            if (mode == Mode.Story)
            {
                Sprite picture = icons != null && page < icons.Length ? icons[page] : null;
                storyIcon.enabled = picture != null;
                if (picture != null)
                {
                    storyIcon.sprite = picture;
                    Juice.PopIn(storyIcon.transform, 0.35f);
                }
                StartText(storyText, pages[page]);
            }
            else
            {
                StartText(bodyText, pages[page]);
                Juice.Punch(portrait.transform, 0.15f, 0.22f);
            }
        }

        void StartText(TextMeshProUGUI label, string text)
        {
            current = text ?? "";
            total = current.Length;   // sin etiquetas: cada carácter del texto es uno visible
            typed = 0f;
            pause = 0.08f;
            blink = 0f;
            label.text = current;
            label.maxVisibleCharacters = 0;
        }

        void Finish()
        {
            Action done = onDone;
            onDone = null;
            if (mode == Mode.Story)
            {
                // Se desvanece y deja ver la panadería (onDone ya empezó el día).
                mode = Mode.None;
                pages = null;
                storyFade = -1;
                storyNext.enabled = false;
                catcher.gameObject.SetActive(false);
            }
            else
            {
                // El cuadro se queda un momento: si llega un consejo, sigue sin parpadear.
                mode = Mode.None;
                pages = null;
                nextIcon.enabled = false;
                catcher.gameObject.SetActive(false);
                linger = LingerSeconds;
            }
            if (done != null) done();
        }

        void Close()
        {
            mode = Mode.None;
            pages = null;
            linger = -1f;
            nextIcon.enabled = false;
            box.gameObject.SetActive(false);
            catcher.gameObject.SetActive(false);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            UpdateStoryFade(dt);

            if (mode == Mode.None)
            {
                if (linger >= 0f)
                {
                    linger -= dt;
                    if (linger < 0f) Close();
                }
                return;
            }

            if (typed < total)
            {
                if (pause > 0f) pause -= dt;
                else
                {
                    int before = (int)typed;
                    typed = Mathf.Min(total, typed + charsPerSecond * dt);
                    int after = (int)typed;
                    if (after > before)
                    {
                        char c = current[after - 1];
                        if (!char.IsWhiteSpace(c) && sfx != null) sfx.Blip();
                        pause = after < total ? PauseAfter(c) : 0f;
                        CurrentLabel.maxVisibleCharacters = after;
                    }
                }
            }

            // El triángulo para seguir parpadea cuando la página está completa y se espera un toque.
            Image next = mode == Mode.Story ? storyNext : nextIcon;
            blink += dt;
            bool on = IsBlocking && typed >= total && blink % 0.8f < 0.5f;
            if (next.enabled != on) next.enabled = on;
        }

        static float PauseAfter(char c)
        {
            switch (c)
            {
                case '.':
                case '!':
                case '?':
                    return 0.16f;
                case ',':
                case ';':
                case ':':
                    return 0.07f;
                default:
                    return 0f;
            }
        }

        void UpdateStoryFade(float dt)
        {
            if (storyFade == 0) return;
            storyAlpha = Mathf.Clamp01(storyAlpha + storyFade * dt / StoryFadeSeconds);
            storyGroup.alpha = storyAlpha;
            if (storyFade > 0 && storyAlpha >= 1f) storyFade = 0;
            if (storyFade < 0 && storyAlpha <= 0f)
            {
                storyFade = 0;
                storyPanel.gameObject.SetActive(false);
            }
        }
    }
}
