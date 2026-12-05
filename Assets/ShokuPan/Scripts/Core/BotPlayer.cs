using System;
using System.Collections.Generic;
using System.Text;

namespace ShokuPan.Core
{
    /// <summary>
    /// Jugador automático: sigue al consejero moviendo el joystick. Sirve para las pruebas,
    /// para el simulador de balance y como modo demo dentro de Unity.
    /// </summary>
    public class BotPlayer
    {
        /// <summary>Segundos que tarda en reaccionar cada vez que cambia de destino (0 = experto).</summary>
        public float reactionDelay;

        Advice current;
        bool hasCurrent;
        float thinking;

        public Advice Current { get { return current; } }

        public Vec2 Decide(GameSim sim, float dt)
        {
            Advice next = Advisor.Next(sim);
            if (!hasCurrent || next.station != current.station)
            {
                if (hasCurrent && reactionDelay > 0f) thinking = reactionDelay;
                hasCurrent = true;
            }
            current = next;

            if (thinking > 0f)
            {
                thinking -= dt;
                return Vec2.Zero;
            }

            if (current.station < 0 || current.station >= sim.Layout.stations.Count) return Vec2.Zero;

            RectF zone = sim.Layout.stations[current.station].zone;
            Vec2 target = sim.Layout.walkArea.Clamp(zone.Center);
            Vec2 delta = target - sim.Player.pos;
            if (zone.Contains(sim.Player.pos) && delta.Length < 0.35f) return Vec2.Zero;
            return delta.Normalized;
        }

        /// <summary>
        /// Compras del cierre con criterio simple: ingredientes para la demanda esperada de mañana
        /// (fiando si hace falta), luego la primera mejora que alcance y las skills que se puedan.
        /// </summary>
        public static string Shop(GameSim sim)
        {
            if (sim.Phase != Phase.Closing) return "";
            GameConfig config = sim.Config;
            Rules r = config.rules;
            var bought = new StringBuilder();

            DayDef day = config.GetDay(sim.Day);
            int customers = day != null ? day.customers : 0;
            if (sim.Save.failStreak >= r.failsBeforeRelief) customers = Math.Max(1, customers - r.reliefCustomers);

            List<RecipeDef> recipes = config.UnlockedRecipes(sim.Day);
            float totalWeight = 0f;
            for (int i = 0; i < recipes.Count; i++) totalWeight += sim.RecipeWeightToday(recipes[i]);
            float breads = customers * GameSim.ExpectedOrderSize(config, day);

            int doughs = 0;
            var special = new Dictionary<string, int>();
            for (int i = 0; i < recipes.Count; i++)
            {
                RecipeDef recipe = recipes[i];
                float expected = totalWeight > 0f ? breads * sim.RecipeWeightToday(recipe) / totalWeight : 0f;
                bool isNew = recipe.unlockDay == sim.Day;
                // Piezas por bandeja: 6, o 1 en el familiar (que además da 2 Shokupan).
                int perTray = Math.Max(1, r.breadsPerDough / Math.Max(1, recipe.portions));
                int trays = (expected >= 0.75f || isNew) ? (int)Math.Ceiling(expected * 1.15f / perTray) : 0;
                if (isNew) trays = Math.Max(1, trays);
                doughs += trays;

                if (!string.IsNullOrEmpty(recipe.fillingId))
                {
                    int need = trays - sim.GetStock(recipe.fillingId);
                    for (int k = 0; k < need; k++)
                        if (sim.BuyIngredient(recipe.fillingId)) bought.Append(recipe.fillingId).Append(' ');
                }

                DoughDef dough = config.GetDough(recipe.doughId);
                if (dough != null)
                {
                    int current;
                    special.TryGetValue(dough.ingredientId, out current);
                    special[dough.ingredientId] = current + trays;
                }
            }

            foreach (KeyValuePair<string, int> kv in special)
            {
                int need = kv.Value - sim.GetStock(kv.Key);
                for (int k = 0; k < need; k++)
                    if (sim.BuyIngredient(kv.Key)) bought.Append(kv.Key).Append(' ');
            }

            int doughNeed = doughs - sim.GetStock(r.doughIngredientId);
            for (int k = 0; k < doughNeed; k++)
                if (sim.BuyIngredient(r.doughIngredientId)) bought.Append(r.doughIngredientId).Append(' ');

            List<UpgradeDef> upgrades = sim.ShopUpgrades();
            for (int i = 0; i < upgrades.Count; i++)
            {
                if (sim.BuyUpgrade(upgrades[i].id))
                {
                    bought.Append('[').Append(upgrades[i].id).Append("] ");
                    break;
                }
            }

            List<SkillDef> skills = sim.ShopSkills();
            for (int i = 0; i < skills.Count; i++)
                if (sim.BuySkill(skills[i].id)) bought.Append('{').Append(skills[i].id).Append("} ");

            return bought.ToString().Trim();
        }
    }

