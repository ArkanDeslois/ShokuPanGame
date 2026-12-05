using System.Collections.Generic;
using ShokuPan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// Recursos arriba, como pide el GDD: monedas, ingredientes y clientes perdidos, más el día,
    /// la fase y las bandejas. No tiene botones: durante el día no hay menús.
    /// </summary>
    public class HudView : MonoBehaviour
    {
        [Header("Barra superior")]
        public RectTransform bar;
        public Image coinIcon;
        public TextMeshProUGUI coinsText;
        public TextMeshProUGUI dayText;
        public TextMeshProUGUI phaseText;
        public Image phaseFill;
        public RectTransform lostRow;
        public RectTransform stockRow;
        public TextMeshProUGUI traysText;
        public Image traysIcon;
        public TextMeshProUGUI dirtyText;
        public Image dirtyIcon;
        public TextMeshProUGUI starsText;

        [Header("Tutorial")]
        public Image tutorialBack;
        public TextMeshProUGUI tutorialText;

        ArtLibrary art;
        readonly List<Image> lostFaces = new List<Image>();
        readonly List<TextMeshProUGUI> stockTexts = new List<TextMeshProUGUI>();
        readonly List<string> stockIds = new List<string>();
        int stockDay = -1;
        int shownCoins = int.MinValue;
        int shownDay = -1;
        int shownStars = -1;
        int shownClean = -1;
        int shownDirty = -1;
        int shownPhaseKey = -1;
        string shownTutorial = "";
        readonly List<int> stockShown = new List<int>();
        float coinPunch;

        /// <summary>Posición en el mundo del contador de monedas, hacia donde saltan al cobrar.</summary>
        public Vector2 CoinWorldPosition
        {
            get { return coinIcon != null ? (Vector2)coinIcon.transform.position : Vector2.zero; }
        }

        /// <summary>Arma la jerarquía (se llama al generar la escena, en el editor).</summary>
        public void Build(ArtLibrary art)
        {
            Sprite panel = art.Get("panel");
            Sprite white = art.Get("white");

            Image back = UiFactory.Image("Barra", transform, panel, new Color(0.24f, 0.15f, 0.09f, 0.88f), true);
            bar = (RectTransform)back.transform;
            UiFactory.Band(bar, true, 4f, 46f, 4f, 4f);

            // Fila 1: monedas, día y fase, clientes perdidos.
            coinIcon = UiFactory.Image("Moneda", bar, art.Get("coin"), Color.white);
            UiFactory.Place((RectTransform)coinIcon.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, -5f), new Vector2(18f, 18f));
            coinsText = UiFactory.Text("Monedas", bar, "0", 17f, Palette.Cream, TextAlignmentOptions.Left, FontStyles.Bold);
            UiFactory.Place(coinsText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -3f), new Vector2(60f, 22f));

            dayText = UiFactory.Text("Dia", bar, "Día 1", 13f, Palette.Gold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.Place(dayText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(150f, 16f));
            phaseText = UiFactory.Text("Fase", bar, "", 10.5f, Palette.Cream);
            UiFactory.Place(phaseText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -15f), new Vector2(170f, 14f));

            lostRow = UiFactory.Rect("Perdidos", bar);
            UiFactory.Place(lostRow, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-6f, -6f), new Vector2(80f, 16f));

            // Fila 2: despensa, bandejas y estrellas.
            stockRow = UiFactory.Rect("Despensa", bar);
            UiFactory.Place(stockRow, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(8f, 5f), new Vector2(190f, 16f));

            traysIcon = UiFactory.Image("BandejasLimpias", bar, art.Get("tray_clean"), Color.white);
            UiFactory.Place((RectTransform)traysIcon.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-116f, 6f), new Vector2(20f, 15f));
            traysText = UiFactory.Text("Limpias", bar, "1", 12f, Palette.Cream, TextAlignmentOptions.Left, FontStyles.Bold);
            UiFactory.Place(traysText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-96f, 5f), new Vector2(18f, 16f));

            dirtyIcon = UiFactory.Image("BandejasSucias", bar, art.Get("tray_dirty"), Color.white);
            UiFactory.Place((RectTransform)dirtyIcon.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-74f, 6f), new Vector2(20f, 15f));
            dirtyText = UiFactory.Text("Sucias", bar, "0", 12f, Palette.Cream, TextAlignmentOptions.Left, FontStyles.Bold);
            UiFactory.Place(dirtyText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-54f, 5f), new Vector2(18f, 16f));

            Image star = UiFactory.Image("Estrella", bar, art.Get("star"), Color.white);
            UiFactory.Place((RectTransform)star.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-30f, 5f), new Vector2(16f, 16f));
            starsText = UiFactory.Text("Estrellas", bar, "0", 12f, Palette.Cream, TextAlignmentOptions.Left, FontStyles.Bold);
            UiFactory.Place(starsText.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 5f), new Vector2(22f, 16f));

            // Barra de avance de la fase, pegada al borde inferior de la barra.
            Image track = UiFactory.Image("AvanceFondo", bar, white, new Color(0f, 0f, 0f, 0.35f));
            RectTransform trackRect = (RectTransform)track.transform;
            trackRect.anchorMin = new Vector2(0f, 0f);
            trackRect.anchorMax = new Vector2(1f, 0f);
            trackRect.pivot = new Vector2(0.5f, 1f);
            trackRect.offsetMin = new Vector2(8f, -5f);
            trackRect.offsetMax = new Vector2(-8f, -2f);
            phaseFill = UiFactory.Image("Avance", track.transform, white, Palette.Gold);
            RectTransform fillRect = (RectTransform)phaseFill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            // Texto del tutorial, debajo de la barra.
            tutorialBack = UiFactory.Image("Tutorial", transform, panel, Palette.Dim, true);
            UiFactory.Band((RectTransform)tutorialBack.transform, true, 58f, 26f, 14f, 14f);
            tutorialText = UiFactory.Text("Texto", tutorialBack.transform, "", 12.5f, Palette.Cream, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.Stretch(tutorialText.rectTransform, 6f, 6f);
            tutorialBack.gameObject.SetActive(false);
        }

        public void Bind(ArtLibrary art)
        {
            this.art = art;
            lostFaces.Clear();
            UiFactory.Clear(lostRow);
            UiFactory.Clear(stockRow);
            stockDay = -1;
        }

        public void SetTutorialText(string text)
        {
            if (tutorialBack == null || text == shownTutorial) return;
            shownTutorial = text;
            bool show = !string.IsNullOrEmpty(text);
            tutorialBack.gameObject.SetActive(show);
            if (show) tutorialText.text = text;
        }

        public void OnEvent(GameEvent e)
        {
            if (e.type == GameEventType.CustomerServed) coinPunch = 1f;
        }

        public void Refresh(GameSim sim)
        {
            if (sim == null || art == null) return;
            Rules rules = sim.Config.rules;

            int coins = sim.Coins;
            if (coins != shownCoins)
            {
                shownCoins = coins;
                coinsText.text = coins.ToString();
                coinsText.color = coins < 0 ? Palette.Red : Palette.Cream;   // en rojo: fiado
            }
            coinPunch = Mathf.MoveTowards(coinPunch, 0f, Time.deltaTime * 4f);
            float scale = 1f + 0.35f * coinPunch;
            coinIcon.transform.localScale = new Vector3(scale, scale, 1f);

            if (sim.Day != shownDay)
            {
                shownDay = sim.Day;
                dayText.text = "Día " + sim.Day;
            }

            RefreshPhase(sim, rules);
            RefreshLost(sim, rules);
            RefreshStock(sim);

            if (sim.TraysClean != shownClean)
            {
                shownClean = sim.TraysClean;
                traysText.text = shownClean.ToString();
                traysText.color = shownClean == 0 ? Palette.Red : Palette.Cream;
            }
            if (sim.TraysDirty != shownDirty)
            {
                shownDirty = sim.TraysDirty;
                dirtyText.text = shownDirty.ToString();
            }
            if (sim.Save.stars != shownStars)
            {
                shownStars = sim.Save.stars;
                starsText.text = shownStars.ToString();
            }
        }

        void RefreshPhase(GameSim sim, Rules rules)
        {
            // El texto solo se rehace cuando cambia lo que muestra (la clave), no en cada frame.
            int key;
            float fraction;
            Color color;
            int left = 0;
            int total = Mathf.Max(1, sim.TotalCustomers);
            int done = 0;
            switch (sim.Phase)
            {
                case Phase.Prep:
                    left = Mathf.CeilToInt(Mathf.Max(0f, rules.prepSeconds - sim.PhaseTime));
                    key = 10000 + left;
                    fraction = rules.prepSeconds > 0f ? Mathf.Clamp01(sim.PhaseTime / rules.prepSeconds) : 1f;
                    color = Palette.Calm;
                    break;
                case Phase.Open:
                    done = total - sim.CustomersLeft;
                    key = 20000 + done * 100 + total;
                    fraction = Mathf.Clamp01(done / (float)total);
                    color = Palette.Gold;
                    break;
                case Phase.Cleanup:
                    key = 30000;
                    fraction = 1f;
                    color = Palette.Orange;
                    break;
                default:
                    key = 40000;
                    fraction = 1f;
                    color = Palette.Orange;
                    break;
            }

            if (key != shownPhaseKey)
            {
                shownPhaseKey = key;
                switch (sim.Phase)
                {
                    case Phase.Prep: phaseText.text = "Preparación · abre en " + left + " s"; break;
                    case Phase.Open: phaseText.text = "Tienda abierta · clientes " + done + "/" + total; break;
                    case Phase.Cleanup: phaseText.text = "Cierre · friega y cierra la caja"; break;
                    default: phaseText.text = "Cierre"; break;
                }
            }
            phaseFill.rectTransform.anchorMax = new Vector2(fraction, 1f);
            phaseFill.color = color;
        }

        void RefreshLost(GameSim sim, Rules rules)
        {
            while (lostFaces.Count < rules.maxLostCustomers)
            {
                Image face = UiFactory.Image("Cara", lostRow, art.Get("face_empty"), Color.white);
                int i = lostFaces.Count;
                UiFactory.Place((RectTransform)face.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                                new Vector2(-(rules.maxLostCustomers - 1 - i) * 15f, 0f), new Vector2(15f, 15f));
                lostFaces.Add(face);
            }

            int lost = sim.Phase == Phase.Closing || sim.Phase == Phase.Failed ? 0 : sim.Stats.lost;
            Sprite empty = art.Get("face_empty");
            Sprite angry = art.Get("face_lost");
            for (int i = 0; i < lostFaces.Count; i++)
            {
                Sprite sprite = i < lost ? angry : empty;
                if (lostFaces[i].sprite != sprite) lostFaces[i].sprite = sprite;
            }
        }

        void RefreshStock(GameSim sim)
        {
            if (stockDay != sim.Day)
            {
                // La despensa muestra la masa y los rellenos de las recetas ya desbloqueadas.
                stockDay = sim.Day;
                UiFactory.Clear(stockRow);
                stockTexts.Clear();
                stockIds.Clear();
                stockShown.Clear();

                // Con muchos ingredientes (hasta 10 el día 19) la fila se aprieta para caber en la barra.
                List<IngredientDef> list = sim.ShopIngredients();
                float room = stockRow.rect.width > 1f ? stockRow.rect.width : 190f;
                float step = list.Count > 0 ? Mathf.Min(36f, room / list.Count) : 36f;
                bool compact = step < 30f;
                float iconSize = compact ? 12f : 15f;
                float fontSize = compact ? 10f : 12f;
                for (int i = 0; i < list.Count; i++)
                {
                    float x = i * step;
                    Image icon = UiFactory.Image("Icono", stockRow, art.Get("sack"), Palette.FromHex(list[i].colorHex, Color.white));
                    UiFactory.Place((RectTransform)icon.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(iconSize, iconSize + 1f));
                    TextMeshProUGUI text = UiFactory.Text("Cantidad", stockRow, "0", fontSize, Palette.Cream, TextAlignmentOptions.Left, FontStyles.Bold);
                    UiFactory.Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(x + iconSize + 1f, 0f), new Vector2(18f, 16f));
                    stockTexts.Add(text);
                    stockIds.Add(list[i].id);
                    stockShown.Add(-1);
                }
            }

            for (int i = 0; i < stockTexts.Count; i++)
            {
                int count = sim.GetStock(stockIds[i]);
                if (count == stockShown[i]) continue;
                stockShown[i] = count;
                stockTexts[i].text = count.ToString();
                stockTexts[i].color = count == 0 ? Palette.Red : Palette.Cream;   // en rojo: se acabó
            }
        }
    }
}
