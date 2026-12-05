using System;
using System.Collections.Generic;

namespace ShokuPan.Core
{
    // Estaciones: el verbo único del juego es pararse frente a una y esperar el anillo.
    public sealed partial class GameSim
    {
        // ------------------------------------------------------------------
        // Lo que avanza solo, esté o no el panadero
        // ------------------------------------------------------------------

        void UpdatePassiveStations(float dt)
        {
            Rules r = Config.rules;
            for (int i = 0; i < Stations.Count; i++)
            {
                StationState st = Stations[i];
                bool passive = IsPassive(st);

                // Robot lavaplatos: empieza la siguiente bandeja sin ayuda.
                if (st.type == StationType.Sink && AutoWash && st.slots[0].ring == RingState.Hidden && TraysDirty > 0)
                    st.slots[0].Start(st.def.seconds, null);

                for (int s = 0; s < st.slots.Count; s++)
                {
                    SlotState slot = st.slots[s];
                    switch (slot.ring)
                    {
                        case RingState.Filling:
                            if (passive) Advance(st, s, dt);
                            break;

                        case RingState.Ready:
                            if (!st.def.spoils) break;
                            slot.t += dt;
                            if (slot.t >= slot.duration)
                            {
                                slot.ring = RingState.Spoiling;
                                slot.t = 0f;
                                slot.duration = r.spoilSeconds;
                                Emit(GameEventType.RingSpoiling, i, s);
                            }
                            break;

                        case RingState.Spoiling:
                            slot.t += dt;
                            if (slot.t >= slot.duration)
                            {
                                slot.ring = RingState.Spoiled;
                                slot.t = 0f;
                                slot.duration = 0f;
                                if (slot.content != null)
                                    slot.content.kind = slot.content.IsTray ? ItemKind.BurntTray : ItemKind.SpoiledDough;
                                Stats.spoiled++;
                                Emit(GameEventType.ItemSpoiled, i, s);
                            }
                            break;
                    }
                }
            }
        }

        bool IsPassive(StationState st)
        {
            if (st.type == StationType.Kneading) return PassiveKneading;
            if (st.type == StationType.Sink) return AutoWash;
            return st.def.kind == StationKind.Passive;
        }

        void Advance(StationState st, int slotIndex, float dt)
        {
            SlotState slot = st.slots[slotIndex];
            slot.t += dt;
            if (slot.t < slot.duration) return;

            switch (st.type)
            {
                case StationType.Kneading:
                case StationType.Shaping:
                    // Estaciones activas: el producto espera en verde sin echarse a perder.
                    slot.ring = RingState.Ready;
                    slot.t = 0f;
                    slot.duration = 0f;
                    slot.hold = 0f;
                    Emit(GameEventType.RingReady, st.index, slotIndex);
                    break;

                case StationType.Fermenter:
                    if (slot.content != null) slot.content.kind = ItemKind.FermentedDough;
                    slot.ring = RingState.Ready;
                    slot.t = 0f;
                    slot.duration = ReadyWindow;
                    Emit(GameEventType.RingReady, st.index, slotIndex);
                    break;

                case StationType.Oven:
                case StationType.Griddle:
                    if (slot.content != null) slot.content.kind = ItemKind.BakedTray;
                    slot.ring = RingState.Ready;
                    slot.t = 0f;
                    slot.duration = ReadyWindow;
                    Emit(GameEventType.RingReady, st.index, slotIndex);
                    break;

                case StationType.Sink:
                    slot.Clear();
                    if (TraysDirty > 0)
                    {
                        TraysDirty--;
                        TraysClean++;
                    }
                    Emit(GameEventType.TrayWashed, st.index, slotIndex);
                    break;
            }
        }

        // ------------------------------------------------------------------
        // La estación frente al panadero
        // ------------------------------------------------------------------

