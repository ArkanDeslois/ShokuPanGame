using System;
using System.Collections.Generic;

namespace ShokuPan.Core
{
    public enum StationType
    {
        Kneading = 0,   // Mesa de amasado
        Fermenter = 1,  // Fermentadora
        Shaping = 2,    // Mesa de moldeado (un puesto por receta)
        Oven = 3,       // Horno
        Griddle = 4,    // Plancha (día 13, fuera de la semana 1)
        Vitrina = 5,    // Vitrina
        Sink = 6,       // Fregadero
        Counter = 7,    // Mostrador y caja
        Phone = 8,      // Teléfono del proveedor
        Trash = 9       // Basura
    }

    public enum StationKind
    {
        Active = 0,   // el anillo avanza solo mientras el panadero está parado ahí
        Passive = 1,  // el anillo avanza solo; luego ventana verde y roja
        Instant = 2   // sin espera
    }

    public enum UpgradeEffect
    {
        AddTray = 0,
        VitrinaCapacity = 1,
        PassiveKneading = 2,
        AddFermenterSlot = 3,
        AddOvenSlot = 4,
        AddGriddleSlot = 5,
        AutoWash = 6,
        PatienceBonus = 7
    }

    public enum SkillEffect
    {
        WalkSpeedPercent = 0,
        ReadyWindowBonus = 1,
        CarryCapacity = 2,
        TipCoins = 3
    }

    /// <summary>Reglas globales. Todo lo que el GDD marca como "propuesta" o "para ajustar" vive aquí.</summary>
    [Serializable]
    public class Rules
    {
        // Fases del día
        public float prepSeconds = 30f;
        public float openSeconds = 120f;
        /// <summary>Fracción de la tienda abierta en la que llegan los clientes (el resto es margen para atender al último).</summary>
        public float arrivalWindowFraction = 0.8f;
        public float firstArrivalDelay = 2f;
        /// <summary>Variación aleatoria de la llegada, como fracción del intervalo entre clientes.</summary>
        public float arrivalJitter = 0.25f;
        /// <summary>Tiempo parado en la caja para cerrar el día cuando ya no quedan clientes.</summary>
        public float closeRegisterSeconds = 1.5f;
        /// <summary>
        /// Al irse el último cliente la caja no cierra enseguida: espera este tiempo (o a que el
        /// panadero se mueva) para no cerrar el día por accidente justo después de la última entrega.
        /// </summary>
        public float cleanupGraceSeconds = 2.5f;

        // Anillos
        public float readyWindowSeconds = 10f;
        /// <summary>Duración del anillo rojo. El GDD no la fija; 5 s es propuesta.</summary>
        public float spoilSeconds = 5f;
        /// <summary>Pausa en verde antes de recoger solo en una estación activa, para que se vea el cambio.</summary>
        public float readyHoldSeconds = 0.25f;
        /// <summary>Tiempo quieto frente a una estación antes de que se active.</summary>
        public float activationDwellSeconds = 0.15f;
        /// <summary>La basura pide un poco más de quietud para no tirar cosas al pasar.</summary>
        public float trashDwellSeconds = 0.35f;

        // Panadero
        /// <summary>Tiles por segundo (5 = 80 px/s).</summary>
        public float playerSpeed = 5f;
        public float inputDeadZone = 0.15f;
        /// <summary>Magnitud del joystick a partir de la cual se camina a velocidad máxima.</summary>
        public float inputFullSpeedAt = 0.6f;

        // Producción
        public string doughIngredientId = "masa";
        /// <summary>Decisión pendiente del GDD: 6 (rinde de la masa) o 5 (app de pedidos).</summary>
        public int breadsPerDough = 6;
        public int startingTrays = 1;
        public int vitrinaCapacity = 12;

