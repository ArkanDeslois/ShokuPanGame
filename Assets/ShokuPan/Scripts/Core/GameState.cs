using System;
using System.Collections.Generic;

namespace ShokuPan.Core
{
    // ----------------------------------------------------------------------
    // Estado que sobrevive entre días (lo que se guarda en disco).
    // ----------------------------------------------------------------------

    [Serializable]
    public class StockEntry
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class SaveState
    {
        public int version = 2;
        /// <summary>Día que se está jugando o que toca jugar.</summary>
        public int day = 1;
        /// <summary>Puede ser negativo: es el fiado.</summary>
        public int coins;
        /// <summary>Estrellas sin gastar (moneda de las skills).</summary>
        public int stars;
        public int totalStars;
        public List<StockEntry> stock = new List<StockEntry>();
        public int traysTotal = 1;
        public int traysDirty;
        public List<string> upgrades = new List<string>();
        public List<string> skills = new List<string>();
        public List<string> seenNews = new List<string>();
        /// <summary>Estaciones nuevas que ya se usaron una vez (la flecha deja de guiarlas).</summary>
        public List<string> usedStations = new List<string>();
        public List<int> starsPerDay = new List<int>();
        /// <summary>Fallos seguidos en el día actual.</summary>
        public int failStreak;
        /// <summary>El día terminó pero falta confirmar las compras del cierre.</summary>
        public bool pendingShop;
        /// <summary>Falta el tutorial de la abuela: lo que se juega ahora es ese pan, no el día 1.</summary>
        public bool tutorialPending;
        public int seed;

        public int GetStock(string id)
        {
            for (int i = 0; i < stock.Count; i++)
                if (stock[i].id == id) return stock[i].count;
            return 0;
        }

        public void AddStock(string id, int delta)
        {
            if (string.IsNullOrEmpty(id)) return;
            for (int i = 0; i < stock.Count; i++)
            {
                if (stock[i].id != id) continue;
                stock[i].count = Math.Max(0, stock[i].count + delta);
                return;
            }
            stock.Add(new StockEntry { id = id, count = Math.Max(0, delta) });
        }

        public SaveState Clone()
        {
            var c = new SaveState();
            c.version = version;
            c.day = day;
            c.coins = coins;
            c.stars = stars;
            c.totalStars = totalStars;
            for (int i = 0; i < stock.Count; i++)
                c.stock.Add(new StockEntry { id = stock[i].id, count = stock[i].count });
            c.traysTotal = traysTotal;
            c.traysDirty = traysDirty;
            c.upgrades.AddRange(upgrades);
            c.skills.AddRange(skills);
            c.seenNews.AddRange(seenNews);
            if (usedStations != null) c.usedStations.AddRange(usedStations);
            c.starsPerDay.AddRange(starsPerDay);
            c.failStreak = failStreak;
            c.pendingShop = pendingShop;
            c.tutorialPending = tutorialPending;
            c.seed = seed;
            return c;
        }

        /// <param name="withTutorial">
        /// Empieza con el tutorial de la abuela (si las reglas lo tienen activado). Las pruebas y el
        /// simulador de balance arrancan directo en el día 1.
        /// </param>
        public static SaveState NewGame(GameConfig config, int seed, bool withTutorial = false)
        {
            var s = new SaveState();
            s.day = 1;
            s.tutorialPending = withTutorial && config.rules.grandmaTutorial;
            s.coins = config.rules.startingCoins;
            s.traysTotal = Math.Max(1, config.rules.startingTrays);
            s.traysDirty = 0;
            s.seed = seed;
            s.AddStock(config.rules.doughIngredientId, config.rules.startingDoughs);
            return s;
        }
    }

    // ----------------------------------------------------------------------
    // Estado de un día en curso (no se guarda).
    // ----------------------------------------------------------------------

    public enum ItemKind
    {
        Dough = 1,           // masa recién amasada (normal o especial)
        FermentedDough = 2,
        SpoiledDough = 3,    // sobrefermentada
        RawTray = 4,         // bandeja moldeada, sin hornear
        BakedTray = 5,
        BurntTray = 6,
        Order = 7,           // pedido armado para un cliente
        CookedFilling = 8,   // relleno de la plancha (cocinándose o listo para llevar a su mesa)
        BurntFilling = 9     // relleno quemado en la plancha
    }

    /// <summary>Lo que el panadero carga o lo que hay dentro de una estación.</summary>
    public class Item
    {
        public ItemKind kind;
        /// <summary>Bandeja: receta principal. Relleno de la plancha: receta a la que va.</summary>
        public string recipeId;
        /// <summary>Panes de la receta principal en la bandeja.</summary>
        public int count;
        /// <summary>Bandeja: receta de las porciones que sobran (las 2 del familiar salen como Shokupan).</summary>
        public string sideRecipeId;
        public int sideCount;
        /// <summary>Masa: vacío = normal; si no, la masa especial (matcha).</summary>
        public string doughId = "";
        /// <summary>Relleno de la plancha: ingrediente.</summary>
        public string fillingId;
        /// <summary>Recetas de un pedido (solo ItemKind.Order).</summary>
        public List<string> orderItems;
        public int customerId = -1;