    public class BalanceDayReport
    {
        public int day;
        public int attempts;
        public bool passed;
        public int customers;
        public int served;
        public int lost;
        public int stars;
        public int earnings;
        public int urgentSpend;
        public int spoiled;
        public int leftoverBreads;
        public int coinsAfter;
        public float seconds;
        public string bought;
    }

    /// <summary>Juega varios días seguidos con el bot para tener una primera lectura del balance.</summary>
    public static class BalanceSimulator
    {
        public static List<BalanceDayReport> Run(GameConfig config, KitchenLayout layout, int days, int seed, float reactionDelay)
        {
            const float dt = 0.05f;
            const float dayTimeout = 900f;
            const int maxAttempts = 6;

            var sim = new GameSim(config, layout, SaveState.NewGame(config, seed), null);
            var bot = new BotPlayer { reactionDelay = reactionDelay };
            var reports = new List<BalanceDayReport>();
            sim.Resume();

            int attempts = 1;
            while (reports.Count < days)
            {
                int spoiled = 0;
                float elapsed = 0f;
                while (sim.Phase != Phase.Closing && sim.Phase != Phase.Failed && elapsed < dayTimeout)
                {
                    sim.DismissAllNews();
                    spoiled = sim.Stats.spoiled;
                    sim.Tick(dt, bot.Decide(sim, dt));
                    elapsed += dt;
                }

                DayResult result = sim.LastResult;
                if (sim.Phase == Phase.Failed && attempts < maxAttempts)
                {
                    attempts++;
                    sim.RetryAfterFail();
                    BotPlayer.Shop(sim);
                    sim.FinishClosing();
                    continue;
                }

                var report = new BalanceDayReport();
                report.attempts = attempts;
                report.passed = sim.Phase == Phase.Closing;
                report.seconds = elapsed;
                report.spoiled = spoiled;
                if (result != null && (sim.Phase == Phase.Closing || sim.Phase == Phase.Failed))
                {
                    report.day = result.day;
                    report.customers = result.totalCustomers;
                    report.served = result.served;
                    report.lost = result.lost;
                    report.stars = result.stars;
                    report.earnings = result.earnings;
                    report.urgentSpend = result.urgentSpend;
                    report.leftoverBreads = result.leftoverBreads;
                    report.coinsAfter = result.coinsAfter;
                }
                else
                {
                    report.day = sim.Day;   // se acabó el tiempo: el bot se quedó atascado
                }

                if (!report.passed)
                {
                    reports.Add(report);
                    break;
                }

                report.bought = BotPlayer.Shop(sim);
                reports.Add(report);
                sim.FinishClosing();
                attempts = 1;
            }

            return reports;
        }

        public static string Format(List<BalanceDayReport> reports)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Día | Intentos | Clientes | Atendidos | Perdidos | Estrellas | Ganancia | Urgente | Perdido | Sobran | Monedas | Seg | Compras");
            for (int i = 0; i < reports.Count; i++)
            {
                BalanceDayReport d = reports[i];
                sb.Append(d.day.ToString().PadLeft(3)).Append(" | ");
                sb.Append(d.attempts.ToString().PadLeft(8)).Append(" | ");
                sb.Append(d.customers.ToString().PadLeft(8)).Append(" | ");
                sb.Append(d.served.ToString().PadLeft(9)).Append(" | ");
                sb.Append(d.lost.ToString().PadLeft(8)).Append(" | ");
                sb.Append(d.stars.ToString().PadLeft(9)).Append(" | ");
                sb.Append(d.earnings.ToString().PadLeft(8)).Append(" | ");
                sb.Append(d.urgentSpend.ToString().PadLeft(7)).Append(" | ");
                sb.Append(d.spoiled.ToString().PadLeft(7)).Append(" | ");
                sb.Append(d.leftoverBreads.ToString().PadLeft(6)).Append(" | ");
                sb.Append(d.coinsAfter.ToString().PadLeft(7)).Append(" | ");
                sb.Append(((int)d.seconds).ToString().PadLeft(3)).Append(" | ");
                sb.Append(d.passed ? d.bought : "NO SUPERADO");
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}
