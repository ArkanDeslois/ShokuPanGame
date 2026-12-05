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

        static int Balance(string[] args)
        {
            int days = args.Length > 1 ? int.Parse(args[1]) : 10;
            int seeds = args.Length > 2 ? int.Parse(args[2]) : 5;

            GameConfig config = GameConfig.CreateDefault();
            KitchenLayout layout = KitchenLayout.CreateDefault();

            float[] delays = { 0f, 0.6f, 1.2f };
            string[] names = { "experto (sin demora)", "normal (0.6 s por decisión)", "novato (1.2 s por decisión)" };

            for (int p = 0; p < delays.Length; p++)
            {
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
