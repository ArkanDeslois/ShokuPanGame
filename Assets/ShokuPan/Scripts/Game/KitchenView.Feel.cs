using System.Collections.Generic;
using ShokuPan.Core;
using UnityEngine;

namespace ShokuPan.Game
{
    // Game feel de la cocina: cada acción tiene respuesta (rebote, vuelo, partículas). Sin cámara ni
    // post-procesado: todo es UI, sprites y sonido.
    public partial class KitchenView
    {
        static readonly Color Flour = new Color(1f, 0.98f, 0.92f, 0.9f);
        static readonly Color Dust = new Color(0.86f, 0.72f, 0.52f, 0.8f);
        static readonly Color Steam = new Color(1f, 1f, 1f, 0.55f);
        static readonly Color Bubble = new Color(0.8f, 0.95f, 1f, 0.9f);
        static readonly Color Ember = new Color(1f, 0.62f, 0.2f, 1f);
        static readonly Color Spark = new Color(0.55f, 1f, 0.6f, 1f);
        static readonly Color Gold = new Color(1f, 0.85f, 0.3f, 1f);

        bool wasMoving;
        float dustTimer;
        float breathTimer;
        float stationFxTimer;
        readonly Dictionary<int, float> ovenSteam = new Dictionary<int, float>();

        Vector2 Hands { get { return (Vector2)playerRoot.position + (Vector2)CarryHeight; } }
        Vector2 Feet { get { return playerRoot.position; } }

        // ------------------------------------------------------------------
        // Continuo: pasos, estaciones trabajando
        // ------------------------------------------------------------------

        void RefreshFeel(float dt)
        {
            if (playerRoot == null || sim.IsPaused) return;
            PlayerState p = sim.Player;

            // Arranca estirándose y frena aplastándose; al caminar levanta polvito.
            if (p.moving && !wasMoving) Juice.Squash(playerSprite.transform, 0.86f, 1.14f, 0.16f);
            if (!p.moving && wasMoving) Juice.Squash(playerSprite.transform, 1.14f, 0.88f, 0.16f);
            wasMoving = p.moving;
            if (p.moving)
            {
                dustTimer -= dt;
                if (dustTimer <= 0f)
                {
                    dustTimer = 0.18f;
                    Juice.Burst(art.Get("p_dust"), Feet + new Vector2(Random.Range(-0.2f, 0.2f), 0.05f), 1, Dust,
                                0.2f, 0.5f, -0.4f, 0.4f, OrderPlayer - 1, 1f, 90f, 120f);
                }
            }

            // Quieto y sin trabajar, el panadero respira (un leve estirón cada tanto).
            bool working = p.station >= 0 && p.station < sim.Stations.Count && sim.Stations[p.station].playerWorking;
            if (!p.moving && !working)
            {
                breathTimer -= dt;
                if (breathTimer <= 0f)
                {
                    breathTimer = 1.6f;
                    Juice.Squash(playerSprite.transform, 0.97f, 1.04f, 0.6f);
                }
            }
            else breathTimer = 0.8f;

            stationFxTimer -= dt;
            if (stationFxTimer > 0f) return;
            stationFxTimer = 0.12f;

            // Los VIP sueltan destellos dorados alrededor de la corona.
            foreach (KeyValuePair<int, CustomerVisual> kv in customers)
            {
                CustomerVisual v = kv.Value;
                if (v.crown == null || v.leaving || Random.value > 0.25f) continue;
                Juice.Burst(art.Get("p_spark"), v.pos + new Vector2(Random.Range(-0.5f, 0.5f), 2.1f + Random.Range(0f, 0.4f)), 1, Gold,
                            0.2f, 0.5f, -0.3f, 0.5f, OrderCustomer + 3, 0.8f);
            }

            for (int i = 0; i < stations.Count && i < sim.Stations.Count; i++)
            {
                StationVisual s = stations[i];
                StationState state = sim.Stations[i];
                if (!state.unlocked) continue;

                switch (s.view.type)
                {
                    case StationType.Kneading:
                        if (state.slots[0].ring == RingState.Filling && (state.playerWorking || sim.PassiveKneading) && Random.value < 0.6f)
                            Puff(s, 0, "p_dust", Flour, 2, 0.5f, -1.2f);
                        break;

                    case StationType.Shaping:
                        if (state.playerWorking && Random.value < 0.5f) Puff(s, 0, "p_dust", Flour, 1, 0.4f, -0.8f);
                        break;

                    case StationType.Sink:
                        if (state.slots[0].ring == RingState.Filling && Random.value < 0.7f)
                            Puff(s, 0, "p_bubble", Bubble, 1, 0.5f, -1.5f);
                        break;

                    case StationType.Griddle:
                        for (int k = 0; k < state.slots.Count && k < s.slots.Count; k++)
                        {
                            RingState ring = state.slots[k].ring;
                            if (ring == RingState.Filling && Random.value < 0.55f)
                                Juice.Burst(art.Get("p_pixel"), SlotPosition(s, k) + new Vector2(0f, 0.2f), 2, Ember,
                                            1.2f, 2.4f, 4f, 0.35f, OrderFx, 1f, 90f, 120f);
                            if (ring == RingState.Spoiling && Random.value < 0.5f) Puff(s, k, "smoke", Steam, 1, 0.4f, -1f);
                        }
                        break;

                    case StationType.Oven:
                        for (int k = 0; k < state.slots.Count; k++)
                        {
                            if (state.slots[k].ring != RingState.Filling) continue;
                            float next;
                            ovenSteam.TryGetValue(i * 8 + k, out next);
                            next -= 0.12f;
                            if (next <= 0f)
                            {
                                next = 0.9f;
                                Juice.Burst(art.Get("smoke"), s.center + new Vector2(Random.Range(-0.3f, 0.3f), s.view.bodySize.y * 0.5f),
                                            1, Steam, 0.3f, 0.6f, -1.2f, 0.9f, OrderFx, 0.6f, 90f, 40f, 1.4f);
                            }
                            ovenSteam[i * 8 + k] = next;
                        }
                        break;

                    case StationType.Counter:
                        if (state.playerWorking && Random.value < 0.4f)
                            Juice.Burst(art.Get("p_spark"), s.center + new Vector2(0.55f, 0.4f), 1, Gold, 0.6f, 1.2f, -0.5f, 0.4f, OrderFx);
                        break;
                }
            }
        }