        public bool IsTray
        {
            get { return kind == ItemKind.RawTray || kind == ItemKind.BakedTray || kind == ItemKind.BurntTray; }
        }

        public bool IsDough
        {
            get { return kind == ItemKind.Dough || kind == ItemKind.FermentedDough || kind == ItemKind.SpoiledDough; }
        }

        public bool IsFilling
        {
            get { return kind == ItemKind.CookedFilling || kind == ItemKind.BurntFilling; }
        }

        public bool IsSpoiled
        {
            get { return kind == ItemKind.SpoiledDough || kind == ItemKind.BurntTray || kind == ItemKind.BurntFilling; }
        }

        /// <summary>Panes de una receta en la bandeja, sumando lo principal y lo que sobra.</summary>
        public int BreadsOf(string recipe)
        {
            int n = 0;
            if (recipeId == recipe) n += count;
            if (sideRecipeId == recipe) n += sideCount;
            return n;
        }

        public static Item Dough() { return Dough(""); }

        public static Item Dough(string doughId)
        {
            return new Item { kind = ItemKind.Dough, doughId = doughId ?? "" };
        }

        public static Item RawTray(string recipeId, int count)
        {
            return new Item { kind = ItemKind.RawTray, recipeId = recipeId, count = count };
        }

        public static Item RawTray(string recipeId, int count, string sideRecipeId, int sideCount)
        {
            return new Item
            {
                kind = ItemKind.RawTray, recipeId = recipeId, count = count,
                sideRecipeId = sideCount > 0 ? sideRecipeId : null, sideCount = Math.Max(0, sideCount)
            };
        }

        public static Item CookedFilling(string fillingId, string recipeId)
        {
            return new Item { kind = ItemKind.CookedFilling, fillingId = fillingId, recipeId = recipeId, count = 1 };
        }

        public static Item Order(List<string> items, int customerId)
        {
            return new Item { kind = ItemKind.Order, orderItems = new List<string>(items), customerId = customerId, count = items.Count };
        }
    }

    /// <summary>Los tres estados del anillo del GDD, más oculto y perdido.</summary>
    public enum RingState
    {
        Hidden = 0,
        Filling = 1,   // blanco: trabajando
        Ready = 2,     // verde: listo para recoger
        Spoiling = 3,  // rojo: echándose a perder, el anillo se vacía
        Spoiled = 4    // producto perdido; hay que llevarlo a la basura
    }

    public class SlotState
    {
        public RingState ring = RingState.Hidden;
        /// <summary>Segundos transcurridos en el estado actual.</summary>
        public float t;
        public float duration;
        public float hold;
        public Item content;
        public int customerId = -1;
        public string tag;

        /// <summary>Cuánto del anillo se dibuja lleno, de 0 a 1.</summary>
        public float Fraction
        {
            get
            {
                switch (ring)
                {
                    case RingState.Filling:
                        return duration > 0f ? Math.Max(0f, Math.Min(1f, t / duration)) : 1f;
                    case RingState.Ready:
                        return 1f;
                    case RingState.Spoiling:
                        return duration > 0f ? 1f - Math.Max(0f, Math.Min(1f, t / duration)) : 0f;
                    default:
                        return 0f;
                }
            }
        }

        /// <summary>Segundos que quedan antes de perder el producto (verde + rojo); infinito si no aplica.</summary>
        public float TimeToSpoil(float spoilSeconds)
        {
            if (ring == RingState.Ready && duration > 0f) return Math.Max(0f, duration - t) + spoilSeconds;
            if (ring == RingState.Spoiling) return Math.Max(0f, duration - t);
            return float.PositiveInfinity;
        }

        public void Start(float seconds, Item item)
        {
            ring = RingState.Filling;
            t = 0f;
            duration = seconds;
            hold = 0f;
            content = item;
            customerId = -1;
            tag = null;
        }

        public void Clear()
        {
            ring = RingState.Hidden;
            t = 0f;
            duration = 0f;
            hold = 0f;
            content = null;
            customerId = -1;
            tag = null;
        }
    }

    public class StationState
    {
        public int index;
        public StationType type;
        public StationPlacement place;
        public StationDef def;
        public List<SlotState> slots = new List<SlotState>();
        /// <summary>Mesa de moldeado: rellenos de la plancha que esperan a la masa.</summary>
        public List<Item> deposits = new List<Item>();
        /// <summary>La estación ya está en la panadería (el puesto de matcha y la plancha llegan después).</summary>
        public bool unlocked = true;
        /// <summary>El panadero está trabajando aquí en este instante (para animar).</summary>
        public bool playerWorking;

