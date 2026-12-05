using System;
using ShokuPan.Core;

namespace ShokuPan.Tests
{
    /// <summary>Conduce la simulación como un jugador: camina hasta una estación y se queda quieto.</summary>
    public class SimDriver
    {
        public const float Dt = 0.05f;

        public readonly GameSim Sim;

        public SimDriver() : this(GameConfig.CreateDefault(), null) { }

        public SimDriver(GameConfig config, SaveState save)
        {
            Sim = new GameSim(config, KitchenLayout.CreateDefault(), save, null);
            Sim.Resume();
            Sim.DismissAllNews();
        }

        /// <summary>Partida que arranca en el día indicado con masa de sobra.</summary>
        public static SimDriver AtDay(int day, GameConfig config = null, int doughs = 6)
        {
            config = config ?? GameConfig.CreateDefault();
            SaveState save = SaveState.NewGame(config, 4242);
            save.day = day;
            save.AddStock(config.rules.doughIngredientId, doughs - save.GetStock(config.rules.doughIngredientId));
            return new SimDriver(config, save);
        }

        public Item Carried { get { return Sim.Player.carried; } }

        public StationState Station(StationType type, int index = 0)
        {
            return Sim.Stations[Sim.Layout.FindStation(type, index)];
        }

        public SlotState Slot(StationType type, int slot = 0)
        {
            return Station(type).slots[slot];
        }

        public void Stand(float seconds)
        {
            int ticks = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < ticks; i++) Sim.Tick(Dt, Vec2.Zero);
        }

        /// <summary>Se queda quieto hasta que se cumpla la condición; devuelve false si se acaba el tiempo.</summary>
        public bool StandUntil(Func<bool> condition, float maxSeconds)
        {
            int ticks = (int)Math.Round(maxSeconds / Dt);
            for (int i = 0; i < ticks; i++)
            {
                if (condition()) return true;
                Sim.Tick(Dt, Vec2.Zero);
            }
            return condition();
        }

        public void WalkTo(Vec2 target)
        {
            for (int i = 0; i < 600; i++)
            {
                Vec2 delta = target - Sim.Player.pos;
                if (delta.Length < 0.3f) return;
                Sim.Tick(Dt, delta.Normalized);
            }
            throw new InvalidOperationException("No se pudo llegar a " + target);
        }

        public void WalkTo(StationType type, int index = 0)
        {
            StationPlacement place = Station(type, index).place;
            WalkTo(Sim.Layout.walkArea.Clamp(place.zone.Center));
            if (Sim.Layout.StationAt(Sim.Player.pos) != Sim.Layout.FindStation(type, index))
                throw new InvalidOperationException("El panadero no quedó frente a " + type);
        }

        /// <summary>Al centro de la cocina, lejos de toda estación.</summary>
        public void StepAway()
        {
            WalkTo(Sim.Layout.playerStart);
        }

        /// <summary>Camina a la estación y se queda quieto el tiempo dado.</summary>
        public void Use(StationType type, float seconds, int index = 0)
        {
            WalkTo(type, index);
            Stand(seconds);
        }

        public bool HasCarried(ItemKind kind)
        {
            return Carried != null && Carried.kind == kind;
        }

        /// <summary>Amasa hasta tener la masa en la mano (puesto 0 = masa normal, 1 = matcha).</summary>
        public void Knead(int puesto = 0)
        {
            WalkTo(StationType.Kneading, puesto);
            if (!StandUntil(delegate { return HasCarried(ItemKind.Dough); }, 12f))
                throw new InvalidOperationException("No salió la masa: " + Sim.Player.block);
        }

        /// <summary>Amasa y fermenta hasta tener la masa fermentada en la mano.</summary>
        public void FermentToHand(int puesto = 0)
        {
            Knead(puesto);
            WalkTo(StationType.Fermenter);
            if (!StandUntil(delegate { return HasCarried(ItemKind.FermentedDough); }, 20f))
                throw new InvalidOperationException("No fermentó: " + Sim.Player.block);
        }