        void Puff(StationVisual s, int slot, string sprite, Color color, int count, float speed, float gravity)
        {
            Juice.Burst(art.Get(sprite), SlotPosition(s, slot) + new Vector2(Random.Range(-0.25f, 0.25f), 0.15f), count, color,
                        speed * 0.5f, speed, gravity, 0.6f, OrderFx, 1f, 90f, 90f);
        }

        Vector2 SlotPosition(StationVisual s, int slot)
        {
            return slot < s.slots.Count ? s.center + s.slots[slot].offset : s.center;
        }

        // ------------------------------------------------------------------
        // Por evento
        // ------------------------------------------------------------------

        void FeelEvent(GameEvent e)
        {
            StationVisual s = e.station >= 0 && e.station < stations.Count ? stations[e.station] : null;
            int slot = Mathf.Max(0, e.slot);

            switch (e.type)
            {
                case GameEventType.ItemPicked:
                    if (s == null || carryHolder == null) break;
                    // Lo que se recoge vuela de la estación a las manos y rebota al llegar.
                    Juice.FlyLocal(carryHolder, (Vector3)(SlotPosition(s, slot) - (Vector2)playerRoot.position), CarryHeight, 0.14f, 0.35f);
                    Juice.Punch(carryHolder, 0.3f, 0.26f);
                    Juice.Punch(s.view.transform, 0.06f, 0.18f);
                    break;

                case GameEventType.ItemDeposited:
                    if (s == null) break;
                    if (slot < s.slots.Count && s.slots[slot].item != null)
                    {
                        Transform item = s.slots[slot].item.transform;
                        Juice.FlyLocal(item, s.view.transform.InverseTransformPoint(Hands), s.slots[slot].offset, 0.14f, 0.35f);
                    }
                    Juice.Punch(s.view.transform, 0.09f, 0.2f);
                    Juice.Burst(art.Get("p_dust"), SlotPosition(s, slot), 4, Dust, 0.6f, 1.2f, 1f, 0.35f, OrderFx);
                    break;

                case GameEventType.WorkStarted:
                    if (s == null) break;
                    Juice.Punch(s.view.transform, 0.07f, 0.18f);
                    if (s.view.type == StationType.Kneading) Juice.Burst(art.Get("p_dust"), SlotPosition(s, 0), 6, Flour, 0.6f, 1.4f, -0.5f, 0.6f, OrderFx);
                    if (s.view.type == StationType.Griddle) Juice.Burst(art.Get("p_pixel"), SlotPosition(s, slot), 6, Ember, 1.5f, 3f, 4f, 0.4f, OrderFx, 1f, 90f, 140f);
                    break;

                case GameEventType.RingReady:
                    if (s == null || slot >= s.slots.Count) break;
                    s.slots[slot].ring.Punch();
                    Juice.Burst(art.Get("p_spark"), s.slots[slot].ring.WorldPosition, 6, Spark, 1.2f, 2.2f, 0f, 0.45f, OrderFx + 30);
                    break;

                case GameEventType.RingSpoiling:
                    if (s == null) break;
                    Juice.Shake(s.view.transform, 0.06f, 0.35f);
                    Juice.Burst(art.Get("smoke"), SlotPosition(s, slot) + new Vector2(0f, 0.3f), 1, Steam, 0.3f, 0.5f, -1f, 0.7f, OrderFx, 0.7f);
                    break;

                case GameEventType.ItemSpoiled:
                    if (s == null) break;
                    Juice.Shake(s.view.transform, 0.1f, 0.4f);
                    Juice.Burst(art.Get("smoke"), SlotPosition(s, slot) + new Vector2(0f, 0.3f), 4, new Color(0.45f, 0.45f, 0.45f, 0.85f),
                                0.4f, 1f, -1.2f, 0.9f, OrderFx, 0.9f, 90f, 120f, 1.3f);
                    break;

                case GameEventType.BreadStocked:
                    TossBreads(e.id, Mathf.Clamp(e.amount, 1, 6), Hands, vitrina != null ? vitrina.center : Hands, true);
                    break;

                case GameEventType.OrderPicked:
                {
                    Customer c = FindCustomer(e.customerId);
                    if (c != null && vitrina != null)
                    {
                        for (int i = 0; i < c.order.Count; i++)
                            TossBread(c.order[i], vitrina.center, Hands, 0.24f, 0.8f, i * 0.06f, false);
                    }
                    if (carryHolder != null) Juice.Punch(carryHolder, 0.25f, 0.3f);
                    break;
                }

                case GameEventType.CustomerServed:
                {
                    CustomerVisual v;
                    if (customers.TryGetValue(e.customerId, out v))
                    {
                        Juice.Hop(v.figure, 0.35f, 0.5f, 2);
                        Vector2 head = v.pos + new Vector2(0f, 2.4f);
                        Juice.Toss(art.Get("emote_heart"), Color.white, head, head + new Vector2(0f, 1.2f), 0.8f, 0f, OrderFx + 25);
                        Juice.Burst(art.Get("p_spark"), head, 6, Gold, 1f, 2f, 1f, 0.5f, OrderFx + 25);
                    }
                    break;
                }

                case GameEventType.CustomerLost:
                {
                    CustomerVisual v;
                    if (customers.TryGetValue(e.customerId, out v)) Juice.Shake(v.figure, 0.15f, 0.45f);
                    break;
                }

                case GameEventType.CustomerEntered:
                {
                    CustomerVisual v;
                    if (customers.TryGetValue(e.customerId, out v)) Juice.Hop(v.figure, 0.25f, 0.3f);
                    break;
                }

                case GameEventType.Trashed:
                    if (s != null) Juice.Squash(s.view.transform, 1.18f, 0.84f, 0.22f);
                    break;

                case GameEventType.TrayWashed:
                    if (s == null) break;
                    Juice.Burst(art.Get("p_bubble"), s.center + new Vector2(0f, 0.3f), 6, Bubble, 0.8f, 1.6f, -1f, 0.7f, OrderFx);
                    Juice.Burst(art.Get("p_spark"), s.center + new Vector2(0f, 0.3f), 3, Color.white, 1f, 1.8f, 0f, 0.4f, OrderFx);
                    break;

                case GameEventType.FillingDeposited:
                    if (s == null) break;
                    Juice.Punch(s.view.transform, 0.1f, 0.22f);
                    Juice.Burst(art.Get("p_pixel"), s.center + new Vector2(0f, 0.5f), 6, Ember, 1f, 2f, 3f, 0.4f, OrderFx);
                    break;

                case GameEventType.Purchased:
                    if (s == null) break;
                    Juice.Punch(s.view.transform, 0.12f, 0.25f);
                    Juice.Toss(art.Get("sack"), Palette.FromHex(config.GetIngredient(e.id) != null ? config.GetIngredient(e.id).colorHex : null, Color.white),
                               s.center + new Vector2(0f, 0.8f), s.center + new Vector2(0f, 2.2f), 0.5f, 0.3f, OrderFx + 5);
                    break;

                case GameEventType.BreadDiscarded:
                    if (vitrina != null)
                        Juice.Burst(art.Get("p_dust"), vitrina.center, 5, Dust, 0.8f, 1.6f, 3f, 0.5f, OrderFx);
                    break;
            }
        }

