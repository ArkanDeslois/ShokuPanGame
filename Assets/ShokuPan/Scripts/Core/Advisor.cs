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
        Shape = 6,           // moldear en la mesa de la familia que convenga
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
        WaitCustomers = 20,
        KneadMatcha = 21,    // amasar en el puesto de masa especial
        GriddleStart = 22,   // poner a cocinar el relleno en la plancha
        GriddleWait = 23,
        GriddleTake = 24,    // sacar el relleno de la plancha
        DepositFilling = 25  // dejar el relleno cocido en su mesa de moldeado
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
    /// (día 1 y primer uso de cada estación nueva) y el bot de las pruebas y del simulador de balance,
    /// así los dos enseñan lo mismo. No hace trampa: solo mira lo que un jugador ve en pantalla y
    /// cuántos clientes faltan.
    /// </summary>
    public static class Advisor
    {
        /// <summary>Lugar mínimo en la vitrina (contando lo que viene) para hornear por adelantado.</summary>
        public static int SpeculationRoom = 0;
        /// <summary>Panes esperados que deben faltar para hornear por adelantado.</summary>
        public static float SpeculationMissing = 3f;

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
                    if (st.type == StationType.Shaping && st.unlocked && st.slots[0].ring == RingState.Ready)
                        return Advice.To(AdviceKind.ShapeTake, st.index);
                }
            }

            if (sim.TraysDirty > 0 && !sim.AutoWash && sink >= 0) return Advice.To(AdviceKind.Wash, sink);
            return Advice.To(AdviceKind.CloseRegister, counter);
        }

        static Advice CarryingAdvice(GameSim sim, Item carried)
        {
            int trash = sim.FindStation(StationType.Trash);
            StationState fermenter = Station(sim, StationType.Fermenter);
            StationState oven = Station(sim, StationType.Oven);

            switch (carried.kind)
            {
                case ItemKind.SpoiledDough:
                case ItemKind.BurntTray:
                case ItemKind.BurntFilling:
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
                    return RouteFermentedDough(sim, carried);

                case ItemKind.CookedFilling:
                {
                    int board = DepositBoard(sim, carried.recipeId);
                    if (board >= 0) return Advice.To(AdviceKind.DepositFilling, board);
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

        static Advice RouteFermentedDough(GameSim sim, Item carried)
        {
            Rules r = sim.Config.rules;
            int trash = sim.FindStation(StationType.Trash);
            int sink = sim.FindStation(StationType.Sink);
            int phone = sim.FindStation(StationType.Phone);
            string dough = carried.doughId ?? "";

            // Si la receta que más falta no tiene su relleno en la despensa, se pide por teléfono
            // (el teléfono funciona con las manos llenas).
            if (dough.Length == 0 && phone >= 0)
            {
                RecipeDef wanted = MostNeededStockRecipe(sim);
                if (wanted != null && !string.IsNullOrEmpty(wanted.fillingId) && sim.GetStock(wanted.fillingId) <= 0
                    && sim.UncoveredDemand(wanted.id) > 0)
                {
                    IngredientDef urgent = sim.NextUrgentIngredient();
                    if (urgent != null && urgent.id == wanted.fillingId && sim.Coins - sim.UrgentPrice(urgent) >= -r.debtLimit)
                        return Advice.To(AdviceKind.Phone, phone);
                }
            }

            if (sim.TraysClean > 0)
            {
                int board = BestBoardFor(sim, dough);
                return board >= 0 ? Advice.To(AdviceKind.Shape, board) : Advice.To(AdviceKind.Trash, trash);
            }
            if (sim.TraysDirty > 0)
            {
                if (!sim.AutoWash) return Advice.To(AdviceKind.Wash, sink);
                return Advice.Wait(AdviceKind.Wash, sink);   // el robot ya está en eso
            }
            // Todas las bandejas están en uso y con las manos llenas no se pueden liberar.
            return Advice.To(AdviceKind.Trash, trash);
        }

        static Advice EmptyHandsAdvice(GameSim sim)
        {
            Rules r = sim.Config.rules;
            int sink = sim.FindStation(StationType.Sink);
            int phone = sim.FindStation(StationType.Phone);
            int vitrina = sim.FindStation(StationType.Vitrina);
            StationState fermenter = Station(sim, StationType.Fermenter);
            StationState oven = Station(sim, StationType.Oven);
            StationState griddle = Station(sim, StationType.Griddle);
            if (griddle != null && !griddle.unlocked) griddle = null;
            bool canWash = sim.TraysDirty > 0 && !sim.AutoWash && sink >= 0;

            // 1. Anillo rojo: lo que está por perderse va primero.
            if (oven != null && oven.FirstSlot(RingState.Spoiling) != null)
                return Advice.To(AdviceKind.OvenTake, oven.index);
            if (griddle != null && griddle.FirstSlot(RingState.Spoiling) != null)
                return Advice.To(AdviceKind.GriddleTake, griddle.index);
            if (fermenter != null && fermenter.FirstSlot(RingState.Spoiling) != null)
            {
                if (sim.TraysClean > 0) return Advice.To(AdviceKind.FermentTake, fermenter.index);
                if (canWash) return Advice.To(AdviceKind.Wash, sink);
            }

            // 2. Trabajo activo a medias: terminarlo (nunca dura más de 5 s).
            for (int i = 0; i < sim.Stations.Count; i++)
            {
                StationState st = sim.Stations[i];
                if (!st.unlocked || st.slots[0].ring != RingState.Filling) continue;
                if (st.type == StationType.Kneading && !sim.PassiveKneading)
                    return Advice.To(st.place.index > 0 ? AdviceKind.KneadMatcha : AdviceKind.Knead, st.index);
                if (st.type == StationType.Shaping)
                    return Advice.To(AdviceKind.Shape, st.index);
            }

            // 3. Bandeja moldeada esperando en la mesa.
            for (int i = 0; i < sim.Stations.Count; i++)
            {
                StationState st = sim.Stations[i];
                if (st.type == StationType.Shaping && st.unlocked && st.slots[0].ring == RingState.Ready)
                    return Advice.To(AdviceKind.ShapeTake, st.index);
            }

            // 4. Horno en verde.
            if (oven != null)
            {
                SlotState baked = oven.FirstSlot(RingState.Ready);
                if (baked != null && (baked.content == null || sim.VitrinaCanTake(baked.content.recipeId)))
                    return Advice.To(AdviceKind.OvenTake, oven.index);
            }

            // 5. Relleno listo en la plancha, si su mesa tiene lugar.
            if (griddle != null)
            {
                SlotState cooked = griddle.FirstSlot(RingState.Ready);
                if (cooked != null && cooked.content != null && DepositBoard(sim, cooked.content.recipeId) >= 0)
                    return Advice.To(AdviceKind.GriddleTake, griddle.index);
            }

            // 6. Atender al cliente cuyo pedido ya está en la vitrina.
            if (sim.BestServable() != null && vitrina >= 0)
                return Advice.To(AdviceKind.TakeOrder, vitrina);

            // 7. Fermentadora en verde (solo si hay bandeja donde moldear).
            if (fermenter != null && fermenter.FirstSlot(RingState.Ready) != null)
            {
                if (sim.TraysClean > 0) return Advice.To(AdviceKind.FermentTake, fermenter.index);
                if (canWash) return Advice.To(AdviceKind.Wash, sink);
            }

            // 8. Masa amasada esperando.
            if (fermenter != null && fermenter.FirstSlot(RingState.Hidden) != null)
            {
                for (int i = 0; i < sim.Stations.Count; i++)
                {
                    StationState st = sim.Stations[i];
                    if (st.type == StationType.Kneading && st.unlocked && st.slots[0].ring == RingState.Ready)
                        return Advice.To(AdviceKind.TakeDough, st.index);
                }
            }

            // 9. Producto perdido que estorba.
            if (fermenter != null && fermenter.FirstSlot(RingState.Spoiled) != null)
                return Advice.To(AdviceKind.PickSpoiled, fermenter.index);
            if (oven != null && oven.FirstSlot(RingState.Spoiled) != null)
                return Advice.To(AdviceKind.PickSpoiled, oven.index);
            if (griddle != null && griddle.FirstSlot(RingState.Spoiled) != null)
                return Advice.To(AdviceKind.PickSpoiled, griddle.index);

            // 10. Poner a cocinar el relleno de la plancha antes de que lo pidan.
            if (griddle != null && griddle.FirstSlot(RingState.Hidden) != null && ShouldStartGriddle(sim))
                return Advice.To(AdviceKind.GriddleStart, griddle.index);

            // 11. Hace falta más pan.
            IngredientDef urgent = sim.NextUrgentIngredient();
            bool affordable = urgent != null && sim.Coins - sim.UrgentPrice(urgent) >= -r.debtLimit;
            StationState puesto = ChooseKneadPuesto(sim);

            if (puesto != null && ShouldStartDough(sim))
            {
                DoughDef special = sim.Config.GetDough(sim.KneadDough(puesto.place.index));
                bool hasMasa = sim.GetStock(r.doughIngredientId) > 0;
                bool hasSpecial = special == null || sim.GetStock(special.ingredientId) > 0;
                if (hasMasa && hasSpecial)
                    return Advice.To(special != null ? AdviceKind.KneadMatcha : AdviceKind.Knead, puesto.index);
                if (phone >= 0 && affordable) return Advice.To(AdviceKind.Phone, phone);
            }
            else if (urgent != null && urgent.id != r.doughIngredientId && phone >= 0 && affordable
                     && IngredientNeededNow(sim, urgent.id))
            {
                return Advice.To(AdviceKind.Phone, phone);
            }

            // 12. Fregar en los ratos libres.
            if (canWash) return Advice.To(AdviceKind.Wash, sink);

            // 13. Esperar junto a lo que esté en marcha.
            if (oven != null && oven.FirstSlot(RingState.Filling) != null)
                return Advice.Wait(AdviceKind.OvenWait, oven.index);
            if (griddle != null && griddle.FirstSlot(RingState.Filling) != null)
                return Advice.Wait(AdviceKind.GriddleWait, griddle.index);
            if (fermenter != null && fermenter.FirstSlot(RingState.Filling) != null)
                return Advice.Wait(AdviceKind.FermentWait, fermenter.index);
            for (int i = 0; i < sim.Stations.Count; i++)
            {
                StationState st = sim.Stations[i];
                if (st.type == StationType.Kneading && st.unlocked && st.slots[0].ring == RingState.Filling)
                    return Advice.Wait(AdviceKind.Knead, st.index);
            }

            return Advice.Wait(AdviceKind.WaitCustomers, -1);
        }

        // ------------------------------------------------------------------
        // Decisiones (lo que un jugador atento calcula a ojo)
        // ------------------------------------------------------------------

        /// <summary>Panes por pedido que se esperan hoy.</summary>
        public static float ExpectedOrderSize(GameConfig config, DayDef day)
        {
            return GameSim.ExpectedOrderSize(config, day);
        }

        /// <summary>
        /// Conviene empezar otra masa. Primero lo que piden los clientes en fila; por adelantado solo si
        /// en la vitrina cabe una bandeja entera, porque con muchas recetas y masas de 6 panes hornear
        /// de más llena la vitrina y obliga a tirar pan para hacer lugar.
        /// </summary>
        public static bool ShouldStartDough(GameSim sim)
        {
            int upstream = sim.DoughsUpstream();
            if (upstream >= sim.FermenterSlots) return false;
            int perDough = sim.BreadsPerDough;

            if (sim.UncoveredDemandTotal() - upstream * perDough >= 1) return true;
            if (sim.VitrinaRoomAfterPipeline() < SpeculationRoom) return false;

            float missing = 0f;
            List<RecipeDef> recipes = sim.UnlockedToday;
            for (int i = 0; i < recipes.Count; i++)
            {
                float deficit = sim.Deficit(recipes[i]);
                if (deficit > 0f) missing += deficit;
            }

            missing -= upstream * perDough;
            // Con masas de un pan (tutorial de la abuela) basta con que falte uno.
            return missing >= Math.Min(SpeculationMissing, perDough);
        }

        /// <summary>
        /// Qué puesto de amasado conviene: el de la masa especial si su receta es la que más falta;
        /// si no, el normal. Null si los dos están ocupados.
        /// </summary>
        public static StationState ChooseKneadPuesto(GameSim sim)
        {
            int perDough = sim.BreadsPerDough;
            StationState plain = null;
            StationState special = null;
            for (int i = 0; i < sim.Stations.Count; i++)
            {
                StationState st = sim.Stations[i];
                if (st.type != StationType.Kneading || !st.unlocked || st.slots[0].ring != RingState.Hidden) continue;
                if (st.place.index == 0) plain = st;
                else if (special == null) special = st;
            }

            if (special != null)
            {
                string dough = sim.KneadDough(special.place.index) ?? "";
                float needSpecial = MaxNeed(sim, dough) - sim.DoughsUpstream(dough) * perDough;
                float needPlain = MaxNeed(sim, "") - sim.DoughsUpstream("") * perDough;
                // La masa especial solo sirve para su receta: se hace cuando esa receta es la que más falta.
                if (needSpecial >= 1f && needSpecial > needPlain) return special;
            }
            return plain;
        }

        /// <summary>Lo que más falta entre las recetas que se hacen con esa masa.</summary>
        static float MaxNeed(GameSim sim, string dough)
        {
            float best = float.NegativeInfinity;
            List<RecipeDef> recipes = sim.UnlockedToday;
            for (int i = 0; i < recipes.Count; i++)
                if ((recipes[i].doughId ?? "") == dough) best = Math.Max(best, sim.RecipeNeed(recipes[i]));
            return best;
        }

        /// <summary>Mesa de moldeado donde rinde más esa masa: la que haría la receta que más falta.</summary>
        public static int BestBoardFor(GameSim sim, string dough)
        {
            int best = -1;
            float bestNeed = float.NegativeInfinity;
            for (int i = 0; i < sim.Stations.Count; i++)
            {
                StationState st = sim.Stations[i];
                if (st.type != StationType.Shaping || !st.unlocked || st.slots[0].ring == RingState.Filling) continue;

                BlockReason reason;
                RecipeDef recipe = sim.PreviewShaping(i, dough, out reason);
                if (recipe == null) continue;

                float need = sim.RecipeNeed(recipe);
                if (recipe.griddleFilling) need += 2f;   // aprovechar el relleno que ya espera en la mesa
                if (best < 0 || need > bestNeed)
                {
                    best = i;
                    bestNeed = need;
                }
            }
            return best;
        }

        /// <summary>
        /// Conviene encender la plancha: un relleno a la vez, cuando un cliente en fila lo necesita, o
        /// por adelantado si su receta va a hacer falta y en la vitrina cabe la bandeja que saldrá.
        /// </summary>
        public static bool ShouldStartGriddle(GameSim sim)
        {
            if (sim.FillingsInFlight() > 0) return false;
            RecipeDef next = sim.NextGriddleRecipe();
            if (next == null) return false;
            if (sim.UncoveredDemand(next.id) > 0) return true;
            return sim.VitrinaRoomAfterPipeline() >= SpeculationRoom && sim.Deficit(next) >= 1f;
        }

        /// <summary>Mesa donde se deja el relleno cocido de esa receta, si tiene lugar; -1 si no.</summary>
        static int DepositBoard(GameSim sim, string recipeId)
        {
            RecipeDef recipe = sim.Config.GetRecipe(recipeId);
            if (recipe == null) return -1;
            int board = sim.BoardOf(recipe.family);
            if (board < 0 || !sim.IsStationUnlocked(board)) return -1;
            return sim.Stations[board].deposits.Count < sim.Config.rules.maxBoardDeposits ? board : -1;
        }

        /// <summary>Receta más necesaria entre las que gastan relleno de la despensa al moldear (sin mirar si hay).</summary>
        static RecipeDef MostNeededStockRecipe(GameSim sim)
        {
            RecipeDef best = null;
            float bestNeed = float.NegativeInfinity;
            List<RecipeDef> recipes = sim.UnlockedToday;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (recipe.griddleFilling || !string.IsNullOrEmpty(recipe.doughId)) continue;
                float need = sim.RecipeNeed(recipe);
                if (best == null || need > bestNeed)
                {
                    best = recipe;
                    bestNeed = need;
                }
            }
            return best;
        }

        /// <summary>Un cliente en fila pide una receta que gasta ese ingrediente y no hay pan ni relleno en camino.</summary>
        static bool IngredientNeededNow(GameSim sim, string ingredientId)
        {
            List<RecipeDef> recipes = sim.UnlockedToday;
            var needs = new List<IngredientDef>();
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                needs.Clear();
                sim.Config.IngredientsOf(recipe, needs);
                bool uses = false;
                for (int k = 0; k < needs.Count; k++)
                    if (needs[k].id == ingredientId) uses = true;
                if (!uses || sim.UncoveredDemand(recipe.id) <= 0) continue;
                if (recipe.griddleFilling && sim.FillingsInFlight(recipe.id) > 0) continue;
                return true;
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