        void UpdateInteraction(float dt)
        {
            for (int i = 0; i < Stations.Count; i++) Stations[i].playerWorking = false;

            PlayerState p = Player;
            p.block = BlockReason.None;
            if (p.station < 0 || p.station >= Stations.Count || p.moving) return;

            StationState st = Stations[p.station];
            Rules r = Config.rules;
            float dwell = st.type == StationType.Trash ? r.trashDwellSeconds : r.activationDwellSeconds;
            if (p.stillTime < dwell) return;

            switch (st.type)
            {
                case StationType.Kneading: p.block = InteractKneading(st, dt); break;
                case StationType.Fermenter: p.block = InteractPassive(st, ItemKind.Dough); break;
                case StationType.Shaping: p.block = InteractShaping(st, dt); break;
                case StationType.Oven: p.block = InteractPassive(st, ItemKind.RawTray); break;
                case StationType.Griddle: p.block = InteractPassive(st, ItemKind.RawTray); break;
                case StationType.Vitrina: p.block = InteractVitrina(st); break;
                case StationType.Sink: p.block = InteractSink(st, dt); break;
                case StationType.Counter: p.block = InteractCounter(st, dt); break;
                case StationType.Phone: p.block = InteractPhone(st, dt); break;
                case StationType.Trash: p.block = InteractTrash(st); break;
            }
        }

        BlockReason InteractKneading(StationState st, float dt)
        {
            SlotState slot = st.slots[0];
            Item carried = Player.carried;
            Rules r = Config.rules;

            switch (slot.ring)
            {
                case RingState.Ready:
                    if (carried != null) return carried.kind == ItemKind.Dough ? BlockReason.None : BlockReason.HandsFull;
                    slot.hold += dt;
                    if (slot.hold >= r.readyHoldSeconds)
                    {
                        Player.carried = slot.content ?? Item.Dough();
                        slot.Clear();
                        Emit(GameEventType.ItemPicked, st.index, 0);
                    }
                    return BlockReason.None;

                case RingState.Filling:
                    if (PassiveKneading) return BlockReason.None;   // la amasadora trabaja sola
                    if (carried != null) return BlockReason.HandsFull;
                    st.playerWorking = true;
                    Advance(st, 0, dt);
                    return BlockReason.None;

                default:
                    if (carried != null)
                    {
                        if (carried.kind == ItemKind.Dough) return BlockReason.None;   // acaba de recogerla aquí
                        if (!PassiveKneading) return BlockReason.HandsFull;
                    }
                    if (Save.GetStock(r.doughIngredientId) <= 0) return BlockReason.NoIngredients;
                    Save.AddStock(r.doughIngredientId, -1);
                    slot.Start(st.def.seconds, Item.Dough());
                    Emit(GameEventType.WorkStarted, st.index, 0);
                    return BlockReason.None;
            }
        }

        /// <summary>Fermentadora, horno y plancha: se deja el producto, avanza solo y se recoge en verde.</summary>
        BlockReason InteractPassive(StationState st, ItemKind inputKind)
        {
            Item carried = Player.carried;

            if (carried != null && carried.kind == inputKind && Accepts(st, carried))
            {
                SlotState free = st.FirstSlot(RingState.Hidden);
                if (free != null)
                {
                    free.Start(st.def.seconds, carried);
                    Player.carried = null;
                    Emit(GameEventType.ItemDeposited, st.index, st.slots.IndexOf(free));
                    return BlockReason.None;
                }

                // Sin lugar libre pero con algo listo: se intercambia en un solo gesto.
                SlotState done = BestPickup(st);
                if (done != null)
                {
                    int slotIndex = st.slots.IndexOf(done);
                    Item taken = done.content;
                    done.Start(st.def.seconds, carried);
                    Player.carried = taken;
                    Emit(GameEventType.ItemDeposited, st.index, slotIndex);
                    Emit(GameEventType.ItemPicked, st.index, slotIndex);
                    return BlockReason.None;
                }
                return BlockReason.StationBusy;
            }

            if (carried == null)
            {
                SlotState done = BestPickup(st);
                if (done == null) return BlockReason.None;
                int slotIndex = st.slots.IndexOf(done);
                Player.carried = done.content;
                done.Clear();
                Emit(GameEventType.ItemPicked, st.index, slotIndex);
                return BlockReason.None;
            }

            // Carga otra cosa: solo se avisa si hay algo esperando a que lo recojan.
            return BestPickup(st) != null ? BlockReason.HandsFull : BlockReason.None;
        }