        // Clientes
        public int maxQueue = 4;
        public int maxLostCustomers = 5;
        public float vipPatience = 30f;
        public int vipPayMultiplier = 2;
        public int vipFirstDay = 4;
        public float vipChance = 0.2f;
        /// <summary>Probabilidad de cada artículo extra en un pedido, hasta el máximo del día.</summary>
        public float extraItemChance = 0.4f;
        /// <summary>Peso de una receta nueva en los pedidos: el día en que llega, el siguiente... y luego 1.</summary>
        public float[] newRecipeWeights = { 0.25f, 0.6f };
        /// <summary>Días de tutorial: los clientes no pierden la paciencia.</summary>
        public int tutorialDays = 1;
        public bool firstOrderOfNoveltyWaits = true;

        // Economía
        public int startingCoins = 0;
        public int startingDoughs = 2;
        public int tipCoins = 1;
        public float tipPatienceFraction = 0.5f;
        public int lostCustomerPenalty = 1;
        public int threeStarMaxLost = 0;
        public int twoStarMaxLost = 2;
        public int threeStarBonus = 3;
        public int debtLimit = 10;
        public int urgentPriceMultiplier = 2;
        public int upgradesPerDay = 1;

        // Contra deadloops
        public int failsBeforeRelief = 2;
        public int reliefCustomers = 2;
    }

    [Serializable]
    public class IngredientDef
    {
        public string id;
        public string name;
        /// <summary>Costo en el cierre por unidad (una unidad rinde una bandeja).</summary>
        public int cost;
        public string colorHex;
    }

    [Serializable]
    public class RecipeDef
    {
        public string id;
        public string name;
        public string origin;
        public int unlockDay;
        public int price;
        /// <summary>Ingrediente que se gasta al moldear; vacío si solo lleva masa.</summary>
        public string fillingId;
        public StationType cookStation = StationType.Oven;
        public string colorHex;
        /// <summary>Las recetas apagadas no se desbloquean ni se piden (plancha, familiar, etc.).</summary>
        public bool enabled = true;
    }

    [Serializable]
    public class StationDef
    {
        public StationType type;
        public string name;
        public StationKind kind;
        public float seconds;
        /// <summary>Si pasa de la ventana verde, el producto se pierde.</summary>
        public bool spoils;
    }

    [Serializable]
    public class UpgradeDef
    {
        public string id;
        public string name;
        public int cost;
        public string description;
        public UpgradeEffect effect;
        public int value;
        /// <summary>Mejora que hay que tener antes; vacío si no pide ninguna.</summary>
        public string requires;
        public bool enabled = true;
    }

    [Serializable]
    public class SkillDef
    {
        public string id;
        public string name;
        public int starCost;
        public string description;
        public SkillEffect effect;
        public int value;
        public bool enabled = true;
    }

    [Serializable]
    public class DayDef
    {
        public int day;
        public int customers;
        public int maxOrderSize;
        public float normalPatience;
        /// <summary>Nota de diseño (columna "Novedad" del GDD).</summary>
        public string note;
        /// <summary>Texto de la ventana de novedad al empezar el día; vacío si no hay.</summary>
        public string popup;
    }

    /// <summary>Todos los datos de balance del juego. Se edita desde el asset GameData, no en código.</summary>
    [Serializable]
    public class GameConfig
    {
        public Rules rules = new Rules();
        public List<IngredientDef> ingredients = new List<IngredientDef>();
        public List<RecipeDef> recipes = new List<RecipeDef>();
        public List<StationDef> stations = new List<StationDef>();
        public List<UpgradeDef> upgrades = new List<UpgradeDef>();
        public List<SkillDef> skills = new List<SkillDef>();
        public List<DayDef> days = new List<DayDef>();

        public IngredientDef GetIngredient(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < ingredients.Count; i++)
                if (ingredients[i].id == id) return ingredients[i];
            return null;
        }

