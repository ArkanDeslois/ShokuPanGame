using System;
using System.Collections.Generic;

namespace ShokuPan.Core
{
    // Cuánto falta de cada receta y qué conviene hacer. Lo usan las mesas de moldeado por familia,
    // la plancha, el teléfono y el consejero (flecha del tutorial y bot).
    public sealed partial class GameSim
    {
        /// <summary>Panes por pedido que se esperan en un día.</summary>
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

        /// <summary>Panes de la receta que piden los clientes en fila (sin contar el pedido que ya va en la mano).</summary>
        public int WaitingDemand(string recipeId)
        {
            int wanted = 0;
            for (int i = 0; i < Queue.Count; i++)
            {
                List<string> order = Queue[i].order;
                for (int k = 0; k < order.Count; k++)
                    if (order[k] == recipeId) wanted++;
            }

            Item carried = Player.carried;
            if (carried != null && carried.kind == ItemKind.Order)
            {
                for (int k = 0; k < carried.orderItems.Count; k++)
                    if (carried.orderItems[k] == recipeId) wanted--;
            }
            return Math.Max(0, wanted);
        }

        /// <summary>Panes de la receta que piden los clientes en fila y que ni la vitrina ni el pedido en mano cubren.</summary>
        public int UnmetWaitingDemand(string recipeId)
        {
            return Math.Max(0, WaitingDemand(recipeId) - VitrinaCount(recipeId));
        }

        /// <summary>Lo que piden los de la fila y todavía no está ni en la vitrina ni en camino.</summary>
        public int UncoveredDemand(string recipeId)
        {
            return Math.Max(0, WaitingDemand(recipeId) - VitrinaCount(recipeId) - BreadsInProcess(recipeId));
        }

        /// <summary>Panes de la receta ya moldeados que aún no llegan a la vitrina (en estaciones o en la mano).</summary>
        public int BreadsInProcess(string recipeId)
        {
            int count = 0;
            for (int i = 0; i < Stations.Count; i++)
            {
                List<SlotState> slots = Stations[i].slots;
                for (int s = 0; s < slots.Count; s++)
                {
                    Item item = slots[s].content;
                    if (item != null && item.IsTray && !item.IsSpoiled) count += item.BreadsOf(recipeId);
                }
            }
            Item carried = Player.carried;
            if (carried != null && carried.IsTray && !carried.IsSpoiled) count += carried.BreadsOf(recipeId);
            return count;
        }

        /// <summary>Panes de todas las recetas ya moldeados que aún no llegan a la vitrina.</summary>
        public int BreadsInProcessTotal()
        {
            int count = 0;
            for (int i = 0; i < Stations.Count; i++)
            {
                List<SlotState> slots = Stations[i].slots;
                for (int s = 0; s < slots.Count; s++)
                {
                    Item item = slots[s].content;
                    if (item != null && item.IsTray && !item.IsSpoiled) count += item.count + item.sideCount;
                }
            }
            Item carried = Player.carried;
            if (carried != null && carried.IsTray && !carried.IsSpoiled) count += carried.count + carried.sideCount;
            return count;
        }

        /// <summary>Lugar que quedará en la vitrina cuando llegue todo lo que ya está en camino (masas incluidas).</summary>
        public int VitrinaRoomAfterPipeline()
        {
            int perDough = Math.Max(1, Config.rules.breadsPerDough);
            return VitrinaCapacity - VitrinaTotal - BreadsInProcessTotal() - DoughsUpstream() * perDough;
        }

        /// <summary>Panes que piden los clientes en fila y no están ni en la vitrina ni en camino, de todas las recetas.</summary>
        public int UncoveredDemandTotal()
        {
            int total = 0;
            for (int i = 0; i < unlockedRecipes.Count; i++) total += UncoveredDemand(unlockedRecipes[i].id);
            return total;
        }

