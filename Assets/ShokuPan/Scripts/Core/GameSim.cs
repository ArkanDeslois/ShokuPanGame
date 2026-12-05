using System;
using System.Collections.Generic;

namespace ShokuPan.Core
{
    public enum Phase
    {
        Prep = 0,     // preparación, sin clientes
        Open = 1,     // tienda abierta
        Cleanup = 2,  // se fue el último cliente: fregar con calma y cerrar la caja
        Closing = 3,  // menú del cierre (resultado y compras); la simulación está en pausa
        Failed = 4    // día perdido; la simulación está en pausa
    }

    /// <summary>
    /// El juego completo sin Unity: recibe el vector del joystick en cada tick y aplica las reglas del GDD.
    /// La vista solo lee este estado y lo dibuja.
    /// </summary>
    public sealed partial class GameSim
    {
        public GameConfig Config { get; private set; }
        public KitchenLayout Layout { get; private set; }
        public SaveState Save { get; private set; }
        /// <summary>Estado al abrir la tienda del último cierre: a donde se vuelve si se pierde el día.</summary>
        public SaveState NightSnapshot { get; private set; }

        public Phase Phase { get; private set; }
        public float PhaseTime { get; private set; }
        public float OpenTime { get; private set; }
        public float DayTime { get; private set; }
        /// <summary>El cierre se abrió sin resultado que mostrar (reintento o partida cargada).</summary>
        public bool ShopOnly { get; private set; }

        public PlayerState Player { get; private set; }
        public List<StationState> Stations { get; private set; }
        public List<Customer> Queue { get; private set; }
        public DayStats Stats { get; private set; }
        public DayResult LastResult { get; private set; }
        public DayDef DayDef { get; private set; }
        public int TotalCustomers { get; private set; }
        public List<NewsItem> PendingNews { get; private set; }
        public List<GameEvent> Events { get; private set; }

        public int TraysClean { get; private set; }
        public int TraysDirty { get; private set; }

        // Efectos de mejoras y skills, recalculados al empezar cada día.
        public int VitrinaCapacity { get; private set; }
        public bool PassiveKneading { get; private set; }
        public bool AutoWash { get; private set; }
        public int FermenterSlots { get; private set; }
        public int OvenSlots { get; private set; }
        public int GriddleSlots { get; private set; }
        public float PatienceBonus { get; private set; }
        public float SpeedMultiplier { get; private set; }
        public float ReadyWindow { get; private set; }
        public int TipCoins { get; private set; }

        /// <summary>La vista guarda en disco cuando se invoca (al terminar cada cierre).</summary>
        public Action SaveRequested;

        readonly List<Customer> pending = new List<Customer>();
        readonly Dictionary<string, int> vitrina = new Dictionary<string, int>();
        // Recetas del día en curso, calculadas una vez al empezarlo (se consultan en cada frame).
        List<RecipeDef> unlockedRecipes = new List<RecipeDef>();
        Random rng = new Random(1);
        int nextCustomerId = 1;
        bool dayOpen;
        bool movedInCleanup;

        public GameSim(GameConfig config, KitchenLayout layout) : this(config, layout, null, null) { }

        public GameSim(GameConfig config, KitchenLayout layout, SaveState save, SaveState nightSnapshot)
        {
            if (config == null) throw new ArgumentNullException("config");
            if (layout == null) throw new ArgumentNullException("layout");

            Config = config;
            Layout = layout;
            Save = save ?? SaveState.NewGame(config, 20261204);
            NightSnapshot = nightSnapshot ?? Save.Clone();

            Player = new PlayerState();
            Stations = new List<StationState>();
            Queue = new List<Customer>();
            Stats = new DayStats();
            PendingNews = new List<NewsItem>();
            Events = new List<GameEvent>();

            DayDef = CurrentDayDef();
            ComputeModifiers();
            RefreshRecipes();
            ResetTrays();
            BuildStations();
            Player.pos = layout.playerStart;
            Phase = Phase.Prep;
        }

        void RefreshRecipes()
        {
            unlockedRecipes = Config.UnlockedRecipes(Save.day);
        }