        public SlotState FirstSlot(RingState ring)
        {
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].ring == ring) return slots[i];
            return null;
        }

        public int CountSlots(RingState ring)
        {
            int n = 0;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].ring == ring) n++;
            return n;
        }
    }

    public enum CustomerStatus
    {
        Pending = 0,
        Waiting = 1,
        Served = 2,
        Lost = 3
    }

    public class Customer
    {
        public int id;
        public bool vip;
        public List<string> order = new List<string>();
        public float patienceMax;
        public float patience;
        /// <summary>
        /// Primer pedido de una novedad o día de tutorial: espera sin límite mientras la panadería
        /// todavía pueda completar su pedido (ver GameSim.CanStillServe).
        /// </summary>
        public bool infinitePatience;
        public float arrivalTime;
        /// <summary>Lugar en la fila (0..maxQueue-1).</summary>
        public int slot = -1;
        public CustomerStatus status = CustomerStatus.Pending;
        public bool beingServed;

        public float PatienceFraction
        {
            get
            {
                if (patienceMax <= 0f) return 1f;
                return Math.Max(0f, Math.Min(1f, patience / patienceMax));
            }
        }
    }

    public enum BlockReason
    {
        None = 0,
        HandsFull = 1,
        NoIngredients = 2,
        NoCleanTray = 3,
        NoFilling = 4,
        StationBusy = 5,
        VitrinaFull = 6,
        MissingBread = 7,
        NeedOrder = 8,
        CustomerGone = 9,
        WrongItem = 10,
        NeedDough = 11,
        NothingToBuy = 12,
        NoCredit = 13,
        RecipeLocked = 14,
        NeedGriddleFilling = 15,   // la mesa de la plancha necesita primero el relleno cocinado
        NoDoughIngredient = 16,    // falta el ingrediente de la masa especial (matcha)
        DepositFull = 17,          // la mesa ya tiene todos los rellenos que caben
        WrongDough = 18            // la masa de matcha solo sirve en la mesa de Panes
    }

    public class PlayerState
    {
        /// <summary>Posición de los pies.</summary>
        public Vec2 pos;
        public Vec2 facing = new Vec2(0f, -1f);
        public bool moving;
        public float stillTime;
        public Item carried;
        /// <summary>Estación frente a la que está parado, o -1.</summary>
        public int station = -1;
        /// <summary>Por qué no pasa nada en la estación actual.</summary>
        public BlockReason block;
    }

    public class DayStats
    {
        public int served;
        public int lost;
        public int sales;
        public int tips;
        public int penalties;
        public int urgentSpend;
        public int spoiled;
        public int trashed;
        /// <summary>Panes que salieron de la vitrina llena para hacer lugar a otra receta.</summary>
        public int discarded;

        /// <summary>Ganancia del día: los clientes perdidos restan, pero nunca generan deuda.</summary>
        public int Net { get { return Math.Max(0, sales + tips - penalties); } }
    }

    public class DayResult
    {
        public int day;
        public bool passed;
        public int stars;
        public int bonus;
        public int served;
        public int lost;
        public int totalCustomers;
        public int sales;
        public int tips;
        public int penalties;
        public int urgentSpend;
        /// <summary>Ganancia del día con el bono incluido.</summary>
        public int earnings;
        public int leftoverBreads;
        public int coinsAfter;
        public float seconds;
        /// <summary>Terminó el tutorial de la abuela: no hay resultado ni compras, sigue la historia.</summary>
        public bool tutorial;
    }

    public enum NewsKind
    {
        Tutorial = 0,
        NewRecipe = 1,
        Vip = 2,
        DayNote = 3,
        Relief = 4
    }

    /// <summary>Ventana corta de novedad que se muestra al empezar el día.</summary>
    public class NewsItem
    {
        public string key;
        public NewsKind kind;
        public string recipeId;
        public string text;
        /// <summary>Día en que apareció (para buscar el texto del día en el idioma del jugador).</summary>
        public int day;
    }

    public enum GameEventType
    {
        PhaseChanged = 0,
        WorkStarted = 1,
        RingReady = 2,
        RingSpoiling = 3,
        ItemSpoiled = 4,
        ItemPicked = 5,
        ItemDeposited = 6,
        TrayWashed = 7,
        BreadStocked = 8,
        OrderPicked = 9,
        OrderReturned = 10,
        CustomerEntered = 11,
        CustomerServed = 12,
        CustomerLost = 13,
        Purchased = 14,
        Trashed = 15,
        DayPassed = 16,
        DayFailed = 17,
        DayStarted = 18,
        BreadDiscarded = 19,
        FillingDeposited = 20,
        TutorialFinished = 21
    }

    /// <summary>Lo que acaba de pasar, para que la vista ponga sonido y efectos.</summary>
    public struct GameEvent
    {
        public GameEventType type;
        public int station;
        public int slot;
        public int customerId;
        public int queueSlot;
        public int amount;
        public int tip;
        public string id;
    }
}