        /// <summary>Masas que aún no tienen receta: amasándose, fermentando o en la mano.</summary>
        public int DoughsUpstream()
        {
            return DoughsUpstream(null);
        }

        /// <summary>Masas de un tipo ("" normal, "matcha"...) que aún no tienen receta; null cuenta todas.</summary>
        public int DoughsUpstream(string doughId)
        {
            int count = 0;
            for (int i = 0; i < Stations.Count; i++)
            {
                StationState st = Stations[i];
                if (st.type != StationType.Kneading && st.type != StationType.Fermenter) continue;
                for (int s = 0; s < st.slots.Count; s++)
                {
                    SlotState slot = st.slots[s];
                    if (slot.ring == RingState.Hidden || slot.ring == RingState.Spoiled) continue;
                    if (doughId != null && (slot.content == null || (slot.content.doughId ?? "") != doughId)) continue;
                    count++;
                }
            }
            Item carried = Player.carried;
            if (carried != null && (carried.kind == ItemKind.Dough || carried.kind == ItemKind.FermentedDough)
                && (doughId == null || (carried.doughId ?? "") == doughId))
                count++;
            return count;
        }

        /// <summary>Rellenos de la plancha en camino para esa receta: cocinándose o listos, en la mano o en su mesa.</summary>
        public int FillingsInFlight(string recipeId)
        {
            int count = 0;
            for (int i = 0; i < Stations.Count; i++)
            {
                StationState st = Stations[i];
                if (st.type == StationType.Griddle)
                {
                    for (int s = 0; s < st.slots.Count; s++)
                    {
                        Item item = st.slots[s].content;
                        if (item != null && item.kind == ItemKind.CookedFilling && item.recipeId == recipeId) count++;
                    }
                }
                for (int d = 0; d < st.deposits.Count; d++)
                    if (st.deposits[d].recipeId == recipeId) count++;
            }
            Item carried = Player.carried;
            if (carried != null && carried.kind == ItemKind.CookedFilling && carried.recipeId == recipeId) count++;
            return count;
        }

        /// <summary>Todos los rellenos de la plancha en camino, de cualquier receta.</summary>
        public int FillingsInFlight()
        {
            int count = 0;
            for (int i = 0; i < unlockedRecipes.Count; i++)
                if (unlockedRecipes[i].griddleFilling) count += FillingsInFlight(unlockedRecipes[i].id);
            return count;
        }

        float TotalWeightToday()
        {
            float total = 0f;
            for (int i = 0; i < unlockedRecipes.Count; i++) total += RecipeWeightToday(unlockedRecipes[i]);
            return total;
        }

        /// <summary>
        /// Panes que faltan de la receta: lo que pide la fila más lo que se espera de los clientes que
        /// faltan por llegar, menos lo que ya está en la vitrina o en camino. Puede ser negativo (sobra).
        /// </summary>
        public float Deficit(RecipeDef recipe)
        {
            float total = TotalWeightToday();
            float future = pending.Count * ExpectedOrderSize(Config, DayDef);
            float expected = total > 0f ? future * RecipeWeightToday(recipe) / total : 0f;
            float demand = WaitingDemand(recipe.id) + expected;
            float supply = VitrinaCount(recipe.id) + BreadsInProcess(recipe.id);
            return demand - supply;
        }

        /// <summary>Qué tanto conviene hacer la receta: lo que piden ahora pesa diez veces más que lo que se espera.</summary>
        public float RecipeNeed(RecipeDef recipe)
        {
            return UncoveredDemand(recipe.id) * 10f + Deficit(recipe);
        }

        // ------------------------------------------------------------------
        // Mesas de moldeado por familia
        // ------------------------------------------------------------------