        /// <summary>Recetas desbloqueadas en el día en curso, por orden de desbloqueo.</summary>
        public List<RecipeDef> UnlockedToday { get { return unlockedRecipes; } }

        // ------------------------------------------------------------------
        // Lectura para la vista
        // ------------------------------------------------------------------

        public int Day { get { return Save.day; } }

        /// <summary>Se está jugando el tutorial de la abuela (antes del día 1).</summary>
        public bool InTutorial { get { return Save.tutorialPending; } }

        /// <summary>Panes que rinde una masa hoy (en el tutorial de la abuela, uno solo).</summary>
        public int BreadsPerDough
        {
            get
            {
                Rules r = Config.rules;
                return Math.Max(1, InTutorial ? r.tutorialBreads : r.breadsPerDough);
            }
        }

        /// <summary>Monedas que muestra el contador: lo guardado más la ganancia del día en curso.</summary>
        public int Coins { get { return Save.coins + (dayOpen ? Stats.Net : 0); } }

        public int PendingCount { get { return pending.Count; } }

        /// <summary>Clientes que faltan por irse (en fila o por llegar).</summary>
        public int CustomersLeft { get { return pending.Count + Queue.Count; } }

        /// <summary>Pausa pedida desde fuera del juego (el menú de ajustes): el día se detiene hasta quitarla.</summary>
        public bool UserPaused { get; set; }

        public bool IsPaused
        {
            get { return UserPaused || Phase == Phase.Closing || Phase == Phase.Failed || PendingNews.Count > 0; }
        }

        /// <summary>Ya se puede cerrar el día parándose en la caja.</summary>
        public bool CloseArmed
        {
            get
            {
                return Phase == Phase.Cleanup
                       && (movedInCleanup || PhaseTime >= Config.rules.cleanupGraceSeconds);
            }
        }

        public int VitrinaCount(string recipeId)
        {
            int n;
            return vitrina.TryGetValue(recipeId, out n) ? n : 0;
        }

        public int VitrinaTotal
        {
            get
            {
                int total = 0;
                foreach (KeyValuePair<string, int> kv in vitrina) total += kv.Value;
                return total;
            }
        }

        public int GetStock(string ingredientId) { return Save.GetStock(ingredientId); }

        public int FindStation(StationType type) { return Layout.FindStation(type); }

        public bool IsStationUnlocked(int index)
        {
            return index >= 0 && index < Stations.Count && Stations[index].unlocked;
        }

        /// <summary>Familia del puesto de moldeado (el puesto N es la familia N); null si no hay.</summary>
        public FamilyDef BoardFamily(int boardIndex)
        {
            List<FamilyDef> families = Config.families;
            return boardIndex >= 0 && boardIndex < families.Count ? families[boardIndex] : null;
        }

        /// <summary>Estación de moldeado de una familia, o -1.</summary>
        public int BoardOf(string familyId)
        {
            List<FamilyDef> families = Config.families;
            for (int i = 0; i < families.Count; i++)
                if (families[i].id == familyId) return Layout.FindStation(StationType.Shaping, i);
            return -1;
        }

        /// <summary>Masa que hace el puesto de amasado: el 0 la normal (""), el N la masa especial N-1; null si no hay.</summary>
        public string KneadDough(int puestoIndex)
        {
            if (puestoIndex <= 0) return "";
            int dough = puestoIndex - 1;
            return dough < Config.doughs.Count ? Config.doughs[dough].id : null;
        }

        /// <summary>Puesto de amasado que hace esa masa, o -1.</summary>
        public int KneadingFor(string doughId)
        {
            if (string.IsNullOrEmpty(doughId)) return Layout.FindStation(StationType.Kneading, 0);
            for (int i = 0; i < Config.doughs.Count; i++)
                if (Config.doughs[i].id == doughId) return Layout.FindStation(StationType.Kneading, i + 1);
            return -1;
        }