        public RecipeDef GetRecipe(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < recipes.Count; i++)
                if (recipes[i].id == id) return recipes[i];
            return null;
        }

        public StationDef GetStation(StationType type)
        {
            for (int i = 0; i < stations.Count; i++)
                if (stations[i].type == type) return stations[i];
            return null;
        }

        public UpgradeDef GetUpgrade(string id)
        {
            for (int i = 0; i < upgrades.Count; i++)
                if (upgrades[i].id == id) return upgrades[i];
            return null;
        }

        public SkillDef GetSkill(string id)
        {
            for (int i = 0; i < skills.Count; i++)
                if (skills[i].id == id) return skills[i];
            return null;
        }

        /// <summary>Fila del día pedido; si la tabla no llega tan lejos, se usa la última fila anterior.</summary>
        public DayDef GetDay(int day)
        {
            DayDef best = null;
            for (int i = 0; i < days.Count; i++)
            {
                DayDef d = days[i];
                if (d.day <= day && (best == null || d.day > best.day)) best = d;
            }
            if (best == null && days.Count > 0) best = days[0];
            return best;
        }

        /// <summary>Último día con fila propia en la tabla.</summary>
        public int LastDefinedDay
        {
            get
            {
                int last = 0;
                for (int i = 0; i < days.Count; i++) last = Math.Max(last, days[i].day);
                return last;
            }
        }

        /// <summary>Recetas activas ordenadas por día de desbloqueo (el orden define los puestos de moldeado).</summary>
        public List<RecipeDef> EnabledRecipes()
        {
            var list = new List<RecipeDef>();
            for (int i = 0; i < recipes.Count; i++)
                if (recipes[i].enabled) list.Add(recipes[i]);
            list.Sort(delegate (RecipeDef a, RecipeDef b)
            {
                int byDay = a.unlockDay.CompareTo(b.unlockDay);
                return byDay != 0 ? byDay : string.CompareOrdinal(a.id, b.id);
            });
            return list;
        }

        public List<RecipeDef> UnlockedRecipes(int day)
        {
            List<RecipeDef> list = EnabledRecipes();
            list.RemoveAll(delegate (RecipeDef r) { return r.unlockDay > day; });
            return list;
        }

        // ------------------------------------------------------------------
        // Valores por defecto: las tablas del GDD (4 dic 2026).
        // ------------------------------------------------------------------

        public static GameConfig CreateDefault()
        {
            var c = new GameConfig();
            c.rules = new Rules();

            // Costos del cierre. Los marcados (propuesta) no están en la tabla de economía del GDD.
            c.ingredients.Add(Ing("masa", "Masa (ingredientes)", 2, "#EAD7B0"));
            c.ingredients.Add(Ing("huevo", "Huevo", 2, "#FFD95A"));                  // propuesta
            c.ingredients.Add(Ing("canela", "Canela y crema", 1, "#B5651D"));
            c.ingredients.Add(Ing("anko", "Anko (frijol dulce)", 1, "#7A3B46"));     // propuesta
            c.ingredients.Add(Ing("mozzarella", "Mozzarella", 2, "#FFF1C9"));
            c.ingredients.Add(Ing("matcha", "Matcha", 1, "#8DB255"));                // propuesta
            c.ingredients.Add(Ing("chorizo", "Chorizo", 2, "#C0392B"));
            c.ingredients.Add(Ing("chuleta", "Chuleta", 2, "#D9A066"));              // propuesta
            c.ingredients.Add(Ing("chorizo_tableno", "Chorizo tableño", 6, "#8E2B1F"));
            c.ingredients.Add(Ing("crema_fruta", "Crema y fruta", 2, "#FF8FA3"));    // propuesta

            c.recipes.Add(Rec("shokupan", "Shokupan", "Menú ShokuPan ($0.90)", 1, 1, "", StationType.Oven, "#F2C078", true));
            c.recipes.Add(Rec("tamago", "Tamago sando", "Tradicional", 3, 4, "huevo", StationType.Oven, "#FFE066", true));
            c.recipes.Add(Rec("canela", "Shokupan Canela", "Menú ShokuPan ($2.50)", 5, 3, "canela", StationType.Oven, "#C9773A", true));
            c.recipes.Add(Rec("anko", "Shokupan de anko", "Tradicional", 7, 3, "anko", StationType.Oven, "#9A5068", true));
            c.recipes.Add(Rec("queso", "Shokupan Queso", "Menú ShokuPan ($1.75)", 9, 2, "mozzarella", StationType.Oven, "#FFF3B0", true));
            // Pendientes de mecánica propia: matcha va en el amasado, la plancha llega el día 13,
            // y el familiar usa 4 panes de masa en un molde.
            c.recipes.Add(Rec("matcha", "Shokupan matcha", "Tradicional", 11, 2, "matcha", StationType.Oven, "#9CCC65", false));
            c.recipes.Add(Rec("shoripan", "Shoripán", "Menú ShokuPan ($2.25)", 13, 3, "chorizo", StationType.Griddle, "#D9534F", false));
            c.recipes.Add(Rec("katsu", "Katsu sando", "Tradicional", 15, 5, "chuleta", StationType.Griddle, "#D9A066", false));
            c.recipes.Add(Rec("tableno", "Shoripán Tableño", "Menú ShokuPan ($3.75)", 17, 4, "chorizo_tableno", StationType.Griddle, "#A93226", false));
            c.recipes.Add(Rec("fruit", "Fruit sando", "Tradicional", 19, 5, "crema_fruta", StationType.Oven, "#FF8FA3", false));
            c.recipes.Add(Rec("familiar", "Shokupan familiar de 450 g", "Menú ShokuPan ($4.50)", 21, 5, "", StationType.Oven, "#E0A458", false));

            c.stations.Add(Sta(StationType.Kneading, "Mesa de amasado", StationKind.Active, 5f, false));
            c.stations.Add(Sta(StationType.Fermenter, "Fermentadora", StationKind.Passive, 10f, true));
            c.stations.Add(Sta(StationType.Shaping, "Mesa de moldeado", StationKind.Active, 3f, false));
            c.stations.Add(Sta(StationType.Oven, "Horno", StationKind.Passive, 10f, true));
            c.stations.Add(Sta(StationType.Griddle, "Plancha", StationKind.Passive, 5f, true));
            c.stations.Add(Sta(StationType.Vitrina, "Vitrina", StationKind.Instant, 0f, false));
            c.stations.Add(Sta(StationType.Sink, "Fregadero", StationKind.Active, 3f, false));          // por bandeja
            c.stations.Add(Sta(StationType.Counter, "Mostrador y caja", StationKind.Active, 1f, false)); // por artículo
            c.stations.Add(Sta(StationType.Phone, "Teléfono del proveedor", StationKind.Active, 3f, false));
            c.stations.Add(Sta(StationType.Trash, "Basura", StationKind.Instant, 0f, false));

            c.upgrades.Add(Upg("segunda_bandeja", "Segunda bandeja", 5, "Dos tandas antes de tener que fregar", UpgradeEffect.AddTray, 1, "", true));
            c.upgrades.Add(Upg("vitrina_grande", "Vitrina grande", 10, "Guarda 18 panes listos en vez de 12", UpgradeEffect.VitrinaCapacity, 18, "", true));
            c.upgrades.Add(Upg("amasadora", "Amasadora", 10, "El amasado pasa a ser pasivo", UpgradeEffect.PassiveKneading, 1, "", true));
            c.upgrades.Add(Upg("tercera_bandeja", "Tercera bandeja", 15, "Tres tandas antes de tener que fregar", UpgradeEffect.AddTray, 1, "segunda_bandeja", true));
            c.upgrades.Add(Upg("fermentadora_doble", "Fermentadora doble", 15, "Dos masas fermentando a la vez", UpgradeEffect.AddFermenterSlot, 1, "", true));
            c.upgrades.Add(Upg("segundo_horno", "Segundo horno", 20, "Dos bandejas horneando a la vez", UpgradeEffect.AddOvenSlot, 1, "", true));
            c.upgrades.Add(Upg("plancha_doble", "Plancha doble", 20, "Dos productos en la plancha a la vez", UpgradeEffect.AddGriddleSlot, 1, "", false));
            c.upgrades.Add(Upg("robot_lavaplatos", "Robot lavaplatos", 25, "Friega las bandejas solo", UpgradeEffect.AutoWash, 1, "", true));
            c.upgrades.Add(Upg("banca_espera", "Banca de espera", 30, "Todos los clientes esperan 10 s más", UpgradeEffect.PatienceBonus, 10, "", true));

            c.skills.Add(Ski("pies_ligeros", "Pies ligeros", 3, "Caminas 15 % más rápido", SkillEffect.WalkSpeedPercent, 15, true));
            c.skills.Add(Ski("buen_ojo", "Buen ojo", 3, "La ventana verde dura 5 s más", SkillEffect.ReadyWindowBonus, 5, true));
            c.skills.Add(Ski("manos_grandes", "Manos grandes", 5, "Cargas dos cosas a la vez", SkillEffect.CarryCapacity, 2, false));
            c.skills.Add(Ski("sonrisa", "Sonrisa", 5, "Las propinas valen 2 monedas", SkillEffect.TipCoins, 2, true));

            c.days.Add(Day(1, 6, 1, 60f, "Shokupan y tutorial", ""));
            c.days.Add(Day(2, 8, 1, 60f, "Primera mejora disponible", ""));
            c.days.Add(Day(3, 9, 1, 60f, "Tamago sando", ""));
            c.days.Add(Day(4, 10, 1, 60f, "Cliente VIP", ""));
            c.days.Add(Day(5, 10, 2, 60f, "Shokupan Canela", "Desde hoy un cliente puede pedir hasta 2 artículos."));
            c.days.Add(Day(6, 11, 2, 45f, "Paciencia normal baja a 45 s", "Los clientes normales ahora esperan 45 s."));
            c.days.Add(Day(7, 12, 2, 45f, "Shokupan de anko", ""));
            c.days.Add(Day(8, 12, 2, 45f, "Sin novedad, día para consolidar", ""));
            c.days.Add(Day(9, 13, 2, 45f, "Shokupan Queso", ""));
            c.days.Add(Day(10, 14, 3, 45f, "Pedidos de 3", "Desde hoy un cliente puede pedir hasta 3 artículos."));

            return c;
        }

        static IngredientDef Ing(string id, string name, int cost, string colorHex)
        {
            return new IngredientDef { id = id, name = name, cost = cost, colorHex = colorHex };
        }

        static RecipeDef Rec(string id, string name, string origin, int unlockDay, int price, string fillingId,
                             StationType cookStation, string colorHex, bool enabled)
        {
            return new RecipeDef
            {
                id = id, name = name, origin = origin, unlockDay = unlockDay, price = price,
                fillingId = fillingId, cookStation = cookStation, colorHex = colorHex, enabled = enabled
            };
        }

        static StationDef Sta(StationType type, string name, StationKind kind, float seconds, bool spoils)
        {
            return new StationDef { type = type, name = name, kind = kind, seconds = seconds, spoils = spoils };
        }

        static UpgradeDef Upg(string id, string name, int cost, string description, UpgradeEffect effect, int value,
                              string requires, bool enabled)
        {
            return new UpgradeDef
            {
                id = id, name = name, cost = cost, description = description, effect = effect,
                value = value, requires = requires, enabled = enabled
            };
        }

        static SkillDef Ski(string id, string name, int starCost, string description, SkillEffect effect, int value, bool enabled)
        {
            return new SkillDef
            {
                id = id, name = name, starCost = starCost, description = description,
                effect = effect, value = value, enabled = enabled
            };
        }

        static DayDef Day(int day, int customers, int maxOrderSize, float normalPatience, string note, string popup)
        {
            return new DayDef
            {
                day = day, customers = customers, maxOrderSize = maxOrderSize,
                normalPatience = normalPatience, note = note, popup = popup
            };
        }
    }
}
