using System;
using System.Collections.Generic;

namespace ShokuPan.Core
{
    public enum AdviceKind
    {
        None = 0,
        Knead = 1,           // ir a amasar o seguir amasando
        TakeDough = 2,       // recoger la masa amasada
        FermentDeposit = 3,  // llevar la masa a la fermentadora
        FermentWait = 4,
        FermentTake = 5,
        Shape = 6,           // moldear en la bandeja
        ShapeTake = 7,       // recoger la bandeja moldeada
        OvenDeposit = 8,
        OvenWait = 9,
        OvenTake = 10,
        StockVitrina = 11,   // llevar los panes a la vitrina
        TakeOrder = 12,      // armar el pedido en la vitrina
        Deliver = 13,        // entregar en el mostrador
        ReturnOrder = 14,    // el cliente se fue: devolver los panes
        Wash = 15,
        Trash = 16,
        PickSpoiled = 17,    // sacar lo que se echó a perder
        Phone = 18,
        CloseRegister = 19,
        WaitCustomers = 20
    }

    public struct Advice
    {
        public AdviceKind kind;
        /// <summary>Índice de la estación a la que conviene ir, o -1.</summary>
        public int station;
        /// <summary>No hay nada que hacer salvo esperar ahí.</summary>
        public bool waiting;

        public static Advice To(AdviceKind kind, int station)
        {
            return new Advice { kind = kind, station = station, waiting = false };
        }

        public static Advice Wait(AdviceKind kind, int station)
        {
            return new Advice { kind = kind, station = station, waiting = true };
        }
    }

    /// <summary>
    /// Decide el siguiente paso razonable a partir del estado. Lo usan la flecha del tutorial
    /// (día 1) y el bot de las pruebas y del simulador de balance, así los dos enseñan lo mismo.
    /// No hace trampa: solo mira lo que un jugador ve en pantalla y cuántos clientes faltan.
    /// </summary>
    public static class Advisor
    {
        public static Advice Next(GameSim sim)
        {
            if (sim == null || sim.IsPaused) return Advice.To(AdviceKind.None, -1);

            Item carried = sim.Player.carried;
            if (sim.Phase == Phase.Cleanup) return CleanupAdvice(sim, carried);
            return carried != null ? CarryingAdvice(sim, carried) : EmptyHandsAdvice(sim);
        }

        // ------------------------------------------------------------------

        static Advice CleanupAdvice(GameSim sim, Item carried)
        {
            int trash = sim.FindStation(StationType.Trash);
            int sink = sim.FindStation(StationType.Sink);
            int counter = sim.FindStation(StationType.Counter);

            // Lo que quede en las manos ya no sirve; la bandeja pasa a sucia y se puede fregar.
            if (carried != null && trash >= 0) return Advice.To(AdviceKind.Trash, trash);

            if (carried == null)
            {
                // Bandejas olvidadas: sacarlas para dejarlas limpias.
                StationState oven = Station(sim, StationType.Oven);
                if (oven != null && HasPickup(oven)) return Advice.To(AdviceKind.OvenTake, oven.index);
                for (int i = 0; i < sim.Stations.Count; i++)
                {
                    StationState st = sim.Stations[i];
                    if (st.type == StationType.Shaping && st.slots[0].ring == RingState.Ready)
                        return Advice.To(AdviceKind.ShapeTake, st.index);
                }
            }

            if (sim.TraysDirty > 0 && !sim.AutoWash && sink >= 0) return Advice.To(AdviceKind.Wash, sink);
            return Advice.To(AdviceKind.CloseRegister, counter);
        }