        /// <summary>Recetas desbloqueadas de una familia.</summary>
        public List<RecipeDef> FamilyRecipes(string familyId)
        {
            var list = new List<RecipeDef>();
            for (int i = 0; i < unlockedRecipes.Count; i++)
                if (unlockedRecipes[i].family == familyId) list.Add(unlockedRecipes[i]);
            return list;
        }

        /// <summary>La flecha debe guiar esta estación: es nueva y todavía no se usó.</summary>
        public bool StationNeedsGuide(int index)
        {
            if (!Config.rules.guideNewStations || !IsStationUnlocked(index)) return false;
            string key = GuideKey(Stations[index]);
            return key != null && !Save.usedStations.Contains(key);
        }

        /// <summary>Hay alguna estación nueva esperando su primer uso.</summary>
        public bool AnyStationNeedsGuide
        {
            get
            {
                for (int i = 0; i < Stations.Count; i++)
                    if (StationNeedsGuide(i)) return true;
                return false;
            }
        }

        /// <summary>Estaciones que llegan después del día 1 y que la flecha enseña la primera vez.</summary>
        static string GuideKey(StationState st)
        {
            if (st.type == StationType.Griddle) return "griddle";
            if (st.type == StationType.Kneading && st.place.index > 0) return "kneading:" + st.place.index;
            return null;
        }

        void MarkStationUsed(string key)
        {
            if (!Save.usedStations.Contains(key)) Save.usedStations.Add(key);
            if (!NightSnapshot.usedStations.Contains(key)) NightSnapshot.usedStations.Add(key);
        }

        /// <summary>Peso de la receta en los pedidos de hoy (una receta nueva pesa poco al llegar).</summary>
        public float RecipeWeightToday(RecipeDef recipe)
        {
            Rules r = Config.rules;
            float[] w = r.newRecipeWeights;
            int age = Save.day - recipe.unlockDay;
            if (recipe.unlockDay > 1 && w != null && age >= 0 && age < w.Length) return Math.Max(0.01f, w[age]);
            if (recipe.unlockDay > 1 && r.fadeAfterDays > 0 && age >= r.fadeAfterDays) return Math.Max(0.01f, r.fadedRecipeWeight);
            return 1f;
        }

        // ------------------------------------------------------------------
        // Flujo del día
        // ------------------------------------------------------------------

        /// <summary>Arranca desde el guardado: en la tienda del cierre si quedó pendiente, o al empezar el día.</summary>
        public void Resume()
        {
            if (Save.pendingShop)
            {
                Phase = Phase.Closing;
                ShopOnly = true;
                LastResult = null;
            }
            else
            {
                StartDay();
            }
        }

        public void StartDay()
        {
            DayDef = CurrentDayDef();
            ComputeModifiers();
            RefreshRecipes();
            rng = new Random(unchecked(Save.seed * 31 + Save.day * 7919 + Save.failStreak * 104729));

            Stats = new DayStats();
            ResetTrays();
            vitrina.Clear();
            BuildStations();

            Player.pos = Layout.playerStart;
            Player.carried = null;
            Player.moving = false;
            Player.stillTime = 0f;
            Player.station = Layout.StationAt(Player.pos);
            Player.block = BlockReason.None;

            GenerateCustomers();
            BuildNews();

            Phase = Phase.Prep;
            PhaseTime = 0f;
            OpenTime = 0f;
            DayTime = 0f;
            ShopOnly = false;
            dayOpen = true;
            Emit(GameEventType.DayStarted);
            Emit(GameEventType.PhaseChanged);
        }

        /// <summary>Avanza la simulación. input es el vector del joystick (magnitud 0..1).</summary>
        public void Tick(float dt, Vec2 input)
        {
            if (dt <= 0f || IsPaused) return;

            PhaseTime += dt;
            DayTime += dt;

            MovePlayer(dt, input);
            UpdatePassiveStations(dt);
            UpdateInteraction(dt);
            if (IsPaused) return;   // cerrar la caja abre el menú del cierre

            if (Phase == Phase.Prep && PrepDone())
            {
                Phase = Phase.Open;
                PhaseTime = 0f;
                OpenTime = 0f;
                Emit(GameEventType.PhaseChanged);
            }

            UpdateCustomers(dt);
        }

