using System;
using System.Collections;
using System.Collections.Generic;
using ShokuPan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// El único menú del juego: el cierre. Primero cuenta las ganancias del día y luego deja comprar
    /// ingredientes (con fiado), una mejora por día y skills con estrellas. También muestra el día perdido.
    /// Cada compra se siente: las monedas vuelan de la billetera a lo comprado y el contador baja;
    /// una mejora o una habilidad además destella, suelta confeti y suena una fanfarria.
    /// </summary>
    public class ClosingMenuView : MonoBehaviour
    {
        public GameObject root;
        public RectTransform card;
        public TextMeshProUGUI titleText;

        [Header("Resultado")]
        public GameObject resultPage;
        public Image[] stars;
        public TextMeshProUGUI resultLabels;
        public TextMeshProUGUI resultValues;
        public TextMeshProUGUI resultTotal;
        public TextMeshProUGUI resultNote;
        public Button toShopButton;

        [Header("Compras")]
        public GameObject shopPage;
        public TextMeshProUGUI shopCoins;
        public TextMeshProUGUI shopStars;
        public Image shopCoinIcon;
        public Image shopStarIcon;
        public TextMeshProUGUI shopNote;
        public RectTransform shopContent;
        public Button undoButton;
        public Button openButton;
        public TextMeshProUGUI openLabel;

        [Header("Día perdido")]
        public GameObject failedPage;
        public TextMeshProUGUI failedText;
        public Button retryButton;

        enum Page { None, Result, Shop, Failed }

        /// <summary>Una fila de la tienda, para celebrar la compra sobre ella.</summary>
        class ShopRow
        {
            public RectTransform rect;
            public Image icon;
            public TextMeshProUGUI status;   // "Comprada"
        }

        /// <summary>Número de la cabecera que sube o baja contando y destella al cambiar.</summary>
        class Counter
        {
            public TextMeshProUGUI label;
            public bool redWhenNegative;
            public bool ready;
            float value;
            int target;
            int shown = int.MinValue;
            float flash;
            Color flashColor;

            public void Tick(int next, float dt)
            {
                if (label == null) return;
                if (!ready)
                {
                    ready = true;
                    value = next;
                    target = next;
                    flash = 0f;
                    shown = int.MinValue;
                }
                if (next != target)
                {
                    flashColor = next < target ? Palette.Red : Palette.Green;
                    flash = 1f;
                    target = next;
                    Juice.Punch(label.transform, 0.3f, 0.25f);
                }
                float speed = Mathf.Max(12f, Mathf.Abs(target - value) * 7f);
                value = Mathf.MoveTowards(value, target, speed * dt);
                flash = Mathf.MoveTowards(flash, 0f, dt * 2f);

                int n = Mathf.RoundToInt(value);
                if (n != shown)
                {
                    shown = n;
                    label.text = n.ToString();
                }
                Color normal = redWhenNegative && n < 0 ? Palette.Red : Palette.Ink;
                label.color = Color.Lerp(normal, flashColor, flash);
            }
        }

        static readonly Color[] Confetti =
        {
            new Color32(0xF2, 0xB5, 0x44, 0xFF), new Color32(0xF2, 0x8C, 0x28, 0xFF), new Color32(0x4C, 0xB0, 0x5C, 0xFF),
            new Color32(0x6F, 0xB7, 0xE8, 0xFF), new Color32(0xE8, 0x6F, 0x9A, 0xFF)
        };

        GameSim sim;
        ArtLibrary art;
        Sfx sfx;
        Page page = Page.None;
        RectTransform fxLayer;
        readonly Dictionary<string, ShopRow> rows = new Dictionary<string, ShopRow>();
        readonly Counter coinCounter = new Counter { redWhenNegative = true };
        readonly Counter starCounter = new Counter();

        public bool IsOpen { get { return page != Page.None; } }
        public bool ShowingShop { get { return page == Page.Shop; } }

        // ------------------------------------------------------------------
        // Jerarquía (se arma al generar la escena, en el editor)
        // ------------------------------------------------------------------

        public void Build(ArtLibrary art)
        {
            Sprite panel = art.Get("panel");
            Sprite white = art.Get("white");

            Image dim = UiFactory.Image("Cierre", transform, white, Palette.Dim);
            dim.raycastTarget = true;
            UiFactory.Stretch((RectTransform)dim.transform);
            root = dim.gameObject;

            Image cardImage = UiFactory.Image("Tarjeta", dim.transform, panel, Palette.Paper, true);
            card = (RectTransform)cardImage.transform;
            UiFactory.Stretch(card, 12f, 12f, 56f, 18f);

            Image band = UiFactory.Image("Banda", card, panel, Palette.Orange, true);
            UiFactory.Band((RectTransform)band.transform, true, 0f, 44f);
            titleText = UiFactory.Text("Titulo", band.transform, "", 18f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.Stretch(titleText.rectTransform, 44f, 44f);   // a la derecha queda el engranaje de los ajustes
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            titleText.enableAutoSizing = true;
            titleText.fontSizeMax = titleText.fontSize;
            titleText.fontSizeMin = titleText.fontSize * 0.6f;

            BuildResultPage(card, art, panel);
            BuildShopPage(card, art, panel, white);
            BuildFailedPage(card, panel);

            root.SetActive(false);
        }

        static RectTransform PageRoot(string name, Transform card)
        {
            RectTransform rt = UiFactory.Rect(name, card);
            UiFactory.Stretch(rt, 0f, 0f, 44f, 0f);
            return rt;
        }

        void BuildResultPage(Transform card, ArtLibrary art, Sprite panel)
        {
            RectTransform pageRoot = PageRoot("Resultado", card);
            resultPage = pageRoot.gameObject;

            stars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                stars[i] = UiFactory.Image("Estrella" + i, pageRoot, art.Get("star"), Color.white);
                UiFactory.Place((RectTransform)stars[i].transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                new Vector2((i - 1) * 56f, -14f - (i == 1 ? 0f : 8f)), new Vector2(48f, 48f));
            }

            // Todo cuelga de arriba: estrellas, conceptos, línea, total y nota.
            resultLabels = UiFactory.Text("Conceptos", pageRoot, "", 14f, Palette.Ink, TextAlignmentOptions.TopLeft);
            RectTransform labels = resultLabels.rectTransform;
            labels.anchorMin = new Vector2(0f, 1f);
            labels.anchorMax = new Vector2(1f, 1f);
            labels.pivot = new Vector2(0.5f, 1f);
            labels.offsetMin = new Vector2(26f, -214f);
            labels.offsetMax = new Vector2(-80f, -84f);
            resultLabels.lineSpacing = 18f;

            resultValues = UiFactory.Text("Montos", pageRoot, "", 14f, Palette.Ink, TextAlignmentOptions.TopRight, FontStyles.Bold);
            RectTransform values = resultValues.rectTransform;
            values.anchorMin = new Vector2(0f, 1f);
            values.anchorMax = new Vector2(1f, 1f);
            values.pivot = new Vector2(0.5f, 1f);
            values.offsetMin = new Vector2(180f, -214f);
            values.offsetMax = new Vector2(-26f, -84f);
            resultValues.lineSpacing = 18f;

            Image line = UiFactory.Image("Linea", pageRoot, art.Get("white"), Palette.Wood);
            RectTransform lineRect = (RectTransform)line.transform;
            lineRect.anchorMin = new Vector2(0f, 1f);
            lineRect.anchorMax = new Vector2(1f, 1f);
            lineRect.offsetMin = new Vector2(24f, -224f);
            lineRect.offsetMax = new Vector2(-24f, -222f);

            resultTotal = UiFactory.Text("Total", pageRoot, "", 19f, Palette.OrangeDark, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.Place(resultTotal.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(290f, 28f));

            resultNote = UiFactory.Text("Nota", pageRoot, "", 11.5f, Palette.Gray, TextAlignmentOptions.Top);
            UiFactory.Place(resultNote.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -268f), new Vector2(290f, 44f));

            toShopButton = UiFactory.Button("ACompras", pageRoot, panel, Texts.ToShop, 15f, Palette.Orange, Color.white);
            UiFactory.Place((RectTransform)toShopButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(230f, 42f));
        }

        void BuildShopPage(Transform card, ArtLibrary art, Sprite panel, Sprite white)
        {
            RectTransform pageRoot = PageRoot("Compras", card);
            shopPage = pageRoot.gameObject;

            // Cabecera: monedas, estrellas y la regla del fiado.
            Image coin = UiFactory.Image("Moneda", pageRoot, art.Get("coin"), Color.white);
            UiFactory.Place((RectTransform)coin.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(22f, 22f));
            shopCoinIcon = coin;
            shopCoins = UiFactory.Text("Monedas", pageRoot, "0", 19f, Palette.Ink, TextAlignmentOptions.Left, FontStyles.Bold);
            UiFactory.Place(shopCoins.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -6f), new Vector2(80f, 26f));

            Image star = UiFactory.Image("Estrella", pageRoot, art.Get("star"), Color.white);
            UiFactory.Place((RectTransform)star.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -8f), new Vector2(22f, 22f));
            shopStarIcon = star;
            shopStars = UiFactory.Text("Estrellas", pageRoot, "0", 19f, Palette.Ink, TextAlignmentOptions.Left, FontStyles.Bold);
            UiFactory.Place(shopStars.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -6f), new Vector2(32f, 26f));

            shopNote = UiFactory.Text("Fiado", pageRoot, "", 10.5f, Palette.Gray, TextAlignmentOptions.Left);
            UiFactory.Band(shopNote.rectTransform, true, 34f, 16f, 14f, 14f);

            // Lista con desplazamiento.
            RectTransform list = UiFactory.Rect("Lista", pageRoot);
            UiFactory.Stretch(list, 8f, 8f, 54f, 62f);
            var scroll = list.gameObject.AddComponent<ScrollRect>();

            Image viewport = UiFactory.Image("Vista", list, white, new Color(1f, 1f, 1f, 0.01f));
            viewport.raycastTarget = true;
            UiFactory.Stretch((RectTransform)viewport.transform);
            viewport.gameObject.AddComponent<RectMask2D>();

            shopContent = UiFactory.Rect("Contenido", viewport.transform);
            shopContent.anchorMin = new Vector2(0f, 1f);
            shopContent.anchorMax = new Vector2(1f, 1f);
            shopContent.pivot = new Vector2(0.5f, 1f);
            shopContent.offsetMin = Vector2.zero;
            shopContent.offsetMax = Vector2.zero;

            var layout = shopContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 4f;
            layout.padding = new RectOffset(2, 2, 2, 2);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = shopContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = (RectTransform)viewport.transform;
            scroll.content = shopContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;

            // Pie: deshacer y abrir el día.
            undoButton = UiFactory.Button("Deshacer", pageRoot, panel, Texts.Undo, 13f, Palette.Disabled, Palette.Ink);
            UiFactory.Place((RectTransform)undoButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(96f, 40f));

            openButton = UiFactory.Button("Abrir", pageRoot, panel, Texts.OpenDay(1), 15f, Palette.Orange, Color.white);
            RectTransform open = (RectTransform)openButton.transform;
            open.anchorMin = new Vector2(0f, 0f);
            open.anchorMax = new Vector2(1f, 0f);
            open.pivot = new Vector2(0.5f, 0f);
            open.offsetMin = new Vector2(116f, 12f);
            open.offsetMax = new Vector2(-12f, 52f);
            openLabel = openButton.GetComponentInChildren<TextMeshProUGUI>(true);
        }

        void BuildFailedPage(Transform card, Sprite panel)
        {
            RectTransform pageRoot = PageRoot("Perdido", card);
            failedPage = pageRoot.gameObject;

            failedText = UiFactory.Text("Texto", pageRoot, "", 14.5f, Palette.Ink, TextAlignmentOptions.Center);
            UiFactory.Stretch(failedText.rectTransform, 22f, 22f, 30f, 90f);

            retryButton = UiFactory.Button("Reintentar", pageRoot, panel, Texts.Retry, 14f, Palette.Orange, Color.white);
            UiFactory.Place((RectTransform)retryButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(250f, 44f));
        }

        // ------------------------------------------------------------------
        // En juego
        // ------------------------------------------------------------------

        public void Bind(GameSim sim, ArtLibrary art, Sfx sfx)
        {
            this.sim = sim;
            this.art = art;
            this.sfx = sfx;
            coinCounter.label = shopCoins;
            starCounter.label = shopStars;

            // Capa de efectos encima de la tarjeta: monedas, chispas y confeti de las compras.
            fxLayer = UiFactory.Rect("Efectos", root.transform);
            UiFactory.Stretch(fxLayer);
            fxLayer.SetAsLastSibling();

            toShopButton.onClick.AddListener(delegate { Show(Page.Shop); });
            undoButton.onClick.AddListener(Undo);
            openButton.onClick.AddListener(OpenNextDay);
            retryButton.onClick.AddListener(Retry);
            LabelButtons();
            Show(Page.None);
        }

        /// <summary>Cambió el idioma: los botones y la página abierta se vuelven a escribir.</summary>
        public void Relocalize()
        {
            LabelButtons();
            switch (page)
            {
                case Page.Result: RefreshResult(); break;
                case Page.Shop: RefreshShop(); break;
                case Page.Failed: RefreshFailed(); break;
            }
        }

        void LabelButtons()
        {
            SetLabel(toShopButton, Texts.ToShop);
            SetLabel(undoButton, Texts.Undo);
            SetLabel(retryButton, Texts.Retry);
            if (sim != null) openLabel.text = Texts.OpenDay(sim.Day);
        }

        static void SetLabel(Button button, string text)
        {
            TextMeshProUGUI label = button != null ? button.GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (label != null) label.text = text;
        }

        /// <summary>Abre o cierra el menú según la fase de la simulación.</summary>
        public void Sync()
        {
            if (sim == null) return;

            if (sim.Phase == Phase.Failed)
            {
                if (page != Page.Failed) Show(Page.Failed);
            }
            else if (sim.Phase == Phase.Closing)
            {
                // El tutorial de la abuela termina con su historia, no con el cierre.
                if (!sim.ShopOnly && sim.LastResult != null && sim.LastResult.tutorial)
                {
                    if (page != Page.None) Show(Page.None);
                    return;
                }
                if (page == Page.None || page == Page.Failed)
                {
                    bool hasResult = !sim.ShopOnly && sim.LastResult != null && sim.LastResult.passed;
                    Show(hasResult ? Page.Result : Page.Shop);
                }
            }
            else if (page != Page.None)
            {
                Show(Page.None);
            }
        }

        public void OpenShop()
        {
            if (sim != null && sim.Phase == Phase.Closing) Show(Page.Shop);
        }

        public void OpenNextDay()
        {
            if (sim == null || sim.Phase != Phase.Closing) return;
            sim.FinishClosing();
            Show(Page.None);
        }

        public void Retry()
        {
            if (sim == null || sim.Phase != Phase.Failed) return;
            sim.RetryAfterFail();
            Show(Page.Shop);
        }

        void Undo()
        {
            sim.ResetPurchases();
            RefreshShop();
        }

        void Show(Page next)
        {
            bool opening = page == Page.None && next != Page.None;
            if (next == Page.Shop && page != Page.Shop)
            {
                // Al abrir la tienda los números aparecen tal cual; después cuentan.
                coinCounter.ready = false;
                starCounter.ready = false;
            }
            page = next;
            root.SetActive(next != Page.None);
            resultPage.SetActive(next == Page.Result);
            shopPage.SetActive(next == Page.Shop);
            failedPage.SetActive(next == Page.Failed);

            if (reveal != null)
            {
                StopCoroutine(reveal);
                reveal = null;
            }

            switch (next)
            {
                case Page.Result: RefreshResult(); break;
                case Page.Shop: RefreshShop(); break;
                case Page.Failed: RefreshFailed(); break;
            }

            // El menú entra con un "pop"; al cambiar de página, la tarjeta rebota.
            if (card != null && next != Page.None)
            {
                if (opening) Juice.PopIn(card, 0.3f);
                else Juice.Punch(card, 0.04f, 0.2f);
            }
            if (next == Page.Result && isActiveAndEnabled) reveal = StartCoroutine(RevealResult(sim.LastResult));
        }

        Coroutine reveal;

        /// <summary>Las estrellas aparecen una por una y la ganancia sube contando.</summary>
        IEnumerator RevealResult(DayResult r)
        {
            for (int i = 0; i < stars.Length; i++) stars[i].transform.localScale = Vector3.zero;
            resultTotal.text = Texts.Earnings(0);
            yield return new WaitForSeconds(0.2f);

            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].transform.localScale = Vector3.one;
                Juice.PopIn(stars[i].transform, i < r.stars ? 0.35f : 0.2f);
                yield return new WaitForSeconds(i < r.stars ? 0.22f : 0.08f);
            }

            const float count = 0.7f;
            float t = 0f;
            while (t < count)
            {
                t += Time.deltaTime;
                resultTotal.text = Texts.Earnings(Mathf.RoundToInt(Mathf.Lerp(0f, r.earnings, t / count)));
                yield return null;
            }
            resultTotal.text = Texts.Earnings(r.earnings);
            Juice.Punch(resultTotal.transform, 0.18f, 0.25f);
            reveal = null;
        }

        void RefreshResult()
        {
            DayResult r = sim.LastResult;
            titleText.text = Texts.DayPassed(r.day);

            for (int i = 0; i < stars.Length; i++)
                stars[i].sprite = art.Get(i < r.stars ? "star" : "star_off");

            var labels = new List<string>();
            var values = new List<string>();
            labels.Add(Texts.Served);
            values.Add(r.served + " / " + r.totalCustomers);
            labels.Add(Texts.Sales);
            values.Add("+" + r.sales);
            labels.Add(Texts.Tips);
            values.Add("+" + r.tips);
            if (r.lost > 0)
            {
                labels.Add(Texts.LostCustomers(r.lost));
                values.Add("-" + r.penalties);
            }
            if (r.bonus > 0)
            {
                labels.Add(Texts.StarBonus);
                values.Add("+" + r.bonus);
            }
            resultLabels.text = string.Join("\n", labels);
            resultValues.text = string.Join("\n", values);

            if (reveal == null) resultTotal.text = Texts.Earnings(r.earnings);

            string note = "";
            if (r.urgentSpend > 0) note += Texts.UrgentSpend(r.urgentSpend);
            if (r.leftoverBreads > 0) note += Texts.Leftover(r.leftoverBreads);
            resultNote.text = note;
        }

        void RefreshFailed()
        {
            Rules rules = sim.Config.rules;
            titleText.text = Texts.DayLost;
            string text = Texts.FailedBody(rules.maxLostCustomers);
            if (sim.Save.failStreak >= rules.failsBeforeRelief) text += Texts.ReliefNext(rules.reliefCustomers);
            failedText.text = text;
        }

        // ------------------------------------------------------------------
        // Tienda del cierre
        // ------------------------------------------------------------------

        public void RefreshShop()
        {
            Rules rules = sim.Config.rules;
            titleText.text = Texts.ShopTitle(sim.Day);

            int coins = sim.Coins;
            coinCounter.Tick(coins, 0f);
            starCounter.Tick(sim.Save.stars, 0f);
            shopNote.text = coins < 0 ? Texts.Debt(-coins) : Texts.Credit(rules.debtLimit);
            openLabel.text = Texts.OpenDay(sim.Day);

            UiFactory.Clear(shopContent);
            rows.Clear();

            Header(Texts.IngredientsHeader(rules.breadsPerDough));
            List<IngredientDef> ingredients = sim.ShopIngredients();
            for (int i = 0; i < ingredients.Count; i++)
            {
                IngredientDef ing = ingredients[i];
                string id = ing.id;
                ShopBlock block = sim.CanBuyIngredient(id);
                int cost = ing.cost;
                Row("ing:" + id, art.Get("sack"), Palette.FromHex(ing.colorHex, Color.white), Texts.Name(ing),
                    Texts.InStock(sim.GetStock(id)), ing.cost.ToString(), "coin", block,
                    delegate { if (sim.BuyIngredient(id)) Bought("ing:" + id, cost, false, false); });
            }

            Header(Texts.UpgradesHeader(sim.UpgradesBoughtTonight >= rules.upgradesPerDay));
            List<UpgradeDef> upgrades = sim.ShopUpgrades();
            for (int i = 0; i < upgrades.Count; i++)
            {
                UpgradeDef upgrade = upgrades[i];
                string id = upgrade.id;
                ShopBlock block = sim.CanBuyUpgrade(id);
                if (block == ShopBlock.MissingRequirement) continue;   // aparece cuando se compra la anterior
                int cost = upgrade.cost;
                Row("up:" + id, art.Get("tray_clean"), Color.white, Texts.Name(upgrade), Texts.Description(upgrade),
                    upgrade.cost.ToString(), "coin", block,
                    delegate { if (sim.BuyUpgrade(id)) Bought("up:" + id, cost, false, true); });
            }

            List<SkillDef> skills = sim.ShopSkills();
            if (skills.Count > 0) Header(Texts.SkillsHeader);
            for (int i = 0; i < skills.Count; i++)
            {
                SkillDef skill = skills[i];
                string id = skill.id;
                ShopBlock block = sim.CanBuySkill(id);
                int cost = skill.starCost;
                Row("skill:" + id, art.Get("star"), Color.white, Texts.Name(skill), Texts.Description(skill),
                    skill.starCost.ToString(), "star", block,
                    delegate { if (sim.BuySkill(id)) Bought("skill:" + id, cost, true, true); });
            }
        }

        void Header(string text)
        {
            TextMeshProUGUI label = UiFactory.Text("Seccion", shopContent, text, 12f, Palette.OrangeDark, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            label.margin = new Vector4(6f, 0f, 0f, 2f);
            var element = label.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 24f;
            element.preferredHeight = 24f;
        }

        void Row(string key, Sprite icon, Color iconColor, string title, string subtitle, string price, string currency,
                 ShopBlock block, UnityAction onBuy)
        {
            Sprite panel = art.Get("panel");
            bool owned = block == ShopBlock.AlreadyOwned;

            Image back = UiFactory.Image("Fila", shopContent, panel, owned ? new Color(0.86f, 0.93f, 0.84f) : Color.white, true);
            var row = new ShopRow { rect = back.rectTransform };
            rows[key] = row;
            var element = back.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 46f;
            element.preferredHeight = 46f;

            Image image = UiFactory.Image("Icono", back.transform, icon, iconColor);
            UiFactory.Place((RectTransform)image.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(24f, 24f));
            row.icon = image;

            TextMeshProUGUI name = UiFactory.Text("Nombre", back.transform, title, 13f, Palette.Ink, TextAlignmentOptions.Left, FontStyles.Bold);
            RectTransform nameRect = name.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0.5f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.offsetMin = new Vector2(40f, -2f);
            nameRect.offsetMax = new Vector2(-104f, -4f);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;

            TextMeshProUGUI detail = UiFactory.Text("Detalle", back.transform, subtitle, 10.5f, Palette.Gray, TextAlignmentOptions.TopLeft);
            RectTransform detailRect = detail.rectTransform;
            detailRect.anchorMin = new Vector2(0f, 0f);
            detailRect.anchorMax = new Vector2(1f, 0.5f);
            detailRect.offsetMin = new Vector2(40f, 3f);
            detailRect.offsetMax = new Vector2(-98f, 0f);
            detail.textWrappingMode = TextWrappingModes.NoWrap;
            detail.overflowMode = TextOverflowModes.Ellipsis;
            detail.enableAutoSizing = true;
            detail.fontSizeMin = 8f * UiFactory.FontSizeScale;
            detail.fontSizeMax = 10.5f * UiFactory.FontSizeScale;

            if (owned)
            {
                TextMeshProUGUI done = UiFactory.Text("Estado", back.transform, Texts.ShopBlockText(ShopBlock.AlreadyOwned), 12f, Palette.Green, TextAlignmentOptions.Right, FontStyles.Bold);
                UiFactory.Place(done.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(90f, 20f));
                row.status = done;
                return;
            }

            bool canBuy = block == ShopBlock.None;
            Button button = UiFactory.Button("Comprar", back.transform, panel, price, 15f,
                                             canBuy ? Palette.Orange : Palette.Disabled, canBuy ? Color.white : Palette.Gray, onBuy);
            UiFactory.Place((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                            new Vector2(-8f, canBuy ? 0f : 5f), new Vector2(84f, canBuy ? 34f : 26f));
            button.interactable = canBuy;

            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            label.margin = new Vector4(0f, 0f, 22f, 0f);
            Image coin = UiFactory.Image("Moneda", button.transform, art.Get(currency), Color.white);
            UiFactory.Place((RectTransform)coin.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(16f, 16f));

            if (canBuy) return;
            TextMeshProUGUI reason = UiFactory.Text("Motivo", back.transform, Texts.ShopBlockText(block), 9.5f, Palette.Red, TextAlignmentOptions.Center);
            UiFactory.Place(reason.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, -15f), new Vector2(84f, 12f));
        }

        /// <summary>Botón de compra de una fila ("ing:masa", "up:segunda_bandeja", "skill:..."), o null. Para las pruebas.</summary>
        public Button BuyButton(string key)
        {
            ShopRow row;
            return rows.TryGetValue(key, out row) && row.rect != null ? row.rect.GetComponentInChildren<Button>(true) : null;
        }

        // ------------------------------------------------------------------
        // Celebración de cada compra
        // ------------------------------------------------------------------

        void Update()
        {
            if (sim == null || page != Page.Shop) return;
            float dt = Time.deltaTime;
            coinCounter.Tick(sim.Coins, dt);
            starCounter.Tick(sim.Save.stars, dt);
        }

        /// <summary>
        /// Rehace la lista y celebra sobre la fila comprada: las monedas (o estrellas) vuelan de la
        /// cabecera a la fila; al llegar, la fila rebota con chispas. Una mejora o habilidad además
        /// destella, muestra "Comprada" con confeti y suena una fanfarria; un ingrediente salta con "+1".
        /// </summary>
        void Bought(string key, int price, bool stars, bool big)
        {
            RefreshShop();
            ShopRow row;
            if (fxLayer == null || !rows.TryGetValue(key, out row)) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(shopContent);

            Transform source = stars ? (shopStarIcon != null ? shopStarIcon.transform : shopStars.transform)
                                     : (shopCoinIcon != null ? shopCoinIcon.transform : shopCoins.transform);
            Juice.Punch(source, 0.4f, 0.25f);
            if (big && row.status != null) row.status.enabled = false;   // aparece cuando llegan las monedas

            Vector3 to = ClampToList(row.icon.transform.position);
            Sprite sprite = art.Get(stars ? "star" : "coin");
            int count = Mathf.Clamp(price, 1, big ? 10 : 6);
            for (int i = 0; i < count; i++)
            {
                bool last = i == count - 1;
                Vector3 jitter = new Vector3(UnityEngine.Random.Range(-0.08f, 0.08f), UnityEngine.Random.Range(-0.05f, 0.05f), 0f);
                Action landed;
                if (last) landed = delegate { Landed(key, big, stars); };
                else landed = delegate { Sparkle(key, 2); };
                Juice.UiToss(fxLayer, sprite, Color.white, source.position, to + jitter, 0.42f, 60f, 18f, i * 0.05f, landed);
            }
        }

        /// <summary>Las monedas no vuelan fuera de la lista visible si la fila quedó tapada por el desplazamiento.</summary>
        Vector3 ClampToList(Vector3 world)
        {
            var viewport = shopContent.parent as RectTransform;
            if (viewport == null) return world;
            var corners = new Vector3[4];
            viewport.GetWorldCorners(corners);
            world.y = Mathf.Clamp(world.y, corners[0].y, corners[2].y);
            return world;
        }

        void Sparkle(string key, int count)
        {
            ShopRow row;
            if (!rows.TryGetValue(key, out row) || row.icon == null) return;
            Juice.UiBurst(fxLayer, art.Get("p_spark"), ClampToList(row.icon.transform.position), count, Palette.Gold,
                          60f, 140f, 0f, 0.35f, 9f);
        }

        void Landed(string key, bool big, bool stars)
        {
            ShopRow row;
            if (!rows.TryGetValue(key, out row) || row.rect == null) return;
            Vector3 icon = ClampToList(row.icon.transform.position);
            Juice.Punch(row.rect, big ? 0.08f : 0.05f, 0.28f);
            Juice.UiBurst(fxLayer, art.Get("p_spark"), icon, big ? 10 : 6, Palette.Gold, 90f, 200f, 0f, 0.45f, 10f);

            if (!big)
            {
                // Ingrediente: el saco salta y sube un "+1".
                Haptics.Play(HapticKind.Light);
                Juice.Hop(row.icon.transform, 10f, 0.32f);
                StartCoroutine(FloatText("+1", icon + Vector3.up * 0.02f, Palette.Green, 14f));
                return;
            }

            // Mejora o habilidad: destello, "Comprada", confeti y fanfarria.
            Image flash = UiFactory.Image("Destello", row.rect, art.Get("panel"), new Color(1f, 1f, 1f, 0.9f), true);
            UiFactory.Stretch(flash.rectTransform);
            Juice.FadeOut(flash, 0.4f, true);
            if (row.status != null)
            {
                row.status.enabled = true;
                Juice.PopIn(row.status.transform, 0.35f);
            }
            Vector3 center = ClampToList(row.rect.position);
            Sprite pixel = art.Get("p_pixel");
            for (int i = 0; i < Confetti.Length; i++)
                Juice.UiBurst(fxLayer, pixel, center, 6, Confetti[i], 160f, 340f, 420f, 1.1f, 7f, 90f, 150f, 0.9f);
            Juice.UiBurst(fxLayer, art.Get(stars ? "star" : "p_spark"), center, 5, Color.white, 120f, 240f, 200f, 0.8f, stars ? 16f : 10f, 90f, 120f, 0.6f);
            StartCoroutine(FloatText(stars ? Texts.NewSkill : Texts.NewUpgrade, center, Palette.Gold, 16f));
            if (sfx != null) sfx.Fanfare();
            Haptics.Play(HapticKind.Success);
        }

        /// <summary>Texto que sube y se desvanece sobre la tienda.</summary>
        IEnumerator FloatText(string text, Vector3 world, Color color, float size)
        {
            TextMeshProUGUI label = UiFactory.Text("Flotante", fxLayer, text, size, color);
            UiFactory.Outline(label);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform rt = label.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(220f, 30f);
            Vector3 start = fxLayer.InverseTransformPoint(world);
            start.z = 0f;
            rt.localPosition = start;
            Juice.PopIn(rt, 0.25f);

            const float duration = 0.9f;
            float t = 0f;
            while (t < duration && label != null)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                rt.localPosition = start + Vector3.up * (36f * (1f - (1f - k) * (1f - k)));
                Color c = color;
                c.a = 1f - k * k * k;
                label.color = c;
                yield return null;
            }
            if (label != null) Destroy(label.gameObject);
        }
    }
}