        static Advice CarryingAdvice(GameSim sim, Item carried)
        {
            int trash = sim.FindStation(StationType.Trash);
            int sink = sim.FindStation(StationType.Sink);
            StationState fermenter = Station(sim, StationType.Fermenter);
            StationState oven = Station(sim, StationType.Oven);

            switch (carried.kind)
            {
                case ItemKind.SpoiledDough:
                case ItemKind.BurntTray:
                    return Advice.To(AdviceKind.Trash, trash);

                case ItemKind.Dough:
                    if (fermenter == null) return Advice.To(AdviceKind.Trash, trash);
                    if (fermenter.FirstSlot(RingState.Hidden) != null)
                        return Advice.To(AdviceKind.FermentDeposit, fermenter.index);
                    // Intercambio: deja la masa nueva y sale con la fermentada, si luego hay dónde moldearla.
                    if (HasPickup(fermenter) && (sim.TraysClean > 0 || sim.TraysDirty > 0))
                        return Advice.To(AdviceKind.FermentDeposit, fermenter.index);
                    return Advice.Wait(AdviceKind.FermentWait, fermenter.index);

                case ItemKind.FermentedDough:
                {
                    // Si la receta que más falta no tiene relleno, se pide por teléfono
                    // (el teléfono funciona con las manos llenas).
                    int phone = sim.FindStation(StationType.Phone);
                    RecipeDef wanted = MostNeededRecipe(sim, false);
                    if (phone >= 0 && wanted != null && !string.IsNullOrEmpty(wanted.fillingId)
                        && sim.GetStock(wanted.fillingId) <= 0 && sim.UnmetWaitingDemand(wanted.id) > 0)
                    {
                        IngredientDef urgent = sim.NextUrgentIngredient();
                        if (urgent != null && urgent.id == wanted.fillingId
                            && sim.Coins - sim.UrgentPrice(urgent) >= -sim.Config.rules.debtLimit)
                            return Advice.To(AdviceKind.Phone, phone);
                    }

                    if (sim.TraysClean > 0)
                    {
                        RecipeDef recipe = RecipeToShape(sim);
                        int station = recipe != null ? sim.Layout.FindStation(StationType.Shaping, sim.ShapingSlotOf(recipe.id)) : -1;
                        if (station >= 0) return Advice.To(AdviceKind.Shape, station);
                        return Advice.To(AdviceKind.Trash, trash);
                    }
                    if (sim.TraysDirty > 0)
                    {
                        if (!sim.AutoWash) return Advice.To(AdviceKind.Wash, sink);
                        return Advice.Wait(AdviceKind.Wash, sink);   // el robot ya está en eso
                    }
                    // Todas las bandejas están en uso y con las manos llenas no se pueden liberar.
                    return Advice.To(AdviceKind.Trash, trash);
                }

                case ItemKind.RawTray:
                    if (oven == null) return Advice.To(AdviceKind.Trash, trash);
                    if (oven.FirstSlot(RingState.Hidden) != null || HasPickup(oven))
                        return Advice.To(AdviceKind.OvenDeposit, oven.index);
                    return Advice.Wait(AdviceKind.OvenWait, oven.index);

                case ItemKind.BakedTray:
                    if (sim.VitrinaCanTake(carried.recipeId))
                        return Advice.To(AdviceKind.StockVitrina, sim.FindStation(StationType.Vitrina));
                    return Advice.To(AdviceKind.Trash, trash);   // vitrina llena de lo mismo y manos ocupadas

                case ItemKind.Order:
                    if (sim.FindOrderTarget(carried) != null)
                        return Advice.To(AdviceKind.Deliver, sim.FindStation(StationType.Counter));
                    return Advice.To(AdviceKind.ReturnOrder, sim.FindStation(StationType.Vitrina));
            }

            return Advice.To(AdviceKind.None, -1);
        }