        /// <summary>La preparación termina por tiempo; en el tutorial de la abuela, cuando el pan llega a la vitrina.</summary>
        bool PrepDone()
        {
            return InTutorial ? VitrinaTotal > 0 : PhaseTime >= Config.rules.prepSeconds;
        }

        /// <summary>Tabla del día que toca; el tutorial de la abuela usa la suya (un cliente que pide un pan).</summary>
        DayDef CurrentDayDef()
        {
            DayDef table = Config.GetDay(Save.day);
            if (!InTutorial) return table;
            return new DayDef
            {
                day = Save.day,
                customers = Math.Max(1, Config.rules.tutorialCustomers),
                maxOrderSize = 1,
                normalPatience = table != null ? table.normalPatience : 60f,
                note = "Tutorial de la abuela",
                popup = "",
                popupEn = ""
            };
        }

        public void DismissNews()
        {
            if (PendingNews.Count == 0) return;
            string key = PendingNews[0].key;
            PendingNews.RemoveAt(0);
            if (!Save.seenNews.Contains(key)) Save.seenNews.Add(key);
            if (!NightSnapshot.seenNews.Contains(key)) NightSnapshot.seenNews.Add(key);
        }

        public void DismissAllNews()
        {
            while (PendingNews.Count > 0) DismissNews();
        }

        /// <summary>Del menú de día perdido a la tienda de la noche anterior.</summary>
        public void RetryAfterFail()
        {
            if (Phase != Phase.Failed) return;
            Phase = Phase.Closing;
            ShopOnly = true;
        }

        /// <summary>Confirma las compras del cierre, guarda y empieza el día siguiente.</summary>
        public void FinishClosing()
        {
            if (Phase != Phase.Closing) return;
            Save.pendingShop = false;
            RequestSave();
            StartDay();
        }

        // ------------------------------------------------------------------
        // Interno: inicio del día
        // ------------------------------------------------------------------

        void ComputeModifiers()
        {
            Rules r = Config.rules;
            VitrinaCapacity = r.vitrinaCapacity;
            PassiveKneading = false;
            AutoWash = false;
            FermenterSlots = 1;
            OvenSlots = 1;
            GriddleSlots = 1;
            PatienceBonus = 0f;

            for (int i = 0; i < Save.upgrades.Count; i++)
            {
                UpgradeDef u = Config.GetUpgrade(Save.upgrades[i]);
                if (u == null) continue;
                switch (u.effect)
                {
                    case UpgradeEffect.VitrinaCapacity: VitrinaCapacity = Math.Max(VitrinaCapacity, u.value); break;
                    case UpgradeEffect.PassiveKneading: PassiveKneading = true; break;
                    case UpgradeEffect.AddFermenterSlot: FermenterSlots += u.value; break;
                    case UpgradeEffect.AddOvenSlot: OvenSlots += u.value; break;
                    case UpgradeEffect.AddGriddleSlot: GriddleSlots += u.value; break;
                    case UpgradeEffect.AutoWash: AutoWash = true; break;
                    case UpgradeEffect.PatienceBonus: PatienceBonus += u.value; break;
                    // AddTray se aplica al comprar (sube traysTotal).
                }
            }

            SpeedMultiplier = 1f;
            ReadyWindow = r.readyWindowSeconds;
            TipCoins = r.tipCoins;

            for (int i = 0; i < Save.skills.Count; i++)
            {
                SkillDef s = Config.GetSkill(Save.skills[i]);
                if (s == null) continue;
                switch (s.effect)
                {
                    case SkillEffect.WalkSpeedPercent: SpeedMultiplier += s.value / 100f; break;
                    case SkillEffect.ReadyWindowBonus: ReadyWindow += s.value; break;
                    case SkillEffect.TipCoins: TipCoins = Math.Max(TipCoins, s.value); break;
                }
            }
        }

        void ResetTrays()
        {
            TraysDirty = Math.Max(0, Math.Min(Save.traysTotal, Save.traysDirty));
            TraysClean = Save.traysTotal - TraysDirty;
        }

