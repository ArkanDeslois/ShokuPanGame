using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using NUnit.Framework;
using ShokuPan.Core;

namespace ShokuPan.Tools
{
    /// <summary>
    /// Corre fuera de Unity las pruebas del núcleo (modo "test") o el simulador de balance (modo "balance").
    ///   run.ps1                      -> todas las pruebas
    ///   run.ps1 test Fermenter       -> solo las que contengan "Fermenter"
    ///   run.ps1 balance 10 5         -> 10 días, 5 semillas, con bots de distinta velocidad
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            string mode = args.Length > 0 ? args[0] : "test";
            if (mode == "balance") return Balance(args);
            if (mode == "trace") return Trace(args);
            if (mode == "lost") return LostMix(args);
            return RunTests(args.Length > 1 ? args[1] : null);
        }

        static int RunTests(string filter)
        {
            int passed = 0;
            int failed = 0;

            foreach (Type type in typeof(Program).Assembly.GetTypes())
            {
                MethodInfo setUp = null;
                var tests = new List<MethodInfo>();
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (method.GetCustomAttribute<SetUpAttribute>() != null) setUp = method;
                    if (method.GetCustomAttribute<TestAttribute>() != null
                        || method.GetCustomAttributes<TestCaseAttribute>().GetEnumerator().MoveNext())
                        tests.Add(method);
                }

                foreach (MethodInfo method in tests)
                {
                    var cases = new List<object[]>();
                    foreach (TestCaseAttribute testCase in method.GetCustomAttributes<TestCaseAttribute>())
                        cases.Add(testCase.Arguments);
                    if (cases.Count == 0) cases.Add(null);

                    foreach (object[] arguments in cases)
                    {
                        string name = type.Name + "." + method.Name
                                      + (arguments != null ? "(" + string.Join(", ", arguments) + ")" : "");
                        if (filter != null && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;

                        try
                        {
                            object instance = Activator.CreateInstance(type);
                            if (setUp != null) setUp.Invoke(instance, null);
                            method.Invoke(instance, arguments);
                            passed++;
                            Console.WriteLine("  ok    " + name);
                        }
                        catch (TargetInvocationException e)
                        {
                            failed++;
                            Exception inner = e.InnerException ?? e;
                            Console.WriteLine("  FALLA " + name);
                            Console.WriteLine("        " + inner.Message);
                            if (!(inner is AssertionException)) Console.WriteLine(inner.StackTrace);
                            else Console.WriteLine(FirstUserFrame(inner));
                        }
                    }
                }
            }

            Console.WriteLine();
            Console.WriteLine(passed + " pasaron, " + failed + " fallaron");
            return failed == 0 ? 0 : 1;
        }

        static string FirstUserFrame(Exception e)
        {
            if (e.StackTrace == null) return "";
            foreach (string line in e.StackTrace.Split('\n'))
                if (line.Contains("ShokuPan.Tests")) return "        " + line.Trim();
            return "";
        }

        /// <summary>
        /// trace [semilla] [demora] [día] [desde] [hasta]: juega con el bot y escribe lo que hace
        /// en el día pedido, un renglón por cada cambio de consejo, entre los segundos indicados.
        /// </summary>
        static int Trace(string[] args)
        {
            int seed = args.Length > 1 ? int.Parse(args[1]) : 1000;
            float delay = args.Length > 2 ? float.Parse(args[2], CultureInfo.InvariantCulture) : 0f;
            int day = args.Length > 3 ? int.Parse(args[3]) : 1;
            float from = args.Length > 4 ? float.Parse(args[4], CultureInfo.InvariantCulture) : 0f;
            float to = args.Length > 5 ? float.Parse(args[5], CultureInfo.InvariantCulture) : 400f;

            const float dt = 0.05f;
            GameConfig config = GameConfig.CreateDefault();
            var sim = new GameSim(config, KitchenLayout.CreateDefault(), SaveState.NewGame(config, seed), null);
            var bot = new BotPlayer { reactionDelay = delay };
            sim.Resume();

            string last = "";
            float elapsed = 0f;
            int guard = 0;
            while (guard++ < 2000000)
            {
                if (sim.Phase == Phase.Failed)
                {
                    Console.WriteLine("[día " + sim.Day + "] PERDIDO a los " + elapsed.ToString("0") + " s");
                    sim.RetryAfterFail();
                    BotPlayer.Shop(sim);
                    sim.FinishClosing();
                    elapsed = 0f;
                    continue;
                }
                if (sim.Phase == Phase.Closing)
                {
                    if (sim.Day > day) return 0;
                    BotPlayer.Shop(sim);
                    sim.FinishClosing();
                    elapsed = 0f;
                    continue;
                }

                sim.DismissAllNews();
                sim.Tick(dt, bot.Decide(sim, dt));
                elapsed += dt;
                if (sim.Phase == Phase.Closing || sim.Phase == Phase.Failed) continue;   // el día terminó en este tick
                if (sim.Day != day || elapsed < from) continue;
                if (elapsed > to) return 0;

                Advice advice = bot.Current;
                Item carried = sim.Player.carried;
                string line = sim.Phase + " " + advice.kind + (advice.waiting ? "(espera)" : "")
                              + " -> " + (advice.station >= 0 ? sim.Stations[advice.station].type.ToString() : "-")
                              + " | mano: " + (carried == null ? "-" : carried.kind + (carried.recipeId != null ? ":" + carried.recipeId : ""))
                              + " | bloqueo: " + sim.Player.block;
                if (line == last) continue;
                last = line;

                var queue = new List<string>();
                foreach (Customer c in sim.Queue)
                    queue.Add(string.Join("+", c.order) + (c.infinitePatience ? "(inf)" : "(" + c.patience.ToString("0") + ")"));
                var stock = new List<string>();
                foreach (StockEntry entry in sim.Save.stock) stock.Add(entry.id + "=" + entry.count);
                var breads = new List<string>();
                foreach (RecipeDef recipe in config.UnlockedRecipes(sim.Day))
                    if (sim.VitrinaCount(recipe.id) > 0) breads.Add(recipe.id + "=" + sim.VitrinaCount(recipe.id));

                Console.WriteLine(elapsed.ToString("0.0").PadLeft(6) + " " + line);
                Console.WriteLine("       fila: [" + string.Join(", ", queue) + "] faltan " + sim.PendingCount
                                  + " | vitrina: [" + string.Join(", ", breads) + "]"
                                  + " | bandejas " + sim.TraysClean + " limpias/" + sim.TraysDirty + " sucias"
                                  + " | monedas " + sim.Coins + " | " + string.Join(" ", stock));
            }
            return 0;
        }

        /// <summary>
        /// lost [desde] [hasta] [partidas] [demora]: juega con el bot y cuenta, por receta, cuántos
        /// panes se pidieron, cuántos se entregaron y cuántos pedían los clientes que se fueron.
        /// </summary>
        static int LostMix(string[] args)
        {
            int from = args.Length > 1 ? int.Parse(args[1]) : 11;
            int to = args.Length > 2 ? int.Parse(args[2]) : 21;
            int seeds = args.Length > 3 ? int.Parse(args[3]) : 4;
            float delay = args.Length > 4 ? float.Parse(args[4], CultureInfo.InvariantCulture) : 0.6f;
            const float dt = 0.05f;

            GameConfig config = GameConfig.CreateDefault();
            var asked = new Dictionary<string, int>();
            var served = new Dictionary<string, int>();
            var lost = new Dictionary<string, int>();
            var made = new Dictionary<string, int>();
            int lostCustomers = 0;
            int multiLost = 0;
            float idle = 0f;
            float total = 0f;

            for (int s = 0; s < seeds; s++)
            {
                var sim = new GameSim(config, KitchenLayout.CreateDefault(), SaveState.NewGame(config, 1000 + s * 77), null);
                var bot = new BotPlayer { reactionDelay = delay };
                sim.Resume();
                var orders = new Dictionary<int, List<string>>();
                int guard = 0;

                while (sim.Day <= to && guard++ < 5000000)
                {
                    if (sim.Phase == Phase.Failed) { sim.RetryAfterFail(); BotPlayer.Shop(sim); sim.FinishClosing(); continue; }
                    if (sim.Phase == Phase.Closing) { BotPlayer.Shop(sim); sim.FinishClosing(); continue; }

                    sim.DismissAllNews();
                    sim.Tick(dt, bot.Decide(sim, dt));
                    bool counting = sim.Day >= from;
                    if (counting && sim.Phase == Phase.Open)
                    {
                        total += dt;
                        if (bot.Current.waiting) idle += dt;
                    }

                    foreach (Customer c in sim.Queue)
                        if (!orders.ContainsKey(c.id)) orders[c.id] = new List<string>(c.order);

                    foreach (GameEvent e in sim.Events)
                    {
                        if (!counting) continue;
                        List<string> order;
                        if (e.type == GameEventType.WorkStarted && e.id != null) Add(made, e.id, 1);
                        if (!orders.TryGetValue(e.customerId, out order)) continue;
                        if (e.type == GameEventType.CustomerServed)
                            foreach (string r in order) { Add(asked, r, 1); Add(served, r, 1); }
                        if (e.type == GameEventType.CustomerLost)
                        {
                            lostCustomers++;
                            if (order.Count > 1) multiLost++;
                            foreach (string r in order) { Add(asked, r, 1); Add(lost, r, 1); }
                        }
                    }
                    sim.Events.Clear();
                }
            }

            Console.WriteLine("Días " + from + "-" + to + ", " + seeds + " partidas, bot con " + delay + " s de demora");
            Console.WriteLine("Clientes perdidos: " + lostCustomers + " (" + multiLost + " con pedido de 2 o más)");
            Console.WriteLine("Tiempo esperando con la tienda abierta: " + (total > 0 ? (100f * idle / total).ToString("0") : "0") + " %");
            Console.WriteLine("Receta      | Pedidos | Entregados | De perdidos | Bandejas hechas");
            foreach (RecipeDef recipe in config.EnabledRecipes())
            {
                int a, sv, l, m;
                asked.TryGetValue(recipe.id, out a);
                served.TryGetValue(recipe.id, out sv);
                lost.TryGetValue(recipe.id, out l);
                made.TryGetValue(recipe.id, out m);
                Console.WriteLine(recipe.id.PadRight(11) + " | " + a.ToString().PadLeft(7) + " | " + sv.ToString().PadLeft(10)
                                  + " | " + l.ToString().PadLeft(11) + " | " + m.ToString().PadLeft(15));
            }
            return 0;
        }

        static void Add(Dictionary<string, int> map, string key, int amount)
        {
            int n;
            map.TryGetValue(key, out n);
            map[key] = n + amount;
        }

        /// <summary>
        /// balance [días] [partidas] [ajustes...]: ajustes opcionales para probar balance sin tocar los datos,
        /// por ejemplo fade=6 faded=0.3 repeat=0.5 late=13 (clientes de los días 11+) bot=normal.
        /// </summary>
        static int Balance(string[] args)
        {
            int days = args.Length > 1 ? int.Parse(args[1]) : 10;
            int seeds = args.Length > 2 ? int.Parse(args[2]) : 5;

            GameConfig config = GameConfig.CreateDefault();
            KitchenLayout layout = KitchenLayout.CreateDefault();
            string onlyBot = null;
            for (int a = 3; a < args.Length; a++)
            {
                string[] kv = args[a].Split('=');
                if (kv.Length != 2) continue;
                float value;
                float.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out value);
                switch (kv[0])
                {
                    case "fade": config.rules.fadeAfterDays = (int)value; break;
                    case "faded": config.rules.fadedRecipeWeight = value; break;
                    case "repeat": config.rules.repeatItemChance = value; break;
                    case "extra": config.rules.extraItemChance = value; break;
                    case "patience":
                        foreach (DayDef d in config.days) if (d.day >= 6) d.normalPatience = value;
                        break;
                    case "late":
                        foreach (DayDef d in config.days) if (d.day >= 11) d.customers = (int)value;
                        break;
                    case "bot": onlyBot = kv[1]; break;
                    case "room": Advisor.SpeculationRoom = (int)value; break;
                    case "missing": Advisor.SpeculationMissing = value; break;
                    case "vitrina": config.rules.vitrinaCapacity = (int)value; break;
                }
                Console.WriteLine("ajuste: " + args[a]);
            }

            float[] delays = { 0f, 0.6f, 1.2f };
            string[] names = { "experto (sin demora)", "normal (0.6 s por decisión)", "novato (1.2 s por decisión)" };
            string[] keys = { "experto", "normal", "novato" };

            for (int p = 0; p < delays.Length; p++)
            {
                if (onlyBot != null && onlyBot != keys[p]) continue;
                Console.WriteLine("=== Bot " + names[p] + " ===");
                var earnings = new double[days];
                var lost = new double[days];
                var stars = new double[days];
                var attempts = new double[days];
                var counted = new int[days];

                for (int s = 0; s < seeds; s++)
                {
                    List<BalanceDayReport> reports = BalanceSimulator.Run(config, layout, days, 1000 + s * 77, delays[p]);
                    bool finished = reports.Count == days && reports[reports.Count - 1].passed;
                    if (s == 0 || !finished)
                    {
                        if (!finished) Console.WriteLine("-- Partida " + s + " (semilla " + (1000 + s * 77) + "): no llegó al día " + days);
                        Console.Write(BalanceSimulator.Format(reports));
                    }
                    foreach (BalanceDayReport report in reports)
                    {
                        if (!report.passed || report.day < 1 || report.day > days) continue;
                        int i = report.day - 1;
                        earnings[i] += report.earnings;
                        lost[i] += report.lost;
                        stars[i] += report.stars;
                        attempts[i] += report.attempts;
                        counted[i]++;
                    }
                }

                Console.WriteLine("Promedio de " + seeds + " partidas:");
                Console.WriteLine("Día | Superado | Ganancia | Perdidos | Estrellas | Intentos");
                for (int i = 0; i < days; i++)
                {
                    if (counted[i] == 0)
                    {
                        Console.WriteLine((i + 1).ToString().PadLeft(3) + " |      0/" + seeds);
                        continue;
                    }
                    Console.WriteLine(
                        (i + 1).ToString().PadLeft(3) + " | " +
                        (counted[i] + "/" + seeds).PadLeft(8) + " | " +
                        (earnings[i] / counted[i]).ToString("0.0").PadLeft(8) + " | " +
                        (lost[i] / counted[i]).ToString("0.0").PadLeft(8) + " | " +
                        (stars[i] / counted[i]).ToString("0.0").PadLeft(9) + " | " +
                        (attempts[i] / counted[i]).ToString("0.0").PadLeft(8));
                }
                Console.WriteLine();
            }
            return 0;
        }
    }
}