        static Advice EmptyHandsAdvice(GameSim sim)
        {
            Rules r = sim.Config.rules;
            int sink = sim.FindStation(StationType.Sink);
            int phone = sim.FindStation(StationType.Phone);
            int vitrina = sim.FindStation(StationType.Vitrina);
            StationState kneading = Station(sim, StationType.Kneading);
            StationState fermenter = Station(sim, StationType.Fermenter);
            StationState oven = Station(sim, StationType.Oven);
            SlotState kneadSlot = kneading != null ? kneading.slots[0] : null;
            bool canWash = sim.TraysDirty > 0 && !sim.AutoWash && sink >= 0;

            // 1. Anillo rojo: lo que está por perderse va primero.
            if (oven != null && oven.FirstSlot(RingState.Spoiling) != null)
                return Advice.To(AdviceKind.OvenTake, oven.index);
            if (fermenter != null && fermenter.FirstSlot(RingState.Spoiling) != null)
            {
                if (sim.TraysClean > 0) return Advice.To(AdviceKind.FermentTake, fermenter.index);
                if (canWash) return Advice.To(AdviceKind.Wash, sink);
            }

            // 2. Trabajo activo a medias: terminarlo (nunca dura más de 5 s).
            if (kneadSlot != null && kneadSlot.ring == RingState.Filling && !sim.PassiveKneading)
                return Advice.To(AdviceKind.Knead, kneading.index);
            for (int i = 0; i < sim.Stations.Count; i++)
            {
                StationState st = sim.Stations[i];
                if (st.type == StationType.Shaping && st.slots[0].ring == RingState.Filling)
                    return Advice.To(AdviceKind.Shape, st.index);
            }

            // 3. Bandeja moldeada esperando en la mesa.
            for (int i = 0; i < sim.Stations.Count; i++)
            {
                StationState st = sim.Stations[i];
                if (st.type == StationType.Shaping && st.slots[0].ring == RingState.Ready)
                    return Advice.To(AdviceKind.ShapeTake, st.index);
            }

            // 4. Horno en verde.
            if (oven != null)
            {
                SlotState baked = oven.FirstSlot(RingState.Ready);
                if (baked != null && (baked.content == null || sim.VitrinaCanTake(baked.content.recipeId)))
                    return Advice.To(AdviceKind.OvenTake, oven.index);
            }

            // 5. Atender al cliente cuyo pedido ya está en la vitrina.
            if (sim.BestServable() != null && vitrina >= 0)
                return Advice.To(AdviceKind.TakeOrder, vitrina);

            // 6. Fermentadora en verde (solo si hay bandeja donde moldear).
            if (fermenter != null && fermenter.FirstSlot(RingState.Ready) != null)
            {
                if (sim.TraysClean > 0) return Advice.To(AdviceKind.FermentTake, fermenter.index);
                if (canWash) return Advice.To(AdviceKind.Wash, sink);
            }

            // 7. Masa amasada esperando.
            if (kneadSlot != null && kneadSlot.ring == RingState.Ready
                && fermenter != null && fermenter.FirstSlot(RingState.Hidden) != null)
                return Advice.To(AdviceKind.TakeDough, kneading.index);

            // 8. Producto perdido que estorba.
            if (fermenter != null && fermenter.FirstSlot(RingState.Spoiled) != null)
                return Advice.To(AdviceKind.PickSpoiled, fermenter.index);
            if (oven != null && oven.FirstSlot(RingState.Spoiled) != null)
                return Advice.To(AdviceKind.PickSpoiled, oven.index);

            // 9. Hace falta más pan.
            bool affordable = false;
            IngredientDef urgent = sim.NextUrgentIngredient();
            if (urgent != null) affordable = sim.Coins - sim.UrgentPrice(urgent) >= -r.debtLimit;

            if (kneadSlot != null && kneadSlot.ring == RingState.Hidden && ShouldStartDough(sim))
            {
                if (sim.GetStock(r.doughIngredientId) > 0) return Advice.To(AdviceKind.Knead, kneading.index);
                if (phone >= 0 && affordable) return Advice.To(AdviceKind.Phone, phone);
            }
            else if (urgent != null && urgent.id != r.doughIngredientId && phone >= 0 && affordable
                     && FillingNeededNow(sim, urgent.id))
            {
                return Advice.To(AdviceKind.Phone, phone);
            }

            // 10. Fregar en los ratos libres.
            if (canWash) return Advice.To(AdviceKind.Wash, sink);

            // 11. Esperar junto a lo que esté en marcha.
            if (oven != null && oven.FirstSlot(RingState.Filling) != null)
                return Advice.Wait(AdviceKind.OvenWait, oven.index);
            if (fermenter != null && fermenter.FirstSlot(RingState.Filling) != null)
                return Advice.Wait(AdviceKind.FermentWait, fermenter.index);
            if (kneadSlot != null && kneadSlot.ring == RingState.Filling)
                return Advice.Wait(AdviceKind.Knead, kneading.index);

            return Advice.Wait(AdviceKind.WaitCustomers, -1);
        }