        /// <summary>
        /// Receta que haría la mesa ahora con esa masa: la que más falta de su familia, entre las que
        /// se pueden hacer (con su relleno en la despensa o, las de la plancha, con su relleno en la mesa).
        /// Si no puede hacer ninguna, devuelve null y el motivo.
        /// </summary>
        public RecipeDef PreviewShaping(int stationIndex, string doughId, out BlockReason reason)
        {
            reason = BlockReason.RecipeLocked;
            if (stationIndex < 0 || stationIndex >= Stations.Count) return null;
            StationState st = Stations[stationIndex];
            if (st.type != StationType.Shaping || !st.unlocked) return null;
            FamilyDef family = BoardFamily(st.place.index);
            if (family == null) return null;

            string dough = doughId ?? "";
            RecipeDef best = null;
            float bestScore = float.NegativeInfinity;
            bool doughFits = false;
            bool griddleMissing = false;
            bool fillingMissing = false;

            for (int i = 0; i < unlockedRecipes.Count; i++)
            {
                RecipeDef recipe = unlockedRecipes[i];
                if (recipe.family != family.id || (recipe.doughId ?? "") != dough) continue;
                doughFits = true;

                float bonus = 0f;
                if (recipe.griddleFilling)
                {
                    if (!HasDeposit(st, recipe.id))
                    {
                        griddleMissing = true;
                        continue;
                    }
                    bonus = 1000f;   // el relleno que ya está en la mesa se usa primero
                }
                else if (!string.IsNullOrEmpty(recipe.fillingId) && Save.GetStock(recipe.fillingId) <= 0)
                {
                    fillingMissing = true;
                    continue;
                }

                float score = RecipeNeed(recipe) + bonus;
                if (best == null || score > bestScore + 0.0001f)
                {
                    best = recipe;
                    bestScore = score;
                }
            }

            if (best != null)
            {
                reason = BlockReason.None;
                return best;
            }

            if (!doughFits) reason = dough.Length > 0 ? BlockReason.WrongDough : BlockReason.WrongItem;
            else if (griddleMissing) reason = BlockReason.NeedGriddleFilling;
            else if (fillingMissing) reason = BlockReason.NoFilling;
            return null;
        }

        static bool HasDeposit(StationState st, string recipeId)
        {
            for (int i = 0; i < st.deposits.Count; i++)
                if (st.deposits[i].recipeId == recipeId) return true;
            return false;
        }

        // ------------------------------------------------------------------
        // Plancha
        // ------------------------------------------------------------------

        /// <summary>
        /// Lo que cocinaría la plancha ahora: el relleno de la receta que más falta, contando los que
        /// ya están en camino. Null si no hay relleno crudo en la despensa.
        /// </summary>
        public RecipeDef NextGriddleRecipe()
        {
            int perDough = Math.Max(1, Config.rules.breadsPerDough);
            RecipeDef best = null;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < unlockedRecipes.Count; i++)
            {
                RecipeDef recipe = unlockedRecipes[i];
                if (!recipe.griddleFilling || Save.GetStock(recipe.fillingId) <= 0) continue;

                int coming = FillingsInFlight(recipe.id) * perDough;
                float uncovered = Math.Max(0, UncoveredDemand(recipe.id) - coming);
                float score = uncovered * 10f + Deficit(recipe) - coming;
                if (best == null || score > bestScore + 0.0001f)
                {
                    best = recipe;
                    bestScore = score;
                }
            }
            return best;
        }

        // ------------------------------------------------------------------
        // ¿Se puede atender todavía?
        // ------------------------------------------------------------------