        Customer FindCustomer(int id)
        {
            for (int i = 0; i < sim.Queue.Count; i++)
                if (sim.Queue[i].id == id) return sim.Queue[i];
            return null;
        }

        /// <summary>Los panes de la bandeja vuelan uno por uno a la vitrina; cada uno hace rebotar su grupo al llegar.</summary>
        void TossBreads(string recipeId, int count, Vector2 from, Vector2 to, bool toVitrina)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 target = to + new Vector2(Random.Range(-1.2f, 1.2f), 0.1f);
                TossBread(recipeId, from, target, 0.32f, 1.1f, i * 0.05f, toVitrina);
            }
        }

        void TossBread(string recipeId, Vector2 from, Vector2 to, float duration, float arc, float delay, bool punchVitrina)
        {
            Sprite own = art.Bread(recipeId);
            Sprite sprite = own ?? art.Get("bread");
            Color color = own != null ? Color.white : RecipeColor(recipeId);
            System.Action landed = null;
            if (punchVitrina && vitrina != null) landed = delegate { PunchVitrinaGroup(recipeId); };
            Juice.Toss(sprite, color, from, to, duration, arc, OrderFx + 15, delay, 0.75f, landed);
        }

        void PunchVitrinaGroup(string recipeId)
        {
            for (int i = 0; i < vitrinaContents.Count && i < groups.Count; i++)
            {
                if (vitrinaContents[i].Key != recipeId) continue;
                Juice.Punch(groups[i].front.transform, 0.18f, 0.18f);
                return;
            }
        }
    }
}