        /// <summary>Moldea en la mesa de esa familia hasta tener la bandeja en la mano.</summary>
        public void ShapeAt(int board)
        {
            WalkTo(StationType.Shaping, board);
            if (!StandUntil(delegate { return HasCarried(ItemKind.RawTray); }, 10f))
                throw new InvalidOperationException("No se moldeó: " + Sim.Player.block);
        }

        /// <summary>Hornea la bandeja que se carga y la deja en la vitrina.</summary>
        public void BakeCarriedAndStock()
        {
            WalkTo(StationType.Oven);
            if (!StandUntil(delegate { return HasCarried(ItemKind.BakedTray); }, 20f))
                throw new InvalidOperationException("No se horneó: " + Sim.Player.block);
            WalkTo(StationType.Vitrina);
            if (!StandUntil(delegate { return Carried == null; }, 3f))
                throw new InvalidOperationException("No entró a la vitrina: " + Sim.Player.block);
        }

        /// <summary>Pone en la fila a un cliente con ese pedido y paciencia de sobra (sirve en la preparación).</summary>
        public Customer AddCustomer(params string[] order)
        {
            var c = new Customer
            {
                id = 9000 + Sim.Queue.Count,
                patienceMax = 999f,
                patience = 999f,
                status = CustomerStatus.Waiting,
                slot = Sim.Queue.Count
            };
            c.order.AddRange(order);
            Sim.Queue.Add(c);
            return c;
        }

        /// <summary>Recorre la cadena completa y deja los panes en la vitrina.</summary>
        public void BakeBatch(int recipeSlot = 0)
        {
            BakeToHand(recipeSlot);

            WalkTo(StationType.Vitrina);
            if (!StandUntil(delegate { return Carried == null; }, 3f))
                throw new InvalidOperationException("No entró a la vitrina: " + Sim.Player.block);
        }

        /// <summary>Recorre la cadena hasta salir del horno con la bandeja horneada en la mano.</summary>
        public void BakeToHand(int recipeSlot = 0)
        {
            Knead();

            WalkTo(StationType.Fermenter);
            if (!StandUntil(delegate { return HasCarried(ItemKind.FermentedDough); }, 20f))
                throw new InvalidOperationException("No fermentó: " + Sim.Player.block);

            WalkTo(StationType.Shaping, recipeSlot);
            if (!StandUntil(delegate { return HasCarried(ItemKind.RawTray); }, 10f))
                throw new InvalidOperationException("No se moldeó: " + Sim.Player.block);

            WalkTo(StationType.Oven);
            if (!StandUntil(delegate { return HasCarried(ItemKind.BakedTray); }, 20f))
                throw new InvalidOperationException("No se horneó: " + Sim.Player.block);
        }

        /// <summary>Toma el pedido en la vitrina y lo entrega en el mostrador.</summary>
        public void ServeOne()
        {
            WalkTo(StationType.Vitrina);
            if (!StandUntil(delegate { return HasCarried(ItemKind.Order); }, 3f))
                throw new InvalidOperationException("No se armó el pedido: " + Sim.Player.block);

            WalkTo(StationType.Counter);
            if (!StandUntil(delegate { return Carried == null; }, 8f))
                throw new InvalidOperationException("No se entregó: " + Sim.Player.block);
        }

        /// <summary>Deja jugar al bot hasta que el día termine (cierre o día perdido).</summary>
        public void PlayDayWithBot(float reactionDelay = 0f, float maxSeconds = 900f)
        {
            var bot = new BotPlayer { reactionDelay = reactionDelay };
            float elapsed = 0f;
            while (Sim.Phase != Phase.Closing && Sim.Phase != Phase.Failed && elapsed < maxSeconds)
            {
                Sim.DismissAllNews();
                Sim.Tick(Dt, bot.Decide(Sim, Dt));
                elapsed += Dt;
            }
        }
    }
}
