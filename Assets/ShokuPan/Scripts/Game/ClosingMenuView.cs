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

        GameSim sim;
        ArtLibrary art;
        Page page = Page.None;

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
            UiFactory.Stretch(titleText.rectTransform, 8f, 8f);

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

            toShopButton = UiFactory.Button("ACompras", pageRoot, panel, "Compras para mañana", 15f, Palette.Orange, Color.white);
            UiFactory.Place((RectTransform)toShopButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(230f, 42f));
        }

        void BuildShopPage(Transform card, ArtLibrary art, Sprite panel, Sprite white)
        {
            RectTransform pageRoot = PageRoot("Compras", card);
            shopPage = pageRoot.gameObject;

            // Cabecera: monedas, estrellas y la regla del fiado.
            Image coin = UiFactory.Image("Moneda", pageRoot, art.Get("coin"), Color.white);
            UiFactory.Place((RectTransform)coin.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(22f, 22f));
            shopCoins = UiFactory.Text("Monedas", pageRoot, "0", 19f, Palette.Ink, TextAlignmentOptions.Left, FontStyles.Bold);
            UiFactory.Place(shopCoins.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -6f), new Vector2(80f, 26f));

            Image star = UiFactory.Image("Estrella", pageRoot, art.Get("star"), Color.white);
            UiFactory.Place((RectTransform)star.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -8f), new Vector2(22f, 22f));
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
            undoButton = UiFactory.Button("Deshacer", pageRoot, panel, "Deshacer", 13f, Palette.Disabled, Palette.Ink);
            UiFactory.Place((RectTransform)undoButton.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(96f, 40f));

            openButton = UiFactory.Button("Abrir", pageRoot, panel, "Abrir", 15f, Palette.Orange, Color.white);
            RectTransform open = (RectTransform)openButton.transform;
            open.anchorMin = new Vector2(0f, 0f);
            open.anchorMax = new Vector2(1f, 0f);
            open.pivot = new Vector2(0.5f, 0f);
            open.offsetMin = new Vector2(116f, 12f);
            open.offsetMax = new Vector2(-12f, 52f);
            openLabel = openButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        void BuildFailedPage(Transform card, Sprite panel)
        {
            RectTransform pageRoot = PageRoot("Perdido", card);
            failedPage = pageRoot.gameObject;

            failedText = UiFactory.Text("Texto", pageRoot, "", 14.5f, Palette.Ink, TextAlignmentOptions.Center);
            UiFactory.Stretch(failedText.rectTransform, 22f, 22f, 30f, 90f);

            retryButton = UiFactory.Button("Reintentar", pageRoot, panel, "Volver al cierre de anoche", 14f, Palette.Orange, Color.white);
            UiFactory.Place((RectTransform)retryButton.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(250f, 44f));
        }

        // ------------------------------------------------------------------
        // En juego
        // ------------------------------------------------------------------

        public void Bind(GameSim sim, ArtLibrary art)
        {
            this.sim = sim;
            this.art = art;
            toShopButton.onClick.AddListener(delegate { Show(Page.Shop); });
            undoButton.onClick.AddListener(Undo);
            openButton.onClick.AddListener(OpenNextDay);
            retryButton.onClick.AddListener(Retry);
            Show(Page.None);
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
            resultTotal.text = "Ganancia del día: 0";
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
                resultTotal.text = "Ganancia del día: " + Mathf.RoundToInt(Mathf.Lerp(0f, r.earnings, t / count));
                yield return null;
            }
            resultTotal.text = "Ganancia del día: " + r.earnings;
            Juice.Punch(resultTotal.transform, 0.18f, 0.25f);
            reveal = null;
        }

        void RefreshResult()
        {
            DayResult r = sim.LastResult;
            titleText.text = "Día " + r.day + " superado";

            for (int i = 0; i < stars.Length; i++)
                stars[i].sprite = art.Get(i < r.stars ? "star" : "star_off");

            var labels = new List<string>();
            var values = new List<string>();
            labels.Add("Clientes atendidos");
            values.Add(r.served + " / " + r.totalCustomers);
            labels.Add("Ventas");
            values.Add("+" + r.sales);
            labels.Add("Propinas");
            values.Add("+" + r.tips);
            if (r.lost > 0)
            {
                labels.Add("Clientes perdidos (" + r.lost + ")");
                values.Add("-" + r.penalties);
            }
            if (r.bonus > 0)
            {
                labels.Add("Bono por 3 estrellas");
                values.Add("+" + r.bonus);
            }
            resultLabels.text = string.Join("\n", labels);
            resultValues.text = string.Join("\n", values);

            resultTotal.text = "Ganancia del día: " + r.earnings;

            string note = "";
            if (r.urgentSpend > 0) note += "Compras urgentes por teléfono: -" + r.urgentSpend + ". ";
            if (r.leftoverBreads > 0) note += "Sobraron " + r.leftoverBreads + " panes (no se guardan).";
            resultNote.text = note;
        }

        void RefreshFailed()
        {
            Rules rules = sim.Config.rules;
            titleText.text = "Día perdido";
            string text = "Se fueron " + rules.maxLostCustomers + " clientes.\n\n"
                          + "Vuelves al cierre de anoche, con las monedas de entonces, para comprar distinto.";
            if (sim.Save.failStreak >= rules.failsBeforeRelief)
                text += "\n\nEl próximo intento trae " + rules.reliefCustomers + " clientes menos.";
            failedText.text = text;
        }

        // ------------------------------------------------------------------
        // Tienda del cierre
        // ------------------------------------------------------------------

        public void RefreshShop()
        {
            Rules rules = sim.Config.rules;
            titleText.text = "Compras para el día " + sim.Day;

            int coins = sim.Coins;
            shopCoins.text = coins.ToString();
            shopCoins.color = coins < 0 ? Palette.Red : Palette.Ink;
            shopStars.text = sim.Save.stars.ToString();
            shopNote.text = coins < 0
                ? "Debes " + (-coins) + ". Las ventas pagan la deuda primero; con deuda no hay mejoras."
                : "Puedes fiar ingredientes hasta " + rules.debtLimit + " monedas de deuda.";
            openLabel.text = "Abrir el día " + sim.Day;

            UiFactory.Clear(shopContent);

            Header("Ingredientes (cada uno rinde " + rules.breadsPerDough + " panes)");
            List<IngredientDef> ingredients = sim.ShopIngredients();
            for (int i = 0; i < ingredients.Count; i++)
            {
                IngredientDef ing = ingredients[i];
                string id = ing.id;
                ShopBlock block = sim.CanBuyIngredient(id);
                Row(art.Get("sack"), Palette.FromHex(ing.colorHex, Color.white), ing.name,
                    "Tienes " + sim.GetStock(id), ing.cost.ToString(), "coin", block,
                    delegate { if (sim.BuyIngredient(id)) RefreshShop(); });
            }

            Header(sim.UpgradesBoughtTonight >= rules.upgradesPerDay
                ? "Mejoras (ya compraste la de hoy)"
                : "Mejoras (una por día, llega mañana)");
            List<UpgradeDef> upgrades = sim.ShopUpgrades();
            for (int i = 0; i < upgrades.Count; i++)
            {
                UpgradeDef upgrade = upgrades[i];
                string id = upgrade.id;
                ShopBlock block = sim.CanBuyUpgrade(id);
                if (block == ShopBlock.MissingRequirement) continue;   // aparece cuando se compra la anterior
                Row(art.Get("tray_clean"), Color.white, upgrade.name, upgrade.description,
                    upgrade.cost.ToString(), "coin", block,
                    delegate { if (sim.BuyUpgrade(id)) RefreshShop(); });
            }

            List<SkillDef> skills = sim.ShopSkills();
            if (skills.Count > 0) Header("Habilidades del panadero (con estrellas)");
            for (int i = 0; i < skills.Count; i++)
            {
                SkillDef skill = skills[i];
                string id = skill.id;
                ShopBlock block = sim.CanBuySkill(id);
                Row(art.Get("star"), Color.white, skill.name, skill.description,
                    skill.starCost.ToString(), "star", block,
                    delegate { if (sim.BuySkill(id)) RefreshShop(); });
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

        void Row(Sprite icon, Color iconColor, string title, string subtitle, string price, string currency,
                 ShopBlock block, UnityAction onBuy)
        {
            Sprite panel = art.Get("panel");
            bool owned = block == ShopBlock.AlreadyOwned;

            Image back = UiFactory.Image("Fila", shopContent, panel, owned ? new Color(0.86f, 0.93f, 0.84f) : Color.white, true);
            var element = back.gameObject.AddComponent<LayoutElement>();
            element.minHeight = 46f;
            element.preferredHeight = 46f;

            Image image = UiFactory.Image("Icono", back.transform, icon, iconColor);
            UiFactory.Place((RectTransform)image.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(24f, 24f));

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
                TextMeshProUGUI done = UiFactory.Text("Estado", back.transform, "Comprada", 12f, Palette.Green, TextAlignmentOptions.Right, FontStyles.Bold);
                UiFactory.Place(done.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(90f, 20f));
                return;
            }

            bool canBuy = block == ShopBlock.None;
            Button button = UiFactory.Button("Comprar", back.transform, panel, price, 15f,
                                             canBuy ? Palette.Orange : Palette.Disabled, canBuy ? Color.white : Palette.Gray, onBuy);
            UiFactory.Place((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                            new Vector2(-8f, canBuy ? 0f : 5f), new Vector2(84f, canBuy ? 34f : 26f));
            button.interactable = canBuy;

            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.margin = new Vector4(0f, 0f, 22f, 0f);
            Image coin = UiFactory.Image("Moneda", button.transform, art.Get(currency), Color.white);
            UiFactory.Place((RectTransform)coin.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(16f, 16f));

            if (canBuy) return;
            TextMeshProUGUI reason = UiFactory.Text("Motivo", back.transform, Texts.ShopBlockText(block), 9.5f, Palette.Red, TextAlignmentOptions.Center);
            UiFactory.Place(reason.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, -15f), new Vector2(84f, 12f));
        }
    }
}