        bool Accepts(StationState st, Item item)
        {
            if (item.kind != ItemKind.RawTray) return true;
            RecipeDef recipe = Config.GetRecipe(item.recipeId);
            StationType cook = recipe != null ? recipe.cookStation : StationType.Oven;
            return cook == st.type;
        }

        /// <summary>El producto más urgente de recoger: el que se pierde antes; si no hay, uno ya perdido.</summary>
        SlotState BestPickup(StationState st)
        {
            SlotState best = null;
            float bestTime = float.PositiveInfinity;
            float spoil = Config.rules.spoilSeconds;
            for (int i = 0; i < st.slots.Count; i++)
            {
                SlotState slot = st.slots[i];
                if (slot.ring != RingState.Ready && slot.ring != RingState.Spoiling) continue;
                float left = slot.TimeToSpoil(spoil);
                if (best == null || left < bestTime)
                {
                    best = slot;
                    bestTime = left;
                }
            }
            return best ?? st.FirstSlot(RingState.Spoiled);
        }

        BlockReason InteractShaping(StationState st, float dt)
        {
            RecipeDef recipe = ShapingRecipe(st.place.index);
            if (recipe == null) return BlockReason.RecipeLocked;

            SlotState slot = st.slots[0];
            Item carried = Player.carried;
            Rules r = Config.rules;

            switch (slot.ring)
            {
                case RingState.Ready:
                    if (carried != null) return carried.kind == ItemKind.RawTray ? BlockReason.None : BlockReason.HandsFull;
                    slot.hold += dt;
                    if (slot.hold >= r.readyHoldSeconds)
                    {
                        Player.carried = slot.content;
                        slot.Clear();
                        Emit(GameEventType.ItemPicked, st.index, 0);
                    }
                    return BlockReason.None;

                case RingState.Filling:
                    if (carried != null) return BlockReason.HandsFull;
                    st.playerWorking = true;
                    Advance(st, 0, dt);
                    return BlockReason.None;

                default:
                    if (carried == null) return BlockReason.NeedDough;
                    if (carried.kind == ItemKind.RawTray) return BlockReason.None;   // acaba de recogerla aquí
                    if (carried.kind != ItemKind.FermentedDough) return BlockReason.WrongItem;
                    if (TraysClean <= 0) return BlockReason.NoCleanTray;

                    bool needsFilling = !string.IsNullOrEmpty(recipe.fillingId);
                    if (needsFilling && Save.GetStock(recipe.fillingId) <= 0) return BlockReason.NoFilling;

                    // Aquí se elige la receta y se gasta el relleno.
                    TraysClean--;
                    if (needsFilling) Save.AddStock(recipe.fillingId, -1);
                    Player.carried = null;
                    slot.Start(st.def.seconds, Item.RawTray(recipe.id, r.breadsPerDough));
                    Emit(GameEventType.WorkStarted, st.index, 0);
                    return BlockReason.None;
            }
        }