        void BuildStations()
        {
            Stations.Clear();
            for (int i = 0; i < Layout.stations.Count; i++)
            {
                StationPlacement place = Layout.stations[i];
                var st = new StationState();
                st.index = i;
                st.place = place;
                st.type = place.type;
                st.def = Config.GetStation(place.type)
                         ?? new StationDef { type = place.type, name = place.type.ToString(), kind = StationKind.Instant };

                int slots = 1;
                if (place.type == StationType.Fermenter) slots = Math.Max(1, FermenterSlots);
                else if (place.type == StationType.Oven) slots = Math.Max(1, OvenSlots);
                else if (place.type == StationType.Griddle) slots = Math.Max(1, GriddleSlots);
                for (int s = 0; s < slots; s++) st.slots.Add(new SlotState());

                st.unlocked = ComputeUnlocked(place);
                Stations.Add(st);
            }
        }

        /// <summary>
        /// La panadería crece: el puesto de matcha llega con el Shokupan matcha, cada mesa de moldeado
        /// con la primera receta de su familia y la plancha con el Shoripán.
        /// </summary>
        bool ComputeUnlocked(StationPlacement place)
        {
            switch (place.type)
            {
                case StationType.Kneading:
                {
                    string dough = KneadDough(place.index);
                    if (dough == null) return false;
                    if (dough.Length == 0) return true;
                    for (int i = 0; i < unlockedRecipes.Count; i++)
                        if (unlockedRecipes[i].doughId == dough) return true;
                    return false;
                }

                case StationType.Shaping:
                {
                    FamilyDef family = BoardFamily(place.index);
                    return family != null && FamilyRecipes(family.id).Count > 0;
                }

                case StationType.Griddle:
                    for (int i = 0; i < unlockedRecipes.Count; i++)
                        if (unlockedRecipes[i].griddleFilling) return true;
                    return false;

                default:
                    return true;
            }
        }

        void GenerateCustomers()
        {
            Rules r = Config.rules;
            pending.Clear();
            Queue.Clear();

            int n = DayDef != null ? DayDef.customers : 0;
            if (Save.failStreak >= r.failsBeforeRelief) n = Math.Max(1, n - r.reliefCustomers);

            List<RecipeDef> recipes = unlockedRecipes;
            if (recipes.Count == 0) n = 0;
            TotalCustomers = n;
            if (n == 0) return;

            var weights = new float[recipes.Count];
            for (int i = 0; i < recipes.Count; i++) weights[i] = RecipeWeightToday(recipes[i]);

            bool vipDay = Save.day >= r.vipFirstDay;
            float window = Math.Max(0f, r.openSeconds * r.arrivalWindowFraction - r.firstArrivalDelay);
            float interval = n > 1 ? window / (n - 1) : 0f;
            int maxOrder = Math.Max(1, DayDef.maxOrderSize);

            for (int i = 0; i < n; i++)
            {
                var c = new Customer();
                c.id = nextCustomerId++;
                c.vip = vipDay && rng.NextDouble() < r.vipChance;

                int size = 1;
                while (size < maxOrder && rng.NextDouble() < r.extraItemChance) size++;
                for (int k = 0; k < size; k++)
                {
                    // Con repeatItemChance en 0 no se consume azar extra: los pedidos de siempre no cambian.
                    bool repeat = k > 0 && r.repeatItemChance > 0f && rng.NextDouble() < r.repeatItemChance;
                    c.order.Add(repeat ? c.order[0] : recipes[PickWeighted(weights)].id);
                }

                float jitter = i == 0 ? 0f : (float)(rng.NextDouble() * 2.0 - 1.0) * r.arrivalJitter * interval;
                c.arrivalTime = Math.Max(0f, r.firstArrivalDelay + i * interval + jitter);
                pending.Add(c);
            }

            pending.Sort(delegate (Customer a, Customer b)
            {
                int byTime = a.arrivalTime.CompareTo(b.arrivalTime);
                return byTime != 0 ? byTime : a.id.CompareTo(b.id);
            });

            // Cada novedad trae un primer pedido sin penalización.
            if (Save.day == r.vipFirstDay)
            {
                Customer firstVip = pending.Find(delegate (Customer c) { return c.vip; });
                if (firstVip == null)
                {
                    firstVip = pending[Math.Min(2, n - 1)];
                    firstVip.vip = true;
                }
                if (r.firstOrderOfNoveltyWaits) firstVip.infinitePatience = true;
            }

            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (recipe.unlockDay != Save.day || Save.day <= 1) continue;

                Customer first = pending.Find(delegate (Customer c) { return c.order.Contains(recipe.id); });
                if (first == null)
                {
                    first = pending[Math.Min(n - 1, Math.Max(1, n / 3))];
                    first.order[0] = recipe.id;
                }
                if (r.firstOrderOfNoveltyWaits) first.infinitePatience = true;
            }

