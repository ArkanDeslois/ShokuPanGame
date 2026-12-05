using System.Collections.Generic;
using ShokuPan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// Dibuja el estado de la simulación: estaciones con sus anillos, el panadero y lo que carga,
    /// la vitrina, los clientes con su pedido y paciencia, la flecha del tutorial y los efectos.
    /// No decide nada: todas las reglas viven en GameSim.
    /// </summary>
    public class KitchenView : MonoBehaviour
    {
        /// <summary>Unidades del canvas de mundo por unidad de mundo (2 por cada píxel de la pantalla base).</summary>
        public const float UiScale = 32f;

        const int OrderStation = 10;
        const int OrderPlayer = 40;
        const int OrderCounterFront = 60;
        const int OrderCustomer = 70;
        const int OrderFx = 200;

        [Header("Escena")]
        public Transform playerRoot;
        public SpriteRenderer playerSprite;
        [Tooltip("Canvas en espacio de mundo donde van anillos, pedidos y textos (nítidos, sin luces).")]
        public RectTransform worldUi;
        public Transform dynamicRoot;
        public Material litMaterial;
        public Material unlitMaterial;

        GameSim sim;
        GameConfig config;
        ArtLibrary art;
        HudView hud;
        KitchenLayout layout;

        readonly List<StationVisual> stations = new List<StationVisual>();
        readonly Dictionary<int, CustomerVisual> customers = new Dictionary<int, CustomerVisual>();
        readonly List<int> gone = new List<int>();
        readonly List<Fx> effects = new List<Fx>();
        readonly List<SpriteRenderer> breads = new List<SpriteRenderer>();
        readonly Dictionary<string, Color> recipeColors = new Dictionary<string, Color>();
        readonly List<Color> breadColors = new List<Color>();

        StationVisual vitrina;
        SpriteRenderer carriedItem;
        SpriteRenderer carriedBuns;
        readonly List<SpriteRenderer> carriedIcons = new List<SpriteRenderer>();
        SpriteRenderer arrow;
        Image hintBack;
        TextMeshProUGUI hintText;
        BlockReason lastBlock;
        float blockTime;
        float hintAlpha;
        Advice tutorialAdvice;
        float adviceTimer;

        // ------------------------------------------------------------------

        class SlotVisual
        {
            public Vector2 offset;
            public RingView ring;
            public SpriteRenderer item;
            public SpriteRenderer buns;
            public SpriteRenderer smoke;
        }

        class StationVisual
        {
            public StationView view;
            public int index;
            public Vector2 center;
            public readonly List<SlotVisual> slots = new List<SlotVisual>();
            public SpriteRenderer highlight;
            public SpriteRenderer icon;
            public TextMeshProUGUI label;
            public int shownNumber = int.MinValue;
        }

        class CustomerVisual
        {
            public GameObject root;
            public SpriteRenderer body;
            public SpriteRenderer crown;
            public RectTransform ui;
            public Image bubble;
            public readonly List<Image> icons = new List<Image>();
            public Image barBack;
            public Image barFill;
            public Vector2 pos;
            public Vector2 target;
            public bool seen;
            public bool leaving;
            public float leaveTime;
        }

        class Fx
        {
            public GameObject go;
            public SpriteRenderer sprite;
            public TextMeshProUGUI text;
            public Vector2 from;
            public Vector2 to;
            public float time;
            public float duration;
            public float arc;
            public bool fade;
        }

        // ------------------------------------------------------------------
        // Preparación
        // ------------------------------------------------------------------

        public void Bind(GameSim sim, ArtLibrary art, HudView hud, List<StationView> views)
        {
            this.sim = sim;
            this.art = art;
            this.hud = hud;
            config = sim.Config;
            layout = sim.Layout;

            if (dynamicRoot == null) dynamicRoot = transform;

            stations.Clear();
            for (int i = 0; i < views.Count; i++)
            {
                var visual = new StationVisual();
                visual.view = views[i];
                visual.index = i;
                visual.center = views[i].transform.position;
                BuildStation(visual);
                stations.Add(visual);
                if (views[i].type == StationType.Vitrina) vitrina = visual;
            }

            BuildPlayer();
            BuildHint();
            arrow = NewSprite("FlechaTutorial", dynamicRoot, "arrow", OrderFx + 10, false);
            arrow.color = Palette.Orange;
            arrow.enabled = false;
        }

        void BuildStation(StationVisual s)
        {
            StationView view = s.view;

            s.highlight = NewSprite("Resalte", view.transform, "white", OrderOf(view.type) + 5, false);
            Sprite white = s.highlight.sprite;
            if (white != null)
            {
                Vector2 size = white.bounds.size;
                s.highlight.transform.localScale = new Vector3(view.bodySize.x / size.x, view.bodySize.y / size.y, 1f);
            }
            s.highlight.color = new Color(1f, 1f, 1f, 0f);

            switch (view.type)
            {
                case StationType.Shaping:
                    s.icon = NewSprite("Receta", view.transform, "bread", OrderOf(view.type) + 2, false);
                    s.icon.transform.localPosition = new Vector3(0f, 0.56f, 0f);
                    s.icon.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
                    break;

                case StationType.Phone:
                    s.icon = NewSprite("Pedido", view.transform, "sack", OrderFx, false);
                    s.icon.transform.localPosition = new Vector3(-0.2f, view.bodySize.y * 0.5f + 0.45f, 0f);
                    s.icon.enabled = false;
                    s.label = NewLabel("Precio", 12f, Palette.Cream);
                    break;

                case StationType.Sink:
                    s.icon = NewSprite("Sucias", view.transform, "tray_dirty", OrderFx, false);
                    s.icon.transform.localPosition = new Vector3(-0.2f, view.bodySize.y * 0.5f + 0.4f, 0f);
                    s.icon.enabled = false;
                    s.label = NewLabel("Cuenta", 12f, Palette.Cream);
                    break;

                case StationType.Counter:
                    s.label = NewLabel("Cerrar", 12f, Palette.Cream);
                    break;
            }
        }

        void BuildPlayer()
        {
            if (playerRoot == null) return;
            var holder = new GameObject("Carga").transform;
            holder.SetParent(playerRoot, false);
            holder.localPosition = new Vector3(0f, 2.3f, 0f);

            carriedItem = NewSprite("Objeto", holder, "dough", OrderPlayer + 2, true);
            carriedBuns = NewSprite("Bollos", holder, "tray_buns", OrderPlayer + 3, true);
            carriedItem.enabled = false;
            carriedBuns.enabled = false;

            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer icon = NewSprite("Pan" + i, holder, "bread", OrderPlayer + 4, true);
                icon.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
                icon.enabled = false;
                carriedIcons.Add(icon);
            }
        }

        void BuildHint()
        {
            hintBack = UiFactory.Image("Aviso", worldUi, art.Get("bubble"), Palette.Dim, true);
            UiFactory.Place((RectTransform)hintBack.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(120f, 22f));
            hintText = UiFactory.Text("Texto", hintBack.transform, "", 12f, Palette.Cream);
            hintText.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.Stretch((RectTransform)hintText.transform);
            hintBack.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------
        // Cada frame
        // ------------------------------------------------------------------

        public void Refresh(float dt)
        {
            if (sim == null) return;
            float time = Time.time;

            RefreshStations(time);
            RefreshVitrina();
            RefreshPlayer(time);
            RefreshCustomers(dt, time);
            RefreshHint(dt);
            RefreshTutorial(time);
            RefreshEffects(dt);
        }

        void RefreshStations(float time)
        {
            for (int i = 0; i < stations.Count && i < sim.Stations.Count; i++)
            {
                StationVisual s = stations[i];
                StationState state = sim.Stations[i];
                EnsureSlots(s, state.slots.Count);

                for (int k = 0; k < s.slots.Count; k++)
                {
                    SlotVisual slot = s.slots[k];
                    SlotState slotState = k < state.slots.Count ? state.slots[k] : null;
                    if (slotState == null)
                    {
                        slot.ring.Hide();
                        HideItem(slot);
                        continue;
                    }
                    slot.ring.Show(slotState.ring, slotState.Fraction, time);
                    ShowItem(s, slot, slotState);
                }

                // Resalte de la estación frente a la que está el panadero.
                float target = sim.Player.station == i ? (state.playerWorking ? 0.15f : 0.08f) : 0f;
                Color c = s.highlight.color;
                c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 2f);
                s.highlight.color = c;

                RefreshStationExtras(s, state);
            }
        }

        void EnsureSlots(StationVisual s, int count)
        {
            if (s.slots.Count == count) return;

            for (int k = 0; k < s.slots.Count; k++)
            {
                s.slots[k].ring.Destroy();
                if (s.slots[k].item != null) Destroy(s.slots[k].item.gameObject);
                if (s.slots[k].buns != null) Destroy(s.slots[k].buns.gameObject);
                if (s.slots[k].smoke != null) Destroy(s.slots[k].smoke.gameObject);
            }
            s.slots.Clear();

            StationType type = s.view.type;
            int order = OrderOf(type) + 1;
            for (int k = 0; k < count; k++)
            {
                var slot = new SlotVisual();
                slot.offset = SlotOffset(type, k, count);
                slot.ring = new RingView(worldUi, art.Get("ring"), art.Get("ring_back"), count > 1 ? 24f : 28f);
                slot.ring.SetWorldPosition(s.center + slot.offset);

                if (type == StationType.Kneading || type == StationType.Fermenter || type == StationType.Shaping
                    || type == StationType.Oven || type == StationType.Griddle)
                {
                    slot.item = NewSprite("Contenido" + k, s.view.transform, "dough", order, true);
                    slot.item.transform.localPosition = slot.offset;
                    slot.buns = NewSprite("Bollos" + k, s.view.transform, "tray_buns", order + 1, true);
                    slot.buns.transform.localPosition = slot.offset;
                    slot.smoke = NewSprite("Humo" + k, s.view.transform, "smoke", OrderFx, false);
                    slot.smoke.transform.localPosition = slot.offset + new Vector2(0f, 0.45f);
                    HideItem(slot);
                }
                s.slots.Add(slot);
            }
        }

        static Vector2 SlotOffset(StationType type, int slot, int count)
        {
            switch (type)
            {
                case StationType.Kneading: return new Vector2(0f, 0.25f);
                case StationType.Shaping: return new Vector2(0f, 0.06f);
                case StationType.Fermenter:
                case StationType.Oven:
                case StationType.Griddle:
                    return count <= 1 ? new Vector2(0f, 0.1f) : new Vector2(0f, 0.45f - slot * 0.8f);
                case StationType.Counter: return new Vector2(0.55f, 0.1f);
                default: return Vector2.zero;
            }
        }

        static void HideItem(SlotVisual slot)
        {
            if (slot.item != null) slot.item.enabled = false;
            if (slot.buns != null) slot.buns.enabled = false;
            if (slot.smoke != null) slot.smoke.enabled = false;
        }

        void ShowItem(StationVisual s, SlotVisual slot, SlotState state)
        {
            if (slot.item == null) return;
            Item item = state.content;
            if (item == null || state.ring == RingState.Hidden)
            {
                HideItem(slot);
                return;
            }

            slot.item.enabled = true;
            slot.smoke.enabled = state.ring == RingState.Spoiled;
            if (slot.smoke.enabled)
            {
                float puff = 1f + 0.15f * Mathf.Sin(Time.time * 5f);
                slot.smoke.transform.localScale = new Vector3(puff, puff, 1f);
            }

            if (item.IsTray)
            {
                slot.item.sprite = art.Get("tray");
                slot.item.transform.localScale = Vector3.one;
                slot.buns.enabled = true;

                Color recipe = RecipeColor(item.recipeId);
                Color raw = Palette.Raw(recipe);
                Color color;
                if (item.kind == ItemKind.BurntTray) color = Palette.Burnt;
                else if (s.view.type == StationType.Oven || s.view.type == StationType.Griddle)
                {
                    // En el horno el pan se va dorando; en rojo se empieza a quemar.
                    if (state.ring == RingState.Filling) color = Color.Lerp(raw, recipe, state.Fraction);
                    else if (state.ring == RingState.Spoiling) color = Color.Lerp(Palette.Burnt, recipe, state.Fraction);
                    else color = recipe;
                }
                else color = item.kind == ItemKind.RawTray ? raw : recipe;
                slot.buns.color = color;
                return;
            }

            slot.buns.enabled = false;
            float scale = 1f;
            string sprite = "dough";
            if (item.kind == ItemKind.SpoiledDough) sprite = "dough_spoiled";
            else if (item.kind == ItemKind.FermentedDough) sprite = "dough_fermented";
            else if (s.view.type == StationType.Kneading && state.ring == RingState.Filling) scale = 0.5f + 0.5f * state.Fraction;
            else if (s.view.type == StationType.Fermenter && state.ring == RingState.Filling) scale = 1f + 0.2f * state.Fraction;
            slot.item.sprite = art.Get(sprite);
            slot.item.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void RefreshStationExtras(StationVisual s, StationState state)
        {
            switch (s.view.type)
            {
                case StationType.Shaping:
                {
                    bool locked;
                    RecipeDef recipe = sim.ShapingSlotRecipe(s.view.index, out locked);
                    s.icon.enabled = recipe != null;
                    if (recipe != null) s.icon.color = locked ? new Color(0.2f, 0.14f, 0.1f, 0.8f) : RecipeColor(recipe.id);
                    if (s.view.body != null) s.view.body.color = recipe == null || locked ? new Color(0.72f, 0.7f, 0.68f) : Color.white;
                    break;
                }

                case StationType.Phone:
                {
                    // Sin menús: el teléfono muestra qué va a pedir y cuánto cuesta.
                    IngredientDef ing = sim.Phase != Phase.Cleanup ? sim.NextUrgentIngredient() : null;
                    bool near = sim.Player.station == s.index || state.slots[0].ring == RingState.Filling;
                    bool show = ing != null && near;
                    s.icon.enabled = show;
                    SetNumber(s, show ? sim.UrgentPrice(ing) : -1, "-", s.center + new Vector2(0.45f, s.view.bodySize.y * 0.5f + 0.45f));
                    if (show) s.icon.color = Palette.FromHex(ing.colorHex, Color.white);
                    break;
                }

                case StationType.Sink:
                {
                    bool show = sim.TraysDirty > 0;
                    s.icon.enabled = show;
                    SetNumber(s, show ? sim.TraysDirty : -1, "x", s.center + new Vector2(0.45f, s.view.bodySize.y * 0.5f + 0.4f));
                    break;
                }

                case StationType.Counter:
                    // Debajo del mostrador, donde ya no hay clientes, para no tapar al panadero.
                    SetLabel(s.label, sim.Phase == Phase.Cleanup ? "Cerrar caja" : "",
                             s.center + new Vector2(0f, -s.view.bodySize.y * 0.5f - 0.5f));
                    break;
            }
        }

        void RefreshVitrina()
        {
            if (vitrina == null) return;

            breadColors.Clear();
            List<RecipeDef> recipes = config.recipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                int count = sim.VitrinaCount(recipes[i].id);
                for (int k = 0; k < count; k++) breadColors.Add(RecipeColor(recipes[i].id));
            }

            int perRow = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(sim.VitrinaCapacity, breadColors.Count) / 2f));
            float width = vitrina.view.bodySize.x - 0.5f;
            float spacing = Mathf.Min(0.5f, width / perRow);
            float startX = -spacing * (perRow - 1) * 0.5f;

            while (breads.Count < breadColors.Count)
            {
                SpriteRenderer bread = NewSprite("Pan", vitrina.view.transform, "bread", OrderCounterFront + 1, true);
                bread.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
                breads.Add(bread);
            }

            for (int i = 0; i < breads.Count; i++)
            {
                bool visible = i < breadColors.Count;
                breads[i].enabled = visible;
                if (!visible) continue;
                int row = i / perRow;
                int col = i % perRow;
                breads[i].transform.localPosition = new Vector3(startX + col * spacing, 0.22f - row * 0.44f, 0f);
                breads[i].color = breadColors[i];
            }
        }

        void RefreshPlayer(float time)
        {
            if (playerRoot == null) return;
            PlayerState p = sim.Player;
            playerRoot.position = new Vector3(p.pos.x, p.pos.y, 0f);

            bool working = p.station >= 0 && p.station < sim.Stations.Count && sim.Stations[p.station].playerWorking;
            float bob = 0f;
            if (p.moving) bob = Mathf.Abs(Mathf.Sin(time * 14f)) * 0.08f;
            else if (working) bob = Mathf.Abs(Mathf.Sin(time * 22f)) * 0.04f;

            if (playerSprite != null)
            {
                playerSprite.transform.localPosition = new Vector3(0f, bob, 0f);
                if (Mathf.Abs(p.facing.x) > 0.2f) playerSprite.flipX = p.facing.x < 0f;
            }

            RefreshCarried(p.carried);
        }

        void RefreshCarried(Item item)
        {
            if (carriedItem == null) return;
            for (int i = 0; i < carriedIcons.Count; i++) carriedIcons[i].enabled = false;

            if (item == null)
            {
                carriedItem.enabled = false;
                carriedBuns.enabled = false;
                return;
            }

            carriedItem.enabled = true;
            carriedBuns.enabled = item.IsTray;

            switch (item.kind)
            {
                case ItemKind.Dough: carriedItem.sprite = art.Get("dough"); break;
                case ItemKind.FermentedDough: carriedItem.sprite = art.Get("dough_fermented"); break;
                case ItemKind.SpoiledDough: carriedItem.sprite = art.Get("dough_spoiled"); break;

                case ItemKind.RawTray:
                case ItemKind.BakedTray:
                case ItemKind.BurntTray:
                    carriedItem.sprite = art.Get("tray");
                    Color recipe = RecipeColor(item.recipeId);
                    carriedBuns.color = item.kind == ItemKind.BurntTray ? Palette.Burnt
                        : item.kind == ItemKind.RawTray ? Palette.Raw(recipe) : recipe;
                    break;

                case ItemKind.Order:
                    carriedItem.sprite = art.Get("bag");
                    int count = Mathf.Min(carriedIcons.Count, item.orderItems.Count);
                    for (int i = 0; i < count; i++)
                    {
                        carriedIcons[i].enabled = true;
                        carriedIcons[i].color = RecipeColor(item.orderItems[i]);
                        carriedIcons[i].transform.localPosition = new Vector3((i - (count - 1) * 0.5f) * 0.5f, 0.65f, 0f);
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------
        // Clientes
        // ------------------------------------------------------------------

        void RefreshCustomers(float dt, float time)
        {
            foreach (KeyValuePair<int, CustomerVisual> kv in customers) kv.Value.seen = false;

            for (int i = 0; i < sim.Queue.Count; i++)
            {
                Customer c = sim.Queue[i];
                CustomerVisual v;
                if (!customers.TryGetValue(c.id, out v))
                {
                    v = CreateCustomer(c);
                    customers[c.id] = v;
                }
                v.seen = true;
                v.target = QueueSpot(c.slot);
                RefreshCustomerUi(v, c, time);
            }

            gone.Clear();
            foreach (KeyValuePair<int, CustomerVisual> kv in customers)
            {
                CustomerVisual v = kv.Value;
                if (!v.seen && !v.leaving)
                {
                    v.leaving = true;
                    v.leaveTime = 0f;
                    v.target = new Vector2(v.pos.x, layout.customerEntry.y);
                    v.ui.gameObject.SetActive(false);
                }

                bool moving = (v.target - v.pos).sqrMagnitude > 0.0004f;
                v.pos = Vector2.MoveTowards(v.pos, v.target, 7f * dt);
                float bob = moving ? Mathf.Abs(Mathf.Sin(time * 14f + kv.Key)) * 0.08f : 0f;
                v.root.transform.position = new Vector3(v.pos.x, v.pos.y + bob, 0f);
                v.ui.anchoredPosition = v.pos * UiScale;

                if (!v.leaving) continue;
                v.leaveTime += dt;
                if (v.leaveTime > 1.5f || !moving) gone.Add(kv.Key);
            }

            for (int i = 0; i < gone.Count; i++)
            {
                CustomerVisual v = customers[gone[i]];
                Destroy(v.root);
                Destroy(v.ui.gameObject);
                customers.Remove(gone[i]);
            }
        }

        Vector2 QueueSpot(int slot)
        {
            if (layout.queueSpots.Count == 0) return Vector2.zero;
            Vec2 spot = layout.queueSpots[Mathf.Clamp(slot, 0, layout.queueSpots.Count - 1)];
            return new Vector2(spot.x, spot.y);
        }

        CustomerVisual CreateCustomer(Customer c)
        {
            var v = new CustomerVisual();
            v.root = new GameObject("Cliente " + c.id);
            v.root.transform.SetParent(dynamicRoot, false);
            v.pos = new Vector2(QueueSpot(c.slot).x, layout.customerEntry.y);
            v.target = v.pos;

            v.body = NewSprite("Cuerpo", v.root.transform, "customer", OrderCustomer, true);
            v.body.color = Palette.CustomerTint(c.id);
            if (c.vip)
            {
                v.crown = NewSprite("Corona", v.root.transform, "crown", OrderCustomer + 1, true);
                v.crown.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            }

            v.ui = UiFactory.Rect("Cliente " + c.id, worldUi);
            UiFactory.Place(v.ui, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), v.pos * UiScale, new Vector2(60f, 110f));

            // Pedido: un pan por artículo, teñido con el color de la receta.
            int items = c.order.Count;
            v.bubble = UiFactory.Image("Pedido", v.ui, art.Get("bubble"), c.vip ? Palette.Gold : Palette.Paper, true);
            UiFactory.Place((RectTransform)v.bubble.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                            new Vector2(0f, 74f), new Vector2(10f + items * 18f, 24f));
            for (int i = 0; i < items; i++)
            {
                Image icon = UiFactory.Image("Pan" + i, v.bubble.transform, art.Get("bread"), RecipeColor(c.order[i]));
                UiFactory.Place((RectTransform)icon.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                new Vector2((i - (items - 1) * 0.5f) * 18f, 0f), new Vector2(18f, 18f));
                v.icons.Add(icon);
            }

            v.barBack = UiFactory.Image("PacienciaFondo", v.ui, art.Get("white"), Palette.RingBack);
            UiFactory.Place((RectTransform)v.barBack.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                            new Vector2(0f, 66f), new Vector2(40f, 6f));
            v.barFill = UiFactory.Image("Paciencia", v.barBack.transform, art.Get("white"), Palette.Green);
            RectTransform fill = (RectTransform)v.barFill.transform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(0f, 1f);
            fill.offsetMax = new Vector2(0f, -1f);
            return v;
        }

        void RefreshCustomerUi(CustomerVisual v, Customer c, float time)
        {
            if (!v.ui.gameObject.activeSelf) v.ui.gameObject.SetActive(true);

            float fraction = c.PatienceFraction;
            bool calm = c.infinitePatience && fraction >= 0.999f;
            v.barFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            v.barFill.color = calm ? Palette.Calm : Palette.Patience(fraction);

            // Con poca paciencia el pedido tiembla para llamar la atención.
            float shake = !calm && fraction < 0.25f ? Mathf.Sin(time * 30f) * 1.5f : 0f;
            v.bubble.rectTransform.anchoredPosition = new Vector2(shake, 74f);
        }

        // ------------------------------------------------------------------
        // Avisos y tutorial
        // ------------------------------------------------------------------

        void RefreshHint(float dt)
        {
            BlockReason block = sim.IsPaused ? BlockReason.None : sim.Player.block;
            if (block != lastBlock)
            {
                lastBlock = block;
                blockTime = 0f;
            }
            else blockTime += dt;

            string text = Texts.Block(block);
            bool show = text.Length > 0 && blockTime > 0.35f;
            hintAlpha = Mathf.MoveTowards(hintAlpha, show ? 1f : 0f, dt * 6f);

            bool visible = hintAlpha > 0.01f;
            if (hintBack.gameObject.activeSelf != visible) hintBack.gameObject.SetActive(visible);
            if (!visible) return;

            if (show && hintText.text != text) hintText.text = text;
            float width = Mathf.Max(60f, hintText.preferredWidth + 18f);
            hintBack.rectTransform.sizeDelta = new Vector2(width, 22f);

            Vector2 anchor = new Vector2(sim.Player.pos.x, sim.Player.pos.y + 2.75f) * UiScale;
            float limit = 180f - width * 0.5f - 4f;
            anchor.x = Mathf.Clamp(anchor.x, -limit, limit);
            hintBack.rectTransform.anchoredPosition = anchor;

            Color back = Palette.Dim;
            back.a *= hintAlpha;
            hintBack.color = back;
            Color fore = Palette.Cream;
            fore.a = hintAlpha;
            hintText.color = fore;
        }

        void RefreshTutorial(float time)
        {
            bool tutorial = !sim.IsPaused && sim.Day <= config.rules.tutorialDays;
            if (!tutorial)
            {
                adviceTimer = 0f;
                arrow.enabled = false;
                if (hud != null) hud.SetTutorialText("");
                return;
            }

            // La misma lógica que usa el bot: la flecha guía por la cadena, estación por estación.
            // Se recalcula unas diez veces por segundo; no hace falta en cada frame.
            adviceTimer -= Time.deltaTime;
            if (adviceTimer <= 0f)
            {
                adviceTimer = 0.1f;
                tutorialAdvice = Advisor.Next(sim);
            }
            Advice advice = tutorialAdvice;
            if (hud != null) hud.SetTutorialText(Texts.Advice(advice.kind));

            if (advice.station < 0 || advice.station >= stations.Count)
            {
                arrow.enabled = false;
                return;
            }

            StationVisual s = stations[advice.station];
            float bounce = Mathf.Abs(Mathf.Sin(time * (advice.waiting ? 2.5f : 5f))) * 0.3f;
            arrow.enabled = true;
            arrow.transform.position = new Vector3(s.center.x, s.center.y + s.view.bodySize.y * 0.5f + 0.6f + bounce, 0f);
            Color color = Palette.Orange;
            color.a = advice.waiting ? 0.55f : 1f;
            arrow.color = color;
        }

        // ------------------------------------------------------------------
        // Eventos y efectos
        // ------------------------------------------------------------------

        public void OnEvent(GameEvent e)
        {
            switch (e.type)
            {
                case GameEventType.DayStarted:
                    ClearDynamic();
                    break;

                case GameEventType.CustomerServed:
                {
                    // Las monedas saltan del cliente al contador.
                    Vector2 from = QueueSpot(e.queueSlot) + new Vector2(0f, 1.6f);
                    Vector2 to = hud != null ? hud.CoinWorldPosition : from + Vector2.up * 6f;
                    int coins = Mathf.Clamp(e.amount + e.tip, 1, 8);
                    for (int i = 0; i < coins; i++)
                    {
                        Fx fx = SpriteFx("coin", from + new Vector2(Random.Range(-0.3f, 0.3f), 0f), to, 0.55f, -i * 0.06f);
                        fx.arc = 1.2f;
                    }
                    string text = "+" + e.amount + (e.tip > 0 ? " +" + e.tip : "");
                    TextFx(text, from + new Vector2(0f, 0.6f), Palette.Gold);
                    break;
                }

                case GameEventType.CustomerLost:
                {
                    Vector2 at = QueueSpot(e.queueSlot) + new Vector2(0f, 2.3f);
                    Fx fx = SpriteFx("face_lost", at, at + Vector2.up * 0.8f, 0.9f, 0f);
                    fx.fade = true;
                    TextFx("-" + config.rules.lostCustomerPenalty, at + new Vector2(0.6f, 0f), Palette.Red);
                    break;
                }

                case GameEventType.ItemSpoiled:
                case GameEventType.Trashed:
                case GameEventType.BreadDiscarded:
                    if (e.station >= 0 && e.station < stations.Count)
                    {
                        Vector2 at = stations[e.station].center + new Vector2(0f, 0.3f);
                        Fx fx = SpriteFx("smoke", at, at + Vector2.up * 0.9f, 0.7f, 0f);
                        fx.fade = true;
                        if (e.type == GameEventType.BreadDiscarded) TextFx("-" + e.amount + " panes", at + Vector2.up * 0.5f, Palette.Cream);
                    }
                    break;

                case GameEventType.Purchased:
                    if (e.station >= 0 && e.station < stations.Count)
                        TextFx("-" + e.amount, stations[e.station].center + new Vector2(0f, 1.2f), Palette.Red);
                    break;

                case GameEventType.TrayWashed:
                    if (e.station >= 0 && e.station < stations.Count)
                        TextFx("limpia", stations[e.station].center + new Vector2(0.4f, 1.3f), Palette.Cream);
                    break;
            }
        }

        Fx SpriteFx(string sprite, Vector2 from, Vector2 to, float duration, float startTime)
        {
            var fx = new Fx();
            fx.sprite = NewSprite("Fx", dynamicRoot, sprite, OrderFx + 20, false);
            fx.go = fx.sprite.gameObject;
            fx.from = from;
            fx.to = to;
            fx.duration = duration;
            fx.time = startTime;
            fx.sprite.enabled = startTime >= 0f;
            fx.go.transform.position = from;
            effects.Add(fx);
            return fx;
        }

        void TextFx(string text, Vector2 at, Color color)
        {
            var fx = new Fx();
            fx.text = NewLabel("FxTexto", 14f, color);
            fx.text.fontStyle = FontStyles.Bold;
            fx.text.text = text;
            fx.go = fx.text.gameObject;
            fx.from = at;
            fx.to = at + Vector2.up * 0.9f;
            fx.duration = 0.9f;
            fx.fade = true;
            effects.Add(fx);
        }

        void RefreshEffects(float dt)
        {
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                Fx fx = effects[i];
                fx.time += dt;
                if (fx.time < 0f) continue;

                float k = Mathf.Clamp01(fx.time / fx.duration);
                float eased = 1f - (1f - k) * (1f - k);
                Vector2 pos = Vector2.Lerp(fx.from, fx.to, eased) + Vector2.up * (fx.arc * Mathf.Sin(k * Mathf.PI));
                float alpha = fx.fade ? 1f - k * k : 1f;

                if (fx.sprite != null)
                {
                    fx.sprite.enabled = true;
                    fx.go.transform.position = pos;
                    Color c = fx.sprite.color;
                    c.a = alpha;
                    fx.sprite.color = c;
                }
                else if (fx.text != null)
                {
                    fx.text.rectTransform.anchoredPosition = pos * UiScale;
                    Color c = fx.text.color;
                    c.a = alpha;
                    fx.text.color = c;
                }

                if (k < 1f) continue;
                Destroy(fx.go);
                effects.RemoveAt(i);
            }
        }

        /// <summary>Quita clientes y efectos al empezar un día.</summary>
        void ClearDynamic()
        {
            foreach (KeyValuePair<int, CustomerVisual> kv in customers)
            {
                Destroy(kv.Value.root);
                Destroy(kv.Value.ui.gameObject);
            }
            customers.Clear();

            for (int i = 0; i < effects.Count; i++) Destroy(effects[i].go);
            effects.Clear();
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        static int OrderOf(StationType type)
        {
            return type == StationType.Vitrina || type == StationType.Counter ? OrderCounterFront : OrderStation;
        }

        Color RecipeColor(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId)) return Palette.Gold;
            Color color;
            if (recipeColors.TryGetValue(recipeId, out color)) return color;
            RecipeDef recipe = config.GetRecipe(recipeId);
            color = Palette.FromHex(recipe != null ? recipe.colorHex : null, Palette.Gold);
            recipeColors[recipeId] = color;
            return color;
        }

        SpriteRenderer NewSprite(string name, Transform parent, string spriteName, int order, bool lit)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = art != null ? art.Get(spriteName) : null;
            renderer.sortingOrder = order;
            Material material = lit ? litMaterial : unlitMaterial;
            if (material != null) renderer.sharedMaterial = material;
            return renderer;
        }

        TextMeshProUGUI NewLabel(string name, float size, Color color)
        {
            TextMeshProUGUI label = UiFactory.Text(name, worldUi, "", size, color);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 20f));
            return label;
        }

        /// <summary>Etiqueta con un número; el texto solo se rehace cuando el número cambia. Negativo la oculta.</summary>
        static void SetNumber(StationVisual s, int value, string prefix, Vector2 world)
        {
            TextMeshProUGUI label = s.label;
            if (label == null) return;
            bool show = value >= 0;
            if (label.gameObject.activeSelf != show) label.gameObject.SetActive(show);
            if (!show) return;
            if (value != s.shownNumber)
            {
                s.shownNumber = value;
                label.text = prefix + value;
            }
            label.rectTransform.anchoredPosition = world * UiScale;
        }

        static void SetLabel(TextMeshProUGUI label, string text, Vector2 world)
        {
            if (label == null) return;
            bool show = !string.IsNullOrEmpty(text);
            if (label.gameObject.activeSelf != show) label.gameObject.SetActive(show);
            if (!show) return;
            if (label.text != text) label.text = text;
            label.rectTransform.anchoredPosition = world * UiScale;
        }
    }
}