        BlockReason InteractVitrina(StationState st)
        {
            Item carried = Player.carried;

            if (carried == null)
            {
                if (Phase == Phase.Cleanup) return BlockReason.None;
                Customer c = BestServable();
                if (c == null) return Queue.Count > 0 ? BlockReason.MissingBread : BlockReason.None;

                for (int i = 0; i < c.order.Count; i++) AddVitrina(c.order[i], -1);
                Player.carried = Item.Order(c.order, c.id);
                Emit(GameEventType.OrderPicked, st.index, -1, c.id, c.slot);
                return BlockReason.None;
            }

            if (carried.kind == ItemKind.BakedTray)
            {
                int space = VitrinaCapacity - VitrinaTotal;
                if (space < carried.count) space += MakeRoom(st, carried.recipeId, carried.count - space);
                if (space <= 0) return BlockReason.VitrinaFull;

                int moved = Math.Min(space, carried.count);
                AddVitrina(carried.recipeId, moved);
                carried.count -= moved;
                Emit(GameEventType.BreadStocked, st.index, -1, -1, -1, moved, 0, carried.recipeId);

                if (carried.count > 0) return BlockReason.VitrinaFull;

                // Cada bandeja horneada queda sucia y espera en el fregadero.
                Player.carried = null;
                TraysDirty++;
                return BlockReason.None;
            }

            if (carried.kind == ItemKind.Order)
            {
                if (FindOrderTarget(carried) != null) return BlockReason.None;

                // El cliente se fue: los panes vuelven a la vitrina.
                for (int i = 0; i < carried.orderItems.Count; i++) AddVitrina(carried.orderItems[i], 1);
                Player.carried = null;
                Emit(GameEventType.OrderReturned, st.index, -1);
                return BlockReason.None;
            }

            return BlockReason.WrongItem;
        }

        BlockReason InteractSink(StationState st, float dt)
        {
            if (AutoWash) return BlockReason.None;   // el robot friega solo

            SlotState slot = st.slots[0];
            if (slot.ring != RingState.Filling)
            {
                if (TraysDirty <= 0) return BlockReason.None;
                slot.Start(st.def.seconds, null);
            }

            // El fregadero siempre está libre y no requiere nada, ni siquiera las manos vacías.
            st.playerWorking = true;
            Advance(st, 0, dt);
            return BlockReason.None;
        }

        BlockReason InteractCounter(StationState st, float dt)
        {
            SlotState slot = st.slots[0];
            Item carried = Player.carried;
            Rules r = Config.rules;

            // Sin clientes, la caja sirve para cerrar el día.
            if (Phase == Phase.Cleanup)
            {
                if (!CloseArmed)
                {
                    slot.Clear();
                    return BlockReason.None;
                }
                if (slot.ring != RingState.Filling || slot.tag != "close")
                {
                    slot.Start(r.closeRegisterSeconds, null);
                    slot.tag = "close";
                }
                st.playerWorking = true;
                slot.t += dt;
                if (slot.t >= slot.duration)
                {
                    slot.Clear();
                    EndDay();
                }
                return BlockReason.None;
            }

            if (carried == null) return Queue.Count > 0 ? BlockReason.NeedOrder : BlockReason.None;
            if (carried.kind != ItemKind.Order) return BlockReason.WrongItem;

            Customer c = FindOrderTarget(carried);
            if (c == null)
            {
                slot.Clear();
                return BlockReason.CustomerGone;
            }
            carried.customerId = c.id;

            if (slot.ring != RingState.Filling || slot.customerId != c.id)
            {
                slot.Start(st.def.seconds * Math.Max(1, carried.orderItems.Count), null);
                slot.customerId = c.id;
            }

            // Mientras se le atiende, el cliente no pierde la paciencia.
            c.beingServed = true;
            st.playerWorking = true;
            slot.t += dt;
            if (slot.t >= slot.duration)
            {
                slot.Clear();
                Player.carried = null;
                ServeCustomer(c, carried);
            }
            return BlockReason.None;
        }

        BlockReason InteractPhone(StationState st, float dt)
        {
            SlotState slot = st.slots[0];
            if (Phase == Phase.Cleanup)
            {
                slot.Clear();
                return BlockReason.None;   // de noche se compra en el cierre, a precio normal
            }

            IngredientDef ing = NextUrgentIngredient();
            if (ing == null)
            {
                slot.Clear();
                return BlockReason.NothingToBuy;
            }

            int price = UrgentPrice(ing);
            if (Coins - price < -Config.rules.debtLimit)
            {
                slot.Clear();
                return BlockReason.NoCredit;
            }

            if (slot.ring != RingState.Filling || slot.tag != ing.id)
            {
                slot.Start(st.def.seconds, null);
                slot.tag = ing.id;
            }

            st.playerWorking = true;
            slot.t += dt;
            if (slot.t >= slot.duration)
            {
                slot.Clear();
                Save.coins -= price;
                Save.AddStock(ing.id, 1);
                Stats.urgentSpend += price;
                Emit(GameEventType.Purchased, st.index, 0, -1, -1, price, 0, ing.id);
            }
            return BlockReason.None;
        }