        // ------------------------------------------------------------------
        // Estimación de demanda (lo que un jugador atento calcula a ojo)
        // ------------------------------------------------------------------

        /// <summary>Panes por pedido que se esperan hoy.</summary>
        public static float ExpectedOrderSize(GameConfig config, DayDef day)
        {
            int max = day != null ? Math.Max(1, day.maxOrderSize) : 1;
            float p = config.rules.extraItemChance;
            float expected = 0f;
            float term = 1f;
            for (int k = 0; k < max; k++)
            {
                expected += term;
                term *= p;
            }
            return expected;
        }

        /// <summary>Panes que faltan por receta: lo que piden los de la fila más lo que se espera de los que faltan, menos lo que ya hay o viene en camino.</summary>
        public static Dictionary<string, float> Deficits(GameSim sim)
        {
            var deficit = new Dictionary<string, float>();
            List<RecipeDef> recipes = sim.UnlockedToday;
            if (recipes.Count == 0) return deficit;

            float totalWeight = 0f;
            for (int i = 0; i < recipes.Count; i++) totalWeight += sim.RecipeWeightToday(recipes[i]);
            float future = sim.PendingCount * ExpectedOrderSize(sim.Config, sim.DayDef);

            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                float demand = sim.WaitingDemand(recipe.id) + future * sim.RecipeWeightToday(recipe) / totalWeight;
                float supply = sim.VitrinaCount(recipe.id) + sim.BreadsInProcess(recipe.id);
                deficit[recipe.id] = demand - supply;
            }
            return deficit;
        }

        /// <summary>Conviene empezar otra masa: falta pan y la fermentadora la podrá recibir.</summary>
        public static bool ShouldStartDough(GameSim sim)
        {
            int upstream = sim.DoughsUpstream();
            if (upstream >= sim.FermenterSlots) return false;

            float missing = 0f;
            foreach (KeyValuePair<string, float> kv in Deficits(sim))
                if (kv.Value > 0f) missing += kv.Value;

            missing -= upstream * sim.Config.rules.breadsPerDough;
            return missing >= 1f;
        }

        /// <summary>Receta que más falta entre las que se pueden moldear con lo que hay.</summary>
        public static RecipeDef RecipeToShape(GameSim sim)
        {
            return MostNeededRecipe(sim, true);
        }

        /// <summary>Receta que más falta; con requireFilling solo cuentan las que tienen su relleno en la despensa.</summary>
        public static RecipeDef MostNeededRecipe(GameSim sim, bool requireFilling)
        {
            List<RecipeDef> recipes = sim.UnlockedToday;
            Dictionary<string, float> deficits = Deficits(sim);

            RecipeDef best = null;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (requireFilling && !string.IsNullOrEmpty(recipe.fillingId) && sim.GetStock(recipe.fillingId) <= 0) continue;
                if (sim.Layout.FindStation(StationType.Shaping, sim.ShapingSlotOf(recipe.id)) < 0) continue;

                float deficit;
                deficits.TryGetValue(recipe.id, out deficit);
                // Lo que piden ahora mismo pesa más que lo que se espera.
                float score = sim.UnmetWaitingDemand(recipe.id) * 10f + deficit;
                if (score > bestScore)
                {
                    best = recipe;
                    bestScore = score;
                }
            }
            return best;
        }

        /// <summary>Un cliente en fila pide una receta con ese relleno y no hay pan ni bandeja en camino.</summary>
        static bool FillingNeededNow(GameSim sim, string fillingId)
        {
            List<RecipeDef> recipes = sim.UnlockedToday;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (recipe.fillingId != fillingId) continue;
                if (sim.UnmetWaitingDemand(recipe.id) > 0 && sim.BreadsInProcess(recipe.id) == 0) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------

        static StationState Station(GameSim sim, StationType type)
        {
            int index = sim.FindStation(type);
            return index >= 0 ? sim.Stations[index] : null;
        }

        static bool HasPickup(StationState st)
        {
            for (int i = 0; i < st.slots.Count; i++)
            {
                RingState ring = st.slots[i].ring;
                if (ring == RingState.Ready || ring == RingState.Spoiling || ring == RingState.Spoiled) return true;
            }
            return false;
        }
    }
}
