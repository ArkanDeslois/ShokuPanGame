using System.Collections.Generic;
using ShokuPan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShokuPan.Game
{
    /// <summary>
    /// Dibuja el estado de la simulación: estaciones con sus anillos, el panadero y lo que carga,
    /// la vitrina, la fila de clientes con su pedido y paciencia, la flecha del tutorial, la abuela
    /// y los efectos. No decide nada: todas las reglas viven en GameSim.
    /// </summary>
    public partial class KitchenView : MonoBehaviour
    {
        /// <summary>Unidades del canvas de mundo por unidad de mundo (2 por cada píxel de la pantalla base).</summary>
        public const float UiScale = 32f;

        const int OrderStation = 10;
        const int OrderSign = 12;
        const int OrderPlayer = 40;
        const int OrderCounterFront = 60;
        const int OrderCustomer = 70;
        const int OrderFx = 200;

        /// <summary>Cuánto sube el letrero del puesto de moldeado sobre el centro del mueble (24 px).</summary>
        const float SignHeight = 1.5f;

        /// <summary>Paso de los clientes al entrar, avanzar en la fila e irse (unidades por segundo).</summary>
        const float CustomerSpeed = 4.5f;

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
        readonly List<VitrinaGroup> groups = new List<VitrinaGroup>();
        readonly List<KeyValuePair<string, int>> vitrinaContents = new List<KeyValuePair<string, int>>();
        readonly Dictionary<string, Color> colors = new Dictionary<string, Color>();

        StationVisual vitrina;
        Transform carryHolder;
        static readonly Vector3 CarryHeight = new Vector3(0f, 2.3f, 0f);
        // Cuadros de la caminata: [vista: 0 abajo, 1 arriba, 2 perfil][cuadro: 0 quieto, 1 y 2 pasos].
        readonly Sprite[,] bakerFrames = new Sprite[3, 3];
        readonly Sprite[,] customerFrames = new Sprite[3, 3];
        readonly Sprite[,] customerClothes = new Sprite[3, 3];
        SpriteRenderer carriedItem;
        SpriteRenderer carriedBuns;
        SpriteRenderer carriedFood;
        SpriteRenderer carriedSide;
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
            public SpriteRenderer item;   // masa, bandeja o relleno
            public SpriteRenderer buns;   // bollos crudos sobre la bandeja
            public SpriteRenderer food;   // el pan de la receta, ya horneado
            public SpriteRenderer side;   // lo que sobró del molde familiar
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
            public SpriteRenderer sign;
            public readonly List<SpriteRenderer> deposits = new List<SpriteRenderer>();
            public TextMeshProUGUI label;
            public int shownNumber = int.MinValue;
            public bool hidesWhenLocked;
        }

        class VitrinaGroup
        {
            public SpriteRenderer back;
            public SpriteRenderer front;
            public TextMeshProUGUI count;
            public int shownCount = -1;
        }

        class CustomerVisual
        {
            public GameObject root;
            public Transform figure;   // cuerpo, ropa y corona: lo que salta y se sacude
            public SpriteRenderer body;
            public SpriteRenderer clothes;
            public SpriteRenderer crown;
            public RectTransform ui;
            public Image bubble;
            public float bubbleY;
            public Image barBack;
            public Image barFill;
            public Vector2 pos;
            public Vector2 target;
            public int rank;   // lugar en la fila: 0 = frente a la caja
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

        public void Bind(GameSim sim, ArtLibrary art, HudView hud, DialogueView dialogue, List<StationView> views)
        {
            this.sim = sim;
            this.art = art;
            this.hud = hud;
            this.dialogue = dialogue;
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
                visual.hidesWhenLocked = views[i].type == StationType.Griddle
                                         || (views[i].type == StationType.Kneading && views[i].index > 0);
                BuildStation(visual);
                stations.Add(visual);
                if (views[i].type == StationType.Vitrina) vitrina = visual;
            }

            string[] facings = { "down", "up", "side" };
            for (int v = 0; v < 3; v++)
            {
                for (int f = 0; f < 3; f++)
                {
                    bakerFrames[v, f] = art.TryGet("baker_" + facings[v] + "_" + f) ?? art.Get("baker");
                    customerFrames[v, f] = art.TryGet("customer_" + facings[v] + "_" + f) ?? art.Get("customer");
                    customerClothes[v, f] = art.TryGet("customer_" + facings[v] + "_" + f + "_ropa");
                }
            }
            LoadTutorialArt(facings);

            Juice.ParticleMaterial = unlitMaterial;
            BuildPlayer();
            BuildGrandma();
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
                    // El pan que va a hacer la mesa, en la repisa de la pared.
                    s.sign = NewSprite("Letrero", view.transform, "bread", OrderSign, true);
                    s.sign.transform.localPosition = new Vector3(0f, SignHeight, 0f);
                    break;

                case StationType.Phone:
                    s.icon = NewSprite("Pedido", view.transform, "sack", OrderFx, false);
                    s.icon.transform.localPosition = new Vector3(-0.2f, view.bodySize.y * 0.5f + 0.45f, 0f);
                    s.icon.enabled = false;
                    s.label = NewLabel("Precio", 12f, Palette.Cream);
                    break;

                case StationType.Griddle:
                    // Sin menús: la plancha muestra qué relleno va a cocinar.
                    s.icon = NewSprite("Siguiente", view.transform, "filling_chorizo", OrderFx, false);
                    s.icon.transform.localPosition = new Vector3(-1.1f, view.bodySize.y * 0.5f + 0.2f, 0f);
                    s.icon.enabled = false;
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
            SpriteRenderer shadow = NewSprite("Sombra", playerRoot, "shadow", OrderPlayer - 1, false);
            shadow.transform.localPosition = new Vector3(0f, 0.06f, 0f);

            var holder = new GameObject("Carga").transform;
            holder.SetParent(playerRoot, false);
            holder.localPosition = CarryHeight;
            carryHolder = holder;

            carriedItem = NewSprite("Objeto", holder, "dough", OrderPlayer + 2, true);
            carriedBuns = NewSprite("Bollos", holder, "tray_buns", OrderPlayer + 3, true);
            carriedSide = NewSprite("Sobra", holder, "bread", OrderPlayer + 3, true);
            carriedSide.transform.localPosition = new Vector3(0.35f, 0.35f, 0f);
            carriedFood = NewSprite("Pan", holder, "bread", OrderPlayer + 4, true);
            carriedFood.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            carriedItem.enabled = false;
            carriedBuns.enabled = false;
            carriedSide.enabled = false;
            carriedFood.enabled = false;

            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer icon = NewSprite("Pedido" + i, holder, "bread", OrderPlayer + 5 + i, true);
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
            RefreshGrandma(dt, time);
            RefreshEffects(dt);
            RefreshFeel(dt);
        }

        void RefreshStations(float time)
        {
            for (int i = 0; i < stations.Count && i < sim.Stations.Count; i++)
            {
                StationVisual s = stations[i];
                StationState state = sim.Stations[i];

                // El puesto de matcha y la plancha aparecen el día que llegan.
                if (s.hidesWhenLocked)
                {
                    if (s.view.gameObject.activeSelf != state.unlocked) s.view.gameObject.SetActive(state.unlocked);
                    if (!state.unlocked)
                    {
                        for (int k = 0; k < s.slots.Count; k++) s.slots[k].ring.Hide();
                        continue;
                    }
                }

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
                    ShowItem(s, slot, slotState, time);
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
                SlotVisual old = s.slots[k];
                old.ring.Destroy();
                DestroySprite(old.item);
                DestroySprite(old.buns);
                DestroySprite(old.food);
                DestroySprite(old.side);
                DestroySprite(old.smoke);
            }
            s.slots.Clear();

            StationType type = s.view.type;
            int order = OrderOf(type) + 1;
            bool holdsItems = type == StationType.Kneading || type == StationType.Fermenter || type == StationType.Shaping
                              || type == StationType.Oven || type == StationType.Griddle;

            for (int k = 0; k < count; k++)
            {
                var slot = new SlotVisual();
                slot.offset = SlotOffset(type, k, count);
                slot.ring = new RingView(worldUi, art.Get("ring"), art.Get("ring_back"), count > 1 ? 24f : 28f);
                slot.ring.SetWorldPosition(s.center + slot.offset);

                if (holdsItems)
                {
                    Transform parent = s.view.transform;
                    slot.item = NewSprite("Contenido" + k, parent, "dough", order, true);
                    slot.item.transform.localPosition = slot.offset;
                    slot.buns = NewSprite("Bollos" + k, parent, "tray_buns", order + 1, true);
                    slot.buns.transform.localPosition = slot.offset;
                    slot.side = NewSprite("Sobra" + k, parent, "bread", order + 1, true);
                    slot.side.transform.localPosition = slot.offset + new Vector2(0.3f, 0.3f);
                    slot.food = NewSprite("Pan" + k, parent, "bread", order + 2, true);
                    slot.food.transform.localPosition = slot.offset + new Vector2(0f, 0.22f);
                    slot.smoke = NewSprite("Humo" + k, parent, "smoke", OrderFx, false);
                    slot.smoke.transform.localPosition = slot.offset + new Vector2(0f, 0.5f);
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
                case StationType.Griddle:
                    return count <= 1 ? new Vector2(0f, 0.2f) : new Vector2(slot == 0 ? -0.32f : 0.32f, 0.2f);
                case StationType.Fermenter:
                case StationType.Oven:
                    return count <= 1 ? new Vector2(0f, 0.1f) : new Vector2(0f, 0.45f - slot * 0.8f);
                case StationType.Counter: return new Vector2(0.55f, 0.1f);
                default: return Vector2.zero;
            }
        }

        static void HideItem(SlotVisual slot)
        {
            if (slot.item != null) slot.item.enabled = false;
            if (slot.buns != null) slot.buns.enabled = false;
            if (slot.food != null) slot.food.enabled = false;
            if (slot.side != null) slot.side.enabled = false;
            if (slot.smoke != null) slot.smoke.enabled = false;
        }

        void ShowItem(StationVisual s, SlotVisual slot, SlotState state, float time)
        {
            if (slot.item == null) return;
            Item item = state.content;
            if (item == null || state.ring == RingState.Hidden)
            {
                HideItem(slot);
                return;
            }

            slot.smoke.enabled = state.ring == RingState.Spoiled;
            if (slot.smoke.enabled)
            {
                float puff = 1f + 0.15f * Mathf.Sin(time * 5f);
                slot.smoke.transform.localScale = new Vector3(puff, puff, 1f);
            }

            if (item.IsTray) ShowTray(slot, item, s.view.type, state);
            else if (item.IsFilling) ShowFilling(slot, item, state, time);
            else ShowDough(slot, item, s.view.type, state);
        }

        /// <summary>Bandeja: bollos crudos mientras se moldea u hornea; el pan de la receta cuando sale del horno.</summary>
        void ShowTray(SlotVisual slot, Item item, StationType type, SlotState state)
        {
            slot.item.enabled = true;
            slot.item.sprite = art.Get("tray");
            slot.item.color = Color.white;
            slot.item.transform.localScale = Vector3.one;

            bool baking = (type == StationType.Oven || type == StationType.Griddle) && state.ring == RingState.Filling;
            if (item.kind == ItemKind.RawTray || baking)
            {
                Color recipe = RecipeColor(item.recipeId);
                Color raw = Palette.Raw(recipe);
                slot.buns.enabled = true;
                slot.buns.color = baking ? Color.Lerp(raw, recipe, state.Fraction) : raw;
                slot.food.enabled = false;
                slot.side.enabled = false;
                return;
            }

            // Ya horneada: en rojo se va quemando; quemada queda casi negra.
            Color tint = Color.white;
            if (item.kind == ItemKind.BurntTray) tint = Palette.Burnt;
            else if (state.ring == RingState.Spoiling) tint = Color.Lerp(Palette.Burnt, Color.white, state.Fraction);

            slot.buns.enabled = false;
            ShowBread(slot.food, item.recipeId, tint);
            slot.side.enabled = item.sideCount > 0;
            if (slot.side.enabled) ShowBread(slot.side, item.sideRecipeId, tint * 0.92f);
        }

        void ShowFilling(SlotVisual slot, Item item, SlotState state, float time)
        {
            slot.buns.enabled = false;
            slot.food.enabled = false;
            slot.side.enabled = false;
            slot.item.enabled = true;
            slot.item.sprite = art.Filling(item.fillingId);

            Color tint = Color.white;
            float scale = 1f;
            if (state.ring == RingState.Filling)
            {
                tint = Color.Lerp(new Color(1f, 0.78f, 0.78f), Color.white, state.Fraction);
                scale = 1f + 0.05f * Mathf.Sin(time * 18f);   // chisporrotea
            }
            else if (state.ring == RingState.Spoiling) tint = Color.Lerp(Palette.Burnt, Color.white, state.Fraction);
            if (item.kind == ItemKind.BurntFilling) tint = Palette.Burnt;

            slot.item.color = tint;
            slot.item.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void ShowDough(SlotVisual slot, Item item, StationType type, SlotState state)
        {
            slot.buns.enabled = false;
            slot.food.enabled = false;
            slot.side.enabled = false;
            slot.item.enabled = true;

            float scale = 1f;
            string sprite = "dough";
            if (item.kind == ItemKind.SpoiledDough) sprite = "dough_spoiled";
            else if (item.kind == ItemKind.FermentedDough) sprite = "dough_fermented";
            else if (type == StationType.Kneading && state.ring == RingState.Filling) scale = 0.5f + 0.5f * state.Fraction;
            else if (type == StationType.Fermenter && state.ring == RingState.Filling) scale = 1f + 0.2f * state.Fraction;

            slot.item.sprite = art.Get(sprite);
            slot.item.color = item.kind == ItemKind.SpoiledDough ? Color.white : DoughColor(item.doughId);
            slot.item.transform.localScale = new Vector3(scale, scale, 1f);
        }

        void RefreshStationExtras(StationVisual s, StationState state)
        {
            switch (s.view.type)
            {
                case StationType.Shaping: RefreshBoard(s, state); break;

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

                case StationType.Griddle:
                {
                    bool near = sim.Player.station == s.index && sim.Player.carried == null;
                    RecipeDef next = near && state.FirstSlot(RingState.Hidden) != null ? sim.NextGriddleRecipe() : null;
                    s.icon.enabled = next != null;
                    if (next != null) s.icon.sprite = art.Filling(next.fillingId);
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
                    SetLabel(s.label, sim.Phase == Phase.Cleanup ? Texts.CloseRegisterLabel : "",
                             s.center + new Vector2(0f, -s.view.bodySize.y * 0.5f - 0.5f));
                    break;
            }
        }

        /// <summary>
        /// Mesa de moldeado: en la repisa se ve el pan que haría ahora con la masa que se carga (o con
        /// masa normal); apagado si le falta el relleno. Sobre la mesa, los rellenos de la plancha que esperan.
        /// </summary>
        void RefreshBoard(StationVisual s, StationState state)
        {
            if (s.view.body != null) s.view.body.color = state.unlocked ? Color.white : new Color(0.72f, 0.7f, 0.68f);

            if (!state.unlocked)
            {
                s.sign.enabled = false;
                SyncDeposits(s, state);
                return;
            }

            Item carried = sim.Player.carried;
            string dough = carried != null && carried.kind == ItemKind.FermentedDough ? carried.doughId : "";
            BlockReason reason;
            RecipeDef preview = sim.PreviewShaping(s.index, dough, out reason);
            RecipeDef shown = preview ?? FamilyFavorite(state);

            s.sign.enabled = shown != null;
            if (shown != null)
            {
                ShowBread(s.sign, shown.id, Color.white);
                if (preview == null) s.sign.color = new Color(0.45f, 0.42f, 0.4f, 0.85f);   // le falta algo
            }
            SyncDeposits(s, state);
        }

        /// <summary>La receta que más falta de la familia de la mesa, se pueda hacer o no.</summary>
        RecipeDef FamilyFavorite(StationState state)
        {
            FamilyDef family = sim.BoardFamily(state.place.index);
            if (family == null) return null;
            RecipeDef best = null;
            float bestNeed = float.NegativeInfinity;
            List<RecipeDef> recipes = sim.UnlockedToday;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].family != family.id) continue;
                float need = sim.RecipeNeed(recipes[i]);
                if (best == null || need > bestNeed)
                {
                    best = recipes[i];
                    bestNeed = need;
                }
            }
            return best;
        }

        void SyncDeposits(StationVisual s, StationState state)
        {
            while (s.deposits.Count < state.deposits.Count)
            {
                SpriteRenderer filling = NewSprite("Relleno", s.view.transform, "filling_chorizo", OrderStation + 4, true);
                filling.transform.localPosition = new Vector3(0f, 0.42f + 0.18f * s.deposits.Count, 0f);
                s.deposits.Add(filling);
            }
            for (int i = 0; i < s.deposits.Count; i++)
            {
                bool show = i < state.deposits.Count;
                s.deposits[i].enabled = show;
                if (show) s.deposits[i].sprite = art.Filling(state.deposits[i].fillingId);
            }
        }

        void RefreshVitrina()
        {
            if (vitrina == null) return;

            sim.VitrinaContents(vitrinaContents);
            int n = vitrinaContents.Count;
            while (groups.Count < n) groups.Add(CreateGroup());

            float width = vitrina.view.bodySize.x - 0.6f;
            float spacing = n > 0 ? Mathf.Min(1.25f, width / n) : 0f;
            float startX = -spacing * (n - 1) * 0.5f;

            for (int i = 0; i < groups.Count; i++)
            {
                VitrinaGroup g = groups[i];
                bool visible = i < n;
                g.front.enabled = visible;
                if (!visible)
                {
                    g.back.enabled = false;
                    if (g.count.gameObject.activeSelf) g.count.gameObject.SetActive(false);
                    continue;
                }

                string id = vitrinaContents[i].Key;
                int count = vitrinaContents[i].Value;
                float x = startX + i * spacing;

                ShowBread(g.front, id, Color.white);
                g.front.transform.localPosition = new Vector3(x, 0.05f, 0f);

                // Con dos o más, se asoma otro pan detrás: se lee como una pila.
                g.back.enabled = count >= 2;
                if (g.back.enabled)
                {
                    ShowBread(g.back, id, new Color(0.82f, 0.8f, 0.78f));
                    g.back.transform.localPosition = new Vector3(x - 0.2f, 0.17f, 0f);
                }

                if (!g.count.gameObject.activeSelf) g.count.gameObject.SetActive(true);
                if (g.shownCount != count)
                {
                    g.shownCount = count;
                    g.count.text = "×" + count;
                }
                g.count.rectTransform.anchoredPosition = (vitrina.center + new Vector2(x + 0.42f, -0.38f)) * UiScale;
            }
        }

        VitrinaGroup CreateGroup()
        {
            var g = new VitrinaGroup();
            g.back = NewSprite("PilaAtras", vitrina.view.transform, "bread", OrderCounterFront + 1, true);
            g.front = NewSprite("Pila", vitrina.view.transform, "bread", OrderCounterFront + 2, true);
            g.count = NewLabel("Cuantos", 13f, Palette.Cream);
            return g;
        }

        void RefreshPlayer(float time)
        {
            if (playerRoot == null) return;
            PlayerState p = sim.Player;
            playerRoot.position = new Vector3(p.pos.x, p.pos.y, 0f);

            bool working = p.station >= 0 && p.station < sim.Stations.Count && sim.Stations[p.station].playerWorking;
            float bob = working ? Mathf.Abs(Mathf.Sin(time * 22f)) * 0.04f : 0f;

            if (playerSprite != null)
            {
                // Caminata en cuatro direcciones: la vista según hacia dónde mira, dos pasos al caminar.
                int view;
                bool flip = false;
                if (Mathf.Abs(p.facing.x) > Mathf.Abs(p.facing.y))
                {
                    view = 2;
                    flip = p.facing.x > 0f;   // el perfil está dibujado mirando a la izquierda
                }
                else view = p.facing.y > 0f ? 1 : 0;
                int frame = p.moving ? 1 + (int)(time * 7f) % 2 : 0;

                // En el tutorial de la abuela, el panadero todavía es un niño.
                bool kid = KidMode;
                if (kid != kidShown)
                {
                    kidShown = kid;
                    if (carryHolder != null) carryHolder.localPosition = CarryNow;
                }
                playerSprite.sprite = (kid ? kidFrames : bakerFrames)[view, frame];
                playerSprite.flipX = flip;
                playerSprite.transform.localPosition = new Vector3(0f, bob, 0f);
            }

            RefreshCarried(p.carried);
        }

        void RefreshCarried(Item item)
        {
            if (carriedItem == null) return;
            carriedItem.enabled = false;
            carriedBuns.enabled = false;
            carriedFood.enabled = false;
            carriedSide.enabled = false;
            for (int i = 0; i < carriedIcons.Count; i++) carriedIcons[i].enabled = false;
            if (item == null) return;

            carriedItem.enabled = true;
            carriedItem.color = Color.white;

            switch (item.kind)
            {
                case ItemKind.Dough:
                case ItemKind.FermentedDough:
                case ItemKind.SpoiledDough:
                    carriedItem.sprite = art.Get(item.kind == ItemKind.Dough ? "dough"
                        : item.kind == ItemKind.FermentedDough ? "dough_fermented" : "dough_spoiled");
                    if (item.kind != ItemKind.SpoiledDough) carriedItem.color = DoughColor(item.doughId);
                    break;

                case ItemKind.RawTray:
                    carriedItem.sprite = art.Get("tray");
                    carriedBuns.enabled = true;
                    carriedBuns.color = Palette.Raw(RecipeColor(item.recipeId));
                    break;

                case ItemKind.BakedTray:
                case ItemKind.BurntTray:
                {
                    carriedItem.sprite = art.Get("tray");
                    Color tint = item.kind == ItemKind.BurntTray ? Palette.Burnt : Color.white;
                    ShowBread(carriedFood, item.recipeId, tint);
                    carriedSide.enabled = item.sideCount > 0;
                    if (carriedSide.enabled) ShowBread(carriedSide, item.sideRecipeId, tint * 0.92f);
                    break;
                }

                case ItemKind.CookedFilling:
                case ItemKind.BurntFilling:
                    carriedItem.sprite = art.Filling(item.fillingId);
                    if (item.kind == ItemKind.BurntFilling) carriedItem.color = Palette.Burnt;
                    break;

                case ItemKind.Order:
                    carriedItem.sprite = art.Get("bag");
                    int count = Mathf.Min(carriedIcons.Count, item.orderItems.Count);
                    for (int i = 0; i < count; i++)
                    {
                        ShowBread(carriedIcons[i], item.orderItems[i], Color.white);
                        carriedIcons[i].transform.localPosition = new Vector3((i - (count - 1) * 0.5f) * 0.6f, 0.85f, 0f);
                    }
                    break;
            }
        }

        // ------------------------------------------------------------------
        // Clientes
        // ------------------------------------------------------------------

        /// <summary>
        /// La fila frente a la caja va por orden de llegada: el primero frente a la registradora y los
        /// demás detrás, hacia la izquierda. Cuando alguien se va, los de atrás avanzan. Es solo la
        /// vista: el panadero puede atender a cualquiera cuyo pedido esté listo.
        /// </summary>
        void RefreshCustomers(float dt, float time)
        {
            foreach (KeyValuePair<int, CustomerVisual> kv in customers) kv.Value.seen = false;

            for (int i = 0; i < sim.Queue.Count; i++)
            {
                Customer c = sim.Queue[i];
                CustomerVisual v;
                if (!customers.TryGetValue(c.id, out v))
                {
                    v = CreateCustomer(c, i);
                    customers[c.id] = v;
                }
                v.seen = true;
                v.rank = i;
                v.target = QueueSpot(i);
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

                Vector2 step = v.target - v.pos;
                bool moving = step.sqrMagnitude > 0.0004f;
                v.pos = Vector2.MoveTowards(v.pos, v.target, CustomerSpeed * dt);
                v.root.transform.position = new Vector3(v.pos.x, v.pos.y, 0f);
                v.ui.anchoredPosition = v.pos * UiScale;

                // Caminando, miran hacia donde van (de perfil al avanzar en la fila). Quietos, el
                // primero mira la caja (de espaldas) y los demás miran hacia adelante en la fila.
                int view;
                bool flip = false;
                if (moving)
                {
                    if (Mathf.Abs(step.x) > Mathf.Abs(step.y))
                    {
                        view = 2;
                        flip = step.x > 0f;   // el perfil está dibujado mirando a la izquierda
                    }
                    else view = step.y > 0f ? 1 : 0;
                }
                else if (v.leaving) view = 0;
                else if (v.rank == 0) view = 1;
                else
                {
                    view = 2;
                    flip = true;
                }
                int frame = moving ? 1 + (int)(time * 7f + kv.Key) % 2 : 0;
                v.body.sprite = customerFrames[view, frame];
                v.body.flipX = flip;
                if (v.clothes != null)
                {
                    v.clothes.sprite = customerClothes[view, frame];
                    v.clothes.flipX = flip;
                }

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

        /// <summary>Dónde se ve ahora un cliente (sus pies); si ya no está, su lugar en la fila.</summary>
        Vector2 CustomerFeet(int customerId, int queueSlot)
        {
            CustomerVisual v;
            return customers.TryGetValue(customerId, out v) ? v.pos : QueueSpot(queueSlot);
        }

        CustomerVisual CreateCustomer(Customer c, int rank)
        {
            var v = new CustomerVisual();
            v.root = new GameObject("Cliente " + c.id);
            v.root.transform.SetParent(dynamicRoot, false);
            // Entra desde la calle, abajo, y sube derecho a su lugar en la fila.
            v.rank = rank;
            v.pos = new Vector2(QueueSpot(rank).x, layout.customerEntry.y);
            v.target = v.pos;

            SpriteRenderer shadow = NewSprite("Sombra", v.root.transform, "shadow", OrderCustomer - 1, false);
            shadow.transform.localPosition = new Vector3(0f, 0.06f, 0f);

            v.figure = new GameObject("Figura").transform;
            v.figure.SetParent(v.root.transform, false);
            v.body = NewSprite("Cuerpo", v.figure, "customer", OrderCustomer, true);
            v.body.sprite = customerFrames[1, 0];
            if (customerClothes[1, 0] != null)
            {
                // La ropa va en su propia capa: el color de cada cliente no tiñe la cara.
                v.clothes = NewSprite("Ropa", v.figure, "customer", OrderCustomer + 1, true);
                v.clothes.sprite = customerClothes[1, 0];
                v.clothes.color = Palette.CustomerTint(c.id);
            }
            else v.body.color = Palette.CustomerTint(c.id);

            if (c.vip)
            {
                v.crown = NewSprite("Corona", v.figure, "crown", OrderCustomer + 2, true);
                v.crown.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            }

            v.ui = UiFactory.Rect("Cliente " + c.id, worldUi);
            UiFactory.Place(v.ui, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), v.pos * UiScale, new Vector2(80f, 150f));

            // Pedido: el pan de cada artículo, grande y de dos en dos para que se lea de un vistazo.
            const float icon = 30f;
            int items = c.order.Count;
            int cols = Mathf.Min(2, items);
            int rows = (items + 1) / 2;
            v.bubbleY = 70f;
            v.bubble = UiFactory.Image("Pedido", v.ui, art.Get("bubble"), c.vip ? Palette.Gold : Palette.Paper, true);
            UiFactory.Place((RectTransform)v.bubble.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                            new Vector2(0f, v.bubbleY), new Vector2(8f + cols * icon, 6f + rows * icon));
            for (int i = 0; i < items; i++)
            {
                int row = i / 2;
                int inRow = row == rows - 1 && items % 2 == 1 ? 1 : cols;
                int col = i % 2;
                float x = (col - (inRow - 1) * 0.5f) * icon;
                float y = ((rows - 1) * 0.5f - row) * icon;

                Sprite sprite = art.Bread(c.order[i]) ?? art.Get("bread");
                Image image = UiFactory.Image("Pan" + i, v.bubble.transform, sprite,
                                              art.Bread(c.order[i]) != null ? Color.white : RecipeColor(c.order[i]));
                image.preserveAspect = true;
                UiFactory.Place((RectTransform)image.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                new Vector2(x, y), new Vector2(icon, icon));
            }

            v.barBack = UiFactory.Image("PacienciaFondo", v.ui, art.Get("white"), Palette.RingBack);
            UiFactory.Place((RectTransform)v.barBack.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                            new Vector2(0f, 62f), new Vector2(40f, 6f));
            v.barFill = UiFactory.Image("Paciencia", v.barBack.transform, art.Get("white"), Palette.Green);
            RectTransform fill = (RectTransform)v.barFill.transform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(0f, 1f);
            fill.offsetMax = new Vector2(0f, -1f);

            // Llega con su pedido: la burbuja aparece con un "pop".
            Juice.PopIn(v.bubble.transform, 0.32f);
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
            v.bubble.rectTransform.anchoredPosition = new Vector2(shake, v.bubbleY);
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

        /// <summary>
        /// La flecha guía el tutorial de la abuela, todo el día 1 y, después, el primer uso de cada
        /// estación nueva (puesto de matcha, plancha), con la misma lógica que usa el bot. Con la
        /// abuela, ella explica cada paso en su cuadro; después, el consejo va en la barra de arriba.
        /// </summary>
        void RefreshTutorial(float time)
        {
            bool grandma = sim.InTutorial && dialogue != null;
            bool tutorialDay = sim.Day <= config.rules.tutorialDays;
            bool active = !sim.IsPaused && (tutorialDay || grandma || sim.AnyStationNeedsGuide);
            if (!active)
            {
                adviceTimer = 0f;
                arrow.enabled = false;
                if (hud != null) hud.SetTutorialText("");
                if (dialogue != null) dialogue.Say(null);
                return;
            }

            // Se recalcula unas diez veces por segundo; no hace falta en cada frame.
            adviceTimer -= Time.deltaTime;
            bool fresh = adviceTimer <= 0f;
            if (fresh)
            {
                adviceTimer = 0.1f;
                tutorialAdvice = Advisor.Next(sim);
            }
            Advice advice = tutorialAdvice;

            if (!tutorialDay && !grandma && !AboutNewStation(advice))
            {
                arrow.enabled = false;
                if (hud != null) hud.SetTutorialText("");
                return;
            }

            if (grandma)
            {
                GrandmaAdvice(advice, fresh);
                if (hud != null) hud.SetTutorialText("");
            }
            else
            {
                if (dialogue != null) dialogue.Say(null);
                if (hud != null) hud.SetTutorialText(Texts.Advice(advice.kind));
            }
            if (advice.station < 0 || advice.station >= stations.Count)
            {
                arrow.enabled = false;
                return;
            }

            StationVisual s = stations[advice.station];
            float top = s.view.type == StationType.Shaping ? SignHeight + 0.5f : s.view.bodySize.y * 0.5f;
            float bounce = Mathf.Abs(Mathf.Sin(time * (advice.waiting ? 2.5f : 5f))) * 0.3f;
            arrow.enabled = true;
            arrow.transform.position = new Vector3(s.center.x, s.center.y + top + 0.6f + bounce, 0f);
            Color color = Palette.Orange;
            color.a = advice.waiting ? 0.55f : 1f;
            arrow.color = color;
        }

        /// <summary>El consejo tiene que ver con una estación que todavía no se usó.</summary>
        bool AboutNewStation(Advice advice)
        {
            if (advice.station >= 0 && sim.StationNeedsGuide(advice.station)) return true;
            switch (advice.kind)
            {
                case AdviceKind.KneadMatcha:
                case AdviceKind.GriddleStart:
                case AdviceKind.GriddleWait:
                case AdviceKind.GriddleTake:
                    return true;
                case AdviceKind.DepositFilling:
                    return sim.StationNeedsGuide(sim.FindStation(StationType.Griddle));
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Eventos y efectos
        // ------------------------------------------------------------------

        public void OnEvent(GameEvent e)
        {
            FeelEvent(e);
            switch (e.type)
            {
                case GameEventType.DayStarted:
                    ClearDynamic();
                    break;

                case GameEventType.CustomerServed:
                {
                    // Las monedas saltan del cliente al contador.
                    Vector2 from = CustomerFeet(e.customerId, e.queueSlot) + new Vector2(0f, 1.6f);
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
                    Vector2 at = CustomerFeet(e.customerId, e.queueSlot) + new Vector2(0f, 2.3f);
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
                        if (e.type == GameEventType.BreadDiscarded) TextFx(Texts.BreadLost(e.amount), at + Vector2.up * 0.5f, Palette.Cream);
                    }
                    break;

                case GameEventType.Purchased:
                    if (e.station >= 0 && e.station < stations.Count)
                        TextFx("-" + e.amount, stations[e.station].center + new Vector2(0f, 1.2f), Palette.Red);
                    break;

                case GameEventType.TrayWashed:
                    if (e.station >= 0 && e.station < stations.Count)
                        TextFx(Texts.TrayClean, stations[e.station].center + new Vector2(0.4f, 1.3f), Palette.Cream);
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
            fx.text.text = text;
            fx.text.rectTransform.anchoredPosition = at * UiScale;   // nace en su lugar, no en el centro
            Juice.PopIn(fx.text.transform, 0.2f);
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
            Juice.ClearParticles();
            grandmaPlaced = false;
        }

        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        static int OrderOf(StationType type)
        {
            return type == StationType.Vitrina || type == StationType.Counter ? OrderCounterFront : OrderStation;
        }

        /// <summary>Pone el pan de la receta en el renderer; si la receta no tiene arte propio, el pan genérico teñido.</summary>
        void ShowBread(SpriteRenderer renderer, string recipeId, Color tint)
        {
            Sprite own = art.Bread(recipeId);
            renderer.enabled = true;
            renderer.sprite = own ?? art.Get("bread");
            renderer.color = own != null ? tint : tint * RecipeColor(recipeId);
        }

        Color RecipeColor(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId)) return Palette.Gold;
            Color color;
            if (colors.TryGetValue("r:" + recipeId, out color)) return color;
            RecipeDef recipe = config.GetRecipe(recipeId);
            color = Palette.FromHex(recipe != null ? recipe.colorHex : null, Palette.Gold);
            colors["r:" + recipeId] = color;
            return color;
        }

        /// <summary>Color de la masa: la normal sin teñir; la especial (matcha) con su color.</summary>
        Color DoughColor(string doughId)
        {
            if (string.IsNullOrEmpty(doughId)) return Color.white;
            Color color;
            if (colors.TryGetValue("d:" + doughId, out color)) return color;
            DoughDef dough = config.GetDough(doughId);
            color = Color.Lerp(Color.white, Palette.FromHex(dough != null ? dough.colorHex : null, Color.white), 0.85f);
            colors["d:" + doughId] = color;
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

        static void DestroySprite(SpriteRenderer renderer)
        {
            if (renderer != null) Destroy(renderer.gameObject);
        }

        TextMeshProUGUI NewLabel(string name, float size, Color color)
        {
            TextMeshProUGUI label = UiFactory.Text(name, worldUi, "", size, color);
            UiFactory.Outline(label);   // sobre el mundo se leen mejor con contorno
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