        BlockReason InteractTrash(StationState st)
        {
            Item carried = Player.carried;
            if (carried == null) return BlockReason.None;

            // La basura es instantánea y siempre accesible. La bandeja no se pierde: queda sucia.
            if (carried.IsTray) TraysDirty++;
            Stats.trashed++;
            Player.carried = null;
            Emit(GameEventType.Trashed, st.index, -1);
            return BlockReason.None;
        }

        // ------------------------------------------------------------------
        // Vitrina y pedidos
        // ------------------------------------------------------------------

        void AddVitrina(string recipeId, int delta)
        {
            if (string.IsNullOrEmpty(recipeId)) return;
            int current;
            vitrina.TryGetValue(recipeId, out current);
            int next = Math.Max(0, current + delta);
            if (next == 0) vitrina.Remove(recipeId);
            else vitrina[recipeId] = next;
        }

        /// <summary>
        /// Vitrina llena: salen los panes que nadie en la fila está pidiendo, empezando por la receta
        /// que más sobra, para que una bandeja de otra receta siempre tenga lugar. Evita que el
        /// jugador quede con la bandeja en la mano sin poder atender. Devuelve cuántos salieron.
        /// </summary>
        int MakeRoom(StationState st, string incomingRecipe, int needed)
        {
            int freed = 0;
            while (freed < needed)
            {
                string worst = SurplusRecipe(incomingRecipe);
                if (worst == null) break;
                AddVitrina(worst, -1);
                freed++;
            }

            if (freed > 0)
            {
                Stats.discarded += freed;
                Emit(GameEventType.BreadDiscarded, st.index, -1, -1, -1, freed, 0, null);
            }
            return freed;
        }

        /// <summary>Receta de la vitrina, distinta de la que entra, con más panes que nadie está pidiendo.</summary>
        string SurplusRecipe(string incomingRecipe)
        {
            string worst = null;
            int worstSurplus = 0;
            foreach (KeyValuePair<string, int> kv in vitrina)
            {
                if (kv.Key == incomingRecipe) continue;
                int surplus = kv.Value - WaitingDemand(kv.Key);
                if (surplus > worstSurplus)
                {
                    worst = kv.Key;
                    worstSurplus = surplus;
                }
            }
            return worst;
        }