            bool tutorial = Save.day <= r.tutorialDays || InTutorial;
            for (int i = 0; i < pending.Count; i++)
            {
                Customer c = pending[i];
                c.patienceMax = (c.vip ? r.vipPatience : DayDef.normalPatience) + PatienceBonus;
                c.patience = c.patienceMax;
                if (tutorial) c.infinitePatience = true;
                c.status = CustomerStatus.Pending;
            }
        }

        int PickWeighted(float[] weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Length; i++) total += weights[i];
            double roll = rng.NextDouble() * total;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll <= 0.0) return i;
            }
            return weights.Length - 1;
        }

        void BuildNews()
        {
            PendingNews.Clear();
            Rules r = Config.rules;

            if (Save.day <= r.tutorialDays) AddNews("tutorial", NewsKind.Tutorial, null, null);

            List<RecipeDef> recipes = unlockedRecipes;
            for (int i = 0; i < recipes.Count; i++)
            {
                if (recipes[i].unlockDay == Save.day && Save.day > 1)
                    AddNews("recipe:" + recipes[i].id, NewsKind.NewRecipe, recipes[i].id, null);
            }

            if (Save.day == r.vipFirstDay) AddNews("vip", NewsKind.Vip, null, null);

            if (DayDef != null && DayDef.day == Save.day && !string.IsNullOrEmpty(DayDef.popup))
                AddNews("day:" + Save.day, NewsKind.DayNote, null, DayDef.popup);   // el texto se elige por idioma al mostrarla

            if (Save.failStreak >= r.failsBeforeRelief)
                AddNews("relief:" + Save.day + ":" + Save.failStreak, NewsKind.Relief, null, null);
        }

        void AddNews(string key, NewsKind kind, string recipeId, string text)
        {
            if (Save.seenNews.Contains(key)) return;
            PendingNews.Add(new NewsItem { key = key, kind = kind, recipeId = recipeId, text = text, day = Save.day });
        }

        // ------------------------------------------------------------------
        // Interno: movimiento y clientes
        // ------------------------------------------------------------------

        void MovePlayer(float dt, Vec2 input)
        {
            Rules r = Config.rules;
            PlayerState p = Player;

            float mag = input.Length;
            if (mag > r.inputDeadZone)
            {
                Vec2 dir = input * (1f / mag);
                float throttle = r.inputFullSpeedAt > 0f ? Math.Min(1f, mag / r.inputFullSpeedAt) : 1f;
                float speed = r.playerSpeed * SpeedMultiplier * throttle;
                p.pos = Layout.walkArea.Clamp(p.pos + dir * (speed * dt));
                p.facing = dir;
                p.moving = true;
                p.stillTime = 0f;
                if (Phase == Phase.Cleanup) movedInCleanup = true;
            }
            else
            {
                p.moving = false;
                p.stillTime += dt;
            }

            p.station = Layout.StationAt(p.pos);
        }

        void UpdateCustomers(float dt)
        {
            if (Phase != Phase.Open) return;
            Rules r = Config.rules;
            OpenTime += dt;

            // Entra el siguiente solo si hay lugar en la fila.
            while (pending.Count > 0 && pending[0].arrivalTime <= OpenTime && Queue.Count < r.maxQueue)
            {
                Customer c = pending[0];
                pending.RemoveAt(0);
                c.slot = FirstFreeQueueSlot();
                c.status = CustomerStatus.Waiting;
                Queue.Add(c);
                Emit(GameEventType.CustomerEntered, -1, -1, c.id, c.slot);
            }

            for (int i = Queue.Count - 1; i >= 0; i--)
            {
                Customer c = Queue[i];
                // "Espera sin límite" vale mientras su pedido todavía se pueda completar.
                bool frozen = c.beingServed || (c.infinitePatience && CanStillServe(c));
                c.beingServed = false;
                if (frozen) continue;

                c.patience -= dt;
                if (c.patience > 0f) continue;

                LoseCustomer(c);
                if (Phase != Phase.Open) return;   // quinto cliente perdido: el día se repite
            }

            if (pending.Count == 0 && Queue.Count == 0)
            {
                Phase = Phase.Cleanup;
                PhaseTime = 0f;
                movedInCleanup = false;
                Emit(GameEventType.PhaseChanged);
            }
        }

        int FirstFreeQueueSlot()
        {
            for (int slot = 0; slot < Config.rules.maxQueue; slot++)
            {
                bool taken = false;
                for (int i = 0; i < Queue.Count; i++)
                    if (Queue[i].slot == slot) { taken = true; break; }
                if (!taken) return slot;
            }
            return Queue.Count;
        }

        void LoseCustomer(Customer c)
        {
            Queue.Remove(c);
            c.status = CustomerStatus.Lost;
            Stats.lost++;
            Stats.penalties += Config.rules.lostCustomerPenalty;
            Emit(GameEventType.CustomerLost, -1, -1, c.id, c.slot);

            if (Stats.lost >= Config.rules.maxLostCustomers) FailDay();
        }

        void ServeCustomer(Customer c, Item order)
        {
            Rules r = Config.rules;
            int price = 0;
            for (int i = 0; i < order.orderItems.Count; i++)
            {
                RecipeDef recipe = Config.GetRecipe(order.orderItems[i]);
                if (recipe != null) price += recipe.price;
            }
            if (c.vip) price *= r.vipPayMultiplier;

            // Propina si queda más de la mitad de la paciencia.
            bool tipped = c.patience > c.patienceMax * r.tipPatienceFraction;
            int tip = tipped ? TipCoins : 0;

            Stats.sales += price;
            Stats.tips += tip;
            Stats.served++;

            Queue.Remove(c);
            c.status = CustomerStatus.Served;
            Emit(GameEventType.CustomerServed, FindStation(StationType.Counter), -1, c.id, c.slot, price, tip);
        }

        // ------------------------------------------------------------------
        // Interno: fin del día
        // ------------------------------------------------------------------

        void EndDay()
        {
            if (InTutorial)
            {
                FinishTutorial();
                return;
            }

            Rules r = Config.rules;
            int stars = Stats.lost <= r.threeStarMaxLost ? 3 : (Stats.lost <= r.twoStarMaxLost ? 2 : 0);
            int bonus = stars == 3 ? r.threeStarBonus : 0;
            int earnings = Stats.Net + bonus;

            LastResult = MakeResult(true, stars, bonus, earnings);

            Save.coins += earnings;
            Save.stars += stars;
            Save.totalStars += stars;
            Save.starsPerDay.Add(stars);
            // Las bandejas que no se fregaron (o quedaron en uso) amanecen sucias.
            Save.traysDirty = Save.traysTotal - TraysClean;
            Save.day += 1;
            Save.failStreak = 0;
            Save.pendingShop = true;
            dayOpen = false;
            LastResult.coinsAfter = Save.coins;

            ClearKitchen();
            ResetTrays();
            NightSnapshot = Save.Clone();

            Phase = Phase.Closing;
            ShopOnly = false;
            Emit(GameEventType.DayPassed);
            RequestSave();
        }

        /// <summary>
        /// Fin del tutorial de la abuela. Lo que se ganó y se gastó era de ella: la partida vuelve a como
        /// empezó (monedas, masa, bandejas) y sigue con el día 1, sin compras de por medio.
        /// </summary>
        void FinishTutorial()
        {
            LastResult = MakeResult(true, 0, 0, 0);
            LastResult.tutorial = true;
            dayOpen = false;

            var seen = new List<string>(Save.seenNews);
            var used = new List<string>(Save.usedStations);
            Save = NightSnapshot.Clone();
            Save.tutorialPending = false;
            Save.pendingShop = false;
            for (int i = 0; i < seen.Count; i++)
                if (!Save.seenNews.Contains(seen[i])) Save.seenNews.Add(seen[i]);
            for (int i = 0; i < used.Count; i++)
                if (!Save.usedStations.Contains(used[i])) Save.usedStations.Add(used[i]);
            NightSnapshot = Save.Clone();
            LastResult.coinsAfter = Save.coins;

            ClearKitchen();
            ResetTrays();

            Phase = Phase.Closing;
            ShopOnly = false;
            Emit(GameEventType.TutorialFinished);
            RequestSave();
        }

        void FailDay()
        {
            LastResult = MakeResult(false, 0, 0, 0);
            dayOpen = false;

            // Día perdido: se vuelve al cierre de la noche anterior, con las monedas de entonces.
            int streak = Save.failStreak + 1;
            Save = NightSnapshot.Clone();
            Save.failStreak = streak;
            Save.pendingShop = true;
            NightSnapshot.failStreak = streak;
            NightSnapshot.pendingShop = true;
            LastResult.coinsAfter = Save.coins;

            ClearKitchen();
            ResetTrays();

            Phase = Phase.Failed;
            Emit(GameEventType.DayFailed);
            RequestSave();
        }

        DayResult MakeResult(bool passed, int stars, int bonus, int earnings)
        {
            var result = new DayResult();
            result.day = Save.day;
            result.passed = passed;
            result.stars = stars;
            result.bonus = bonus;
            result.served = Stats.served;
            result.lost = Stats.lost;
            result.totalCustomers = TotalCustomers;
            result.sales = Stats.sales;
            result.tips = Stats.tips;
            result.penalties = Math.Min(Stats.penalties, Stats.sales + Stats.tips);
            result.urgentSpend = Stats.urgentSpend;
            result.earnings = earnings;
            result.leftoverBreads = VitrinaTotal;
            result.seconds = DayTime;
            return result;
        }

        void ClearKitchen()
        {
            vitrina.Clear();
            pending.Clear();
            Queue.Clear();
            for (int i = 0; i < Stations.Count; i++)
            {
                Stations[i].playerWorking = false;
                Stations[i].deposits.Clear();
                for (int s = 0; s < Stations[i].slots.Count; s++) Stations[i].slots[s].Clear();
            }
            Player.carried = null;
            Player.block = BlockReason.None;
        }

        void RequestSave()
        {
            Action handler = SaveRequested;
            if (handler != null) handler();
        }

        void Emit(GameEventType type)
        {
            Emit(type, -1, -1, -1, -1, 0, 0, null);
        }

        void Emit(GameEventType type, int station, int slot)
        {
            Emit(type, station, slot, -1, -1, 0, 0, null);
        }

        void Emit(GameEventType type, int station, int slot, int customerId, int queueSlot)
        {
            Emit(type, station, slot, customerId, queueSlot, 0, 0, null);
        }

        void Emit(GameEventType type, int station, int slot, int customerId, int queueSlot, int amount, int tip)
        {
            Emit(type, station, slot, customerId, queueSlot, amount, tip, null);
        }

        void Emit(GameEventType type, int station, int slot, int customerId, int queueSlot, int amount, int tip, string id)
        {
            // La vista vacía la lista en cada frame; el tope evita que crezca sin fin en simulaciones sin vista.
            if (Events.Count > 512) Events.RemoveRange(0, 256);
            Events.Add(new GameEvent
            {
                type = type, station = station, slot = slot, customerId = customerId,
                queueSlot = queueSlot, amount = amount, tip = tip, id = id
            });
        }
    }
}
