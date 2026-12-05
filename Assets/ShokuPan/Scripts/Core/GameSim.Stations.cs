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
                if (!st.unlocked) continue;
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
                                if (slot.content != null) slot.content.kind = SpoiledKind(slot.content);
                                Stats.spoiled++;
                                Emit(GameEventType.ItemSpoiled, i, s);
                            }
                            break;
                    }
                }
            }
        }

        static ItemKind SpoiledKind(Item item)
        {
            if (item.IsTray) return ItemKind.BurntTray;
            if (item.IsFilling) return ItemKind.BurntFilling;
            return ItemKind.SpoiledDough;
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
                    MakeReady(st, slotIndex);
                    break;

                case StationType.Oven:
                    if (slot.content != null) slot.content.kind = ItemKind.BakedTray;
                    MakeReady(st, slotIndex);
                    break;

                case StationType.Griddle:
                    MakeReady(st, slotIndex);   // el relleno ya está cocido: hay que llevarlo a su mesa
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

        void MakeReady(StationState st, int slotIndex)
        {
            SlotState slot = st.slots[slotIndex];
            slot.ring = RingState.Ready;
            slot.t = 0f;
            slot.duration = ReadyWindow;
            Emit(GameEventType.RingReady, st.index, slotIndex);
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

            if (!st.unlocked)
            {
                // Las mesas de moldeado sin familia todavía se ven; el resto aún no está en la panadería.
                if (st.type == StationType.Shaping) p.block = BlockReason.RecipeLocked;
                return;
            }

            switch (st.type)
            {
                case StationType.Kneading: p.block = InteractKneading(st, dt); break;
                case StationType.Fermenter: p.block = InteractPassive(st, ItemKind.Dough); break;
                case StationType.Shaping: p.block = InteractShaping(st, dt); break;
                case StationType.Oven: p.block = InteractPassive(st, ItemKind.RawTray); break;
                case StationType.Griddle: p.block = InteractGriddle(st); break;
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
            string dough = KneadDough(st.place.index) ?? "";
            DoughDef special = Config.GetDough(dough);

            switch (slot.ring)
            {
                case RingState.Ready:
                    if (carried != null) return carried.kind == ItemKind.Dough ? BlockReason.None : BlockReason.HandsFull;
                    slot.hold += dt;
                    if (slot.hold >= r.readyHoldSeconds)
                    {
                        Player.carried = slot.content ?? Item.Dough(dough);
                        slot.Clear();
                        Emit(GameEventType.ItemPicked, st.index, 0);
                        string key = GuideKey(st);
                        if (key != null) MarkStationUsed(key);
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
                    if (special != null && Save.GetStock(special.ingredientId) <= 0) return BlockReason.NoDoughIngredient;

                    Save.AddStock(r.doughIngredientId, -1);
                    if (special != null) Save.AddStock(special.ingredientId, -1);
                    slot.Start(st.def.seconds, Item.Dough(dough));
                    Emit(GameEventType.WorkStarted, st.index, 0);
                    return BlockReason.None;
            }
        }

        /// <summary>Fermentadora y horno: se deja el producto, avanza solo y se recoge en verde.</summary>
        BlockReason InteractPassive(StationState st, ItemKind inputKind)
        {
            Item carried = Player.carried;

            if (carried != null && carried.kind == inputKind)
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

        /// <summary>
        /// Plancha: con las manos libres se recoge el relleno listo o, si no hay, se pone a cocinar el
        /// relleno que más falta (sale de la despensa). El relleno cocido se lleva a su mesa de moldeado.
        /// </summary>
        BlockReason InteractGriddle(StationState st)
        {
            Item carried = Player.carried;
            SlotState done = BestPickup(st);

            if (carried != null) return done != null ? BlockReason.HandsFull : BlockReason.None;

            if (done != null)
            {
                int slotIndex = st.slots.IndexOf(done);
                Player.carried = done.content;
                done.Clear();
                Emit(GameEventType.ItemPicked, st.index, slotIndex);
                return BlockReason.None;
            }

            SlotState free = st.FirstSlot(RingState.Hidden);
            if (free == null) return BlockReason.None;   // todo se está cocinando

            RecipeDef recipe = NextGriddleRecipe();
            if (recipe == null) return BlockReason.NoFilling;

            Save.AddStock(recipe.fillingId, -1);
            free.Start(st.def.seconds, Item.CookedFilling(recipe.fillingId, recipe.id));
            Emit(GameEventType.WorkStarted, st.index, st.slots.IndexOf(free));
            return BlockReason.None;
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

        /// <summary>
        /// Mesa de moldeado de una familia: con masa fermentada hace la receta que más falta de su
        /// familia y ahí se gasta el relleno. Las recetas de la plancha usan el relleno cocido que se
        /// dejó antes en esta mesa.
        /// </summary>
        BlockReason InteractShaping(StationState st, float dt)
        {
            SlotState slot = st.slots[0];
            Item carried = Player.carried;
            Rules r = Config.rules;

            // Los rellenos de la plancha se dejan en su mesa en cualquier momento.
            if (carried != null && carried.kind == ItemKind.CookedFilling)
            {
                FamilyDef family = BoardFamily(st.place.index);
                RecipeDef target = Config.GetRecipe(carried.recipeId);
                if (family == null || target == null || target.family != family.id) return BlockReason.WrongItem;
                if (st.deposits.Count >= r.maxBoardDeposits) return BlockReason.DepositFull;

                st.deposits.Add(carried);
                Player.carried = null;
                Emit(GameEventType.FillingDeposited, st.index, -1, -1, -1, 0, 0, carried.recipeId);
                MarkStationUsed("griddle");
                return BlockReason.None;
            }

            switch (slot.ring)
            {
                case RingState.Ready:
                {
                    if (carried != null && carried.kind == ItemKind.FermentedDough)
                    {
                        // Intercambio en un solo gesto, como en el horno: la masa nueva queda en la mesa
                        // (se moldea al volver con las manos libres) y sale la bandeja moldeada.
                        Item tray = slot.content;
                        BlockReason swap = StartShaping(st, carried);
                        if (swap != BlockReason.None) return swap;
                        Player.carried = tray;
                        Emit(GameEventType.ItemPicked, st.index, 0);
                        return BlockReason.None;
                    }
                    if (carried != null) return carried.kind == ItemKind.RawTray ? BlockReason.None : BlockReason.HandsFull;
                    slot.hold += dt;
                    if (slot.hold >= r.readyHoldSeconds)
                    {
                        Player.carried = slot.content;
                        slot.Clear();
                        Emit(GameEventType.ItemPicked, st.index, 0);
                    }
                    return BlockReason.None;
                }

                case RingState.Filling:
                    if (carried != null) return BlockReason.HandsFull;
                    st.playerWorking = true;
                    Advance(st, 0, dt);
                    return BlockReason.None;

                default:
                {
                    if (carried == null)
                    {
                        BlockReason reason;
                        PreviewShaping(st.index, "", out reason);
                        return reason == BlockReason.NeedGriddleFilling ? reason : BlockReason.NeedDough;
                    }
                    if (carried.kind == ItemKind.RawTray) return BlockReason.None;   // acaba de recogerla aquí
                    if (carried.kind != ItemKind.FermentedDough) return BlockReason.WrongItem;

                    BlockReason started = StartShaping(st, carried);
                    if (started == BlockReason.None) Player.carried = null;
                    return started;
                }
            }
        }

        /// <summary>Decide la receta para esa masa, gasta el relleno y una bandeja limpia, y empieza a moldear.</summary>
        BlockReason StartShaping(StationState st, Item dough)
        {
            BlockReason reason;
            RecipeDef recipe = PreviewShaping(st.index, dough.doughId, out reason);
            if (recipe == null) return reason;
            if (TraysClean <= 0) return BlockReason.NoCleanTray;

            if (recipe.griddleFilling) RemoveDeposit(st, recipe.id);
            else if (!string.IsNullOrEmpty(recipe.fillingId)) Save.AddStock(recipe.fillingId, -1);
            TraysClean--;
            st.slots[0].Start(st.def.seconds, MakeTray(recipe));
            Emit(GameEventType.WorkStarted, st.index, 0, -1, -1, 0, 0, recipe.id);
            return BlockReason.None;
        }

        static void RemoveDeposit(StationState st, string recipeId)
        {
            for (int i = 0; i < st.deposits.Count; i++)
            {
                if (st.deposits[i].recipeId != recipeId) continue;
                st.deposits.RemoveAt(i);
                return;
            }
        }

        /// <summary>
        /// Una masa rinde una bandeja. Si la receta usa varias porciones por pieza (el familiar usa 4),
        /// las porciones que sobran salen como su receta de sobra (2 Shokupan) en la misma bandeja.
        /// </summary>
        Item MakeTray(RecipeDef recipe)
        {
            int perDough = Math.Max(1, Config.rules.breadsPerDough);
            int portions = Math.Max(1, recipe.portions);
            int count = Math.Max(1, perDough / portions);
            int leftover = Math.Max(0, perDough - count * portions);
            RecipeDef side = Config.GetRecipe(recipe.remainderRecipeId);
            return side != null && leftover > 0
                ? Item.RawTray(recipe.id, count, side.id, leftover)
                : Item.RawTray(recipe.id, count);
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
                int remaining = carried.count + carried.sideCount;
                int space = VitrinaCapacity - VitrinaTotal;
                if (space < remaining) space += MakeRoom(st, carried.recipeId, carried.sideRecipeId, remaining - space);
                if (space <= 0) return BlockReason.VitrinaFull;

                int main = Math.Min(space, carried.count);
                AddVitrina(carried.recipeId, main);
                carried.count -= main;
                space -= main;

                int side = Math.Min(space, carried.sideCount);
                if (side > 0)
                {
                    AddVitrina(carried.sideRecipeId, side);
                    carried.sideCount -= side;
                }
                Emit(GameEventType.BreadStocked, st.index, -1, -1, -1, main + side, 0, carried.recipeId);

                if (carried.count + carried.sideCount > 0) return BlockReason.VitrinaFull;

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
        int MakeRoom(StationState st, string incoming, string incomingSide, int needed)
        {
            int freed = 0;
            while (freed < needed)
            {
                string worst = SurplusRecipe(incoming, incomingSide);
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

        /// <summary>Receta de la vitrina, distinta de las que entran, con más panes que nadie está pidiendo.</summary>
        string SurplusRecipe(string incoming, string incomingSide)
        {
            string worst = null;
            int worstSurplus = 0;
            foreach (KeyValuePair<string, int> kv in vitrina)
            {
                if (kv.Key == incoming || kv.Key == incomingSide) continue;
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
            return VitrinaTotal < VitrinaCapacity || SurplusRecipe(recipeId, null) != null;
        }

        /// <summary>Recetas que hay en la vitrina, por orden de desbloqueo, con cuántos panes de cada una.</summary>
        public void VitrinaContents(List<KeyValuePair<string, int>> into)
        {
            into.Clear();
            for (int i = 0; i < unlockedRecipes.Count; i++)
            {
                int n = VitrinaCount(unlockedRecipes[i].id);
                if (n > 0) into.Add(new KeyValuePair<string, int>(unlockedRecipes[i].id, n));
            }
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
    }
}