        /// <summary>La vitrina puede recibir al menos un pan de esa receta (hay lugar o se le puede hacer).</summary>
        public bool VitrinaCanTake(string recipeId)
        {
            return VitrinaTotal < VitrinaCapacity || SurplusRecipe(recipeId) != null;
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
                    if (item != null && item.IsTray && !item.IsSpoiled && item.recipeId == recipeId) count += item.count;
                }
            }
            Item carried = Player.carried;
            if (carried != null && carried.IsTray && !carried.IsSpoiled && carried.recipeId == recipeId) count += carried.count;
            return count;
        }

        /// <summary>Masas que aún no tienen receta: amasándose, fermentando o en la mano.</summary>
        public int DoughsUpstream()
        {
            int count = 0;
            for (int i = 0; i < Stations.Count; i++)
            {
                StationState st = Stations[i];
                if (st.type != StationType.Kneading && st.type != StationType.Fermenter) continue;
                for (int s = 0; s < st.slots.Count; s++)
                {
                    RingState ring = st.slots[s].ring;
                    if (ring != RingState.Hidden && ring != RingState.Spoiled) count++;
                }
            }
            Item carried = Player.carried;
            if (carried != null && (carried.kind == ItemKind.Dough || carried.kind == ItemKind.FermentedDough)) count++;
            return count;
        }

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

                // Hace falta otra bandeja de esta receta: una masa y, si lleva, su relleno.
                RecipeDef recipe = Config.GetRecipe(id);
                if (recipe == null) return false;

                if (doughs > 0) doughs--;
                else if (phone && doughIngredient != null && budget >= UrgentPrice(doughIngredient)) budget -= UrgentPrice(doughIngredient);
                else return false;

                if (string.IsNullOrEmpty(recipe.fillingId) || Save.GetStock(recipe.fillingId) > 0) continue;
                IngredientDef filling = Config.GetIngredient(recipe.fillingId);
                if (phone && filling != null && budget >= UrgentPrice(filling)) budget -= UrgentPrice(filling);
                else return false;
            }
            return true;
        }

        /// <summary>La vitrina tiene todos los panes del pedido.</summary>
        public bool CanFulfill(List<string> order)
        {
            for (int i = 0; i < order.Count; i++)
            {
                int needed = 0;
                for (int k = 0; k < order.Count; k++)
                    if (order[k] == order[i]) needed++;
                if (VitrinaCount(order[i]) < needed) return false;
            }
            return true;
        }

        /// <summary>El cliente más apurado cuyo pedido completo ya está en la vitrina.</summary>
        public Customer BestServable()
        {
            Customer best = null;
            for (int i = 0; i < Queue.Count; i++)
            {
                Customer c = Queue[i];
                if (!CanFulfill(c.order)) continue;
                if (best == null || MoreUrgent(c, best)) best = c;
            }
            return best;
        }

        /// <summary>Cliente al que le sirve el pedido que se carga: el suyo, u otro que pida lo mismo.</summary>
        public Customer FindOrderTarget(Item order)
        {
            if (order == null || order.kind != ItemKind.Order) return null;

            for (int i = 0; i < Queue.Count; i++)
                if (Queue[i].id == order.customerId) return Queue[i];

            Customer best = null;
            for (int i = 0; i < Queue.Count; i++)
            {
                Customer c = Queue[i];
                if (!SameOrder(c.order, order.orderItems)) continue;
                if (best == null || MoreUrgent(c, best)) best = c;
            }
            return best;
        }

        static bool MoreUrgent(Customer a, Customer b)
        {
            if (a.infinitePatience != b.infinitePatience) return !a.infinitePatience;
            if (!a.infinitePatience && Math.Abs(a.patience - b.patience) > 0.001f) return a.patience < b.patience;
            return a.id < b.id;
        }

        static bool SameOrder(List<string> a, List<string> b)
        {
            if (a.Count != b.Count) return false;
            var left = new List<string>(a);
            var right = new List<string>(b);
            left.Sort(string.CompareOrdinal);
            right.Sort(string.CompareOrdinal);
            for (int i = 0; i < left.Count; i++)
                if (left[i] != right[i]) return false;
            return true;
        }

        /// <summary>Panes de la receta que piden los clientes en fila y que ni la vitrina ni el pedido en mano cubren.</summary>
        public int UnmetWaitingDemand(string recipeId)
        {
            return Math.Max(0, WaitingDemand(recipeId) - VitrinaCount(recipeId));
        }

        // ------------------------------------------------------------------
        // Teléfono del proveedor
        // ------------------------------------------------------------------

        /// <summary>
        /// Lo que pediría el teléfono ahora, sin menús: primero el relleno agotado que un cliente en
        /// fila necesita ya; luego la masa si se acabó; luego cualquier otro relleno agotado.
        /// Null si no falta nada.
        /// </summary>
        public IngredientDef NextUrgentIngredient()
        {
            Rules r = Config.rules;
            List<RecipeDef> recipes = unlockedRecipes;

            IngredientDef needed = null;
            int neededDemand = 0;
            IngredientDef other = null;
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                if (string.IsNullOrEmpty(recipe.fillingId) || Save.GetStock(recipe.fillingId) > 0) continue;
                IngredientDef ing = Config.GetIngredient(recipe.fillingId);
                if (ing == null) continue;

                if (other == null) other = ing;
                int demand = BreadsInProcess(recipe.id) > 0 ? 0 : UnmetWaitingDemand(recipe.id);
                if (demand > neededDemand)
                {
                    needed = ing;
                    neededDemand = demand;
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