        /// <summary>
        /// ¿Todavía hay forma de completar el pedido? Cuenta el pan de la vitrina y el que viene en
        /// camino, y si no alcanza, que haya masa y relleno o crédito para pedirlos por teléfono.
        /// Un cliente que "espera sin límite" solo empieza a perder la paciencia cuando esto es falso;
        /// así el día nunca queda trabado esperando a alguien a quien ya no se puede atender.
        /// </summary>
        public bool CanStillServe(Customer c)
        {
            Item carried = Player.carried;
            if (carried != null && carried.kind == ItemKind.Order && FindOrderTarget(carried) == c) return true;

            Rules r = Config.rules;
            bool phone = Phase != Phase.Cleanup && Layout.FindStation(StationType.Phone) >= 0;
            int budget = Coins + r.debtLimit;
            int doughs = Save.GetStock(r.doughIngredientId) + DoughsUpstream();
            IngredientDef doughIngredient = Config.GetIngredient(r.doughIngredientId);

            for (int i = 0; i < c.order.Count; i++)
            {
                string id = c.order[i];
                bool counted = false;
                for (int k = 0; k < i; k++)
                    if (c.order[k] == id) { counted = true; break; }
                if (counted) continue;

                int wanted = 0;
                for (int k = 0; k < c.order.Count; k++)
                    if (c.order[k] == id) wanted++;
                if (wanted <= VitrinaCount(id) + BreadsInProcess(id)) continue;

                // Hace falta otra bandeja de esta receta: una masa y lo que lleve.
                RecipeDef recipe = Config.GetRecipe(id);
                if (recipe == null) return false;

                if (doughs > 0) doughs--;
                else if (phone && doughIngredient != null && budget >= UrgentPrice(doughIngredient)) budget -= UrgentPrice(doughIngredient);
                else return false;

                DoughDef special = Config.GetDough(recipe.doughId);
                if (special != null && DoughsUpstream(special.id) == 0 && !Available(special.ingredientId, phone, ref budget))
                    return false;

                if (string.IsNullOrEmpty(recipe.fillingId)) continue;
                if (recipe.griddleFilling && FillingsInFlight(recipe.id) > 0) continue;
                if (!Available(recipe.fillingId, phone, ref budget)) return false;
            }
            return true;
        }

        /// <summary>Hay del ingrediente en la despensa, o crédito para pedirlo por teléfono (y lo descuenta).</summary>
        bool Available(string ingredientId, bool phone, ref int budget)
        {
            if (Save.GetStock(ingredientId) > 0) return true;
            IngredientDef ing = Config.GetIngredient(ingredientId);
            if (!phone || ing == null || budget < UrgentPrice(ing)) return false;
            budget -= UrgentPrice(ing);
            return true;
        }

        // ------------------------------------------------------------------
        // Teléfono del proveedor
        // ------------------------------------------------------------------

        /// <summary>
        /// Lo que pediría el teléfono ahora, sin menús: primero lo que un cliente en fila necesita ya
        /// (un relleno o el matcha agotado); luego la masa si se acabó; luego cualquier otro agotado.
        /// Null si no falta nada.
        /// </summary>
        public IngredientDef NextUrgentIngredient()
        {
            Rules r = Config.rules;
            var needs = new List<IngredientDef>();
            IngredientDef needed = null;
            int neededDemand = 0;
            IngredientDef other = null;

            for (int i = 0; i < unlockedRecipes.Count; i++)
            {
                RecipeDef recipe = unlockedRecipes[i];
                needs.Clear();
                Config.IngredientsOf(recipe, needs);
                bool coming = BreadsInProcess(recipe.id) > 0 || (recipe.griddleFilling && FillingsInFlight(recipe.id) > 0);
                int demand = coming ? 0 : UnmetWaitingDemand(recipe.id);

                for (int k = 0; k < needs.Count; k++)
                {
                    IngredientDef ing = needs[k];
                    if (Save.GetStock(ing.id) > 0) continue;
                    if (other == null) other = ing;
                    if (demand > neededDemand)
                    {
                        needed = ing;
                        neededDemand = demand;
                    }
                }
            }

            if (needed != null) return needed;
            if (Save.GetStock(r.doughIngredientId) <= 0) return Config.GetIngredient(r.doughIngredientId);
            return other;
        }

        /// <summary>Precio de la compra urgente por teléfono.</summary>
        public int UrgentPrice(IngredientDef ingredient)
        {
            return ingredient.cost * Config.rules.urgentPriceMultiplier;
        }
    }
}
