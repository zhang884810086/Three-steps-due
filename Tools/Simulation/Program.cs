using System;
using System.Collections.Generic;
using System.IO;
using SanBuQi.Core;
using SanBuQi.Infrastructure;

namespace SanBuQi.Simulation
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            try
            {
                string root = args.Length > 0 ? args[0] : "Unity/Assets/SanBuQi/Content";
                int seeds = args.Length > 1 ? int.Parse(args[1]) : 4;
                int limit = args.Length > 2 ? int.Parse(args[2]) : 2000;
                if (seeds < 1 || limit < 1) throw new ArgumentException("Seeds and step limit must be positive.");
                ContentLoader.Load(root, out Rules rules);
                Console.WriteLine("map,policy,seed,steps,score,health,collected,settles,cause");
                var catalog = ContentLoader.Read<CatalogData>(Path.Combine(root, "catalog.json"));
                foreach (string id in catalog.enabledMapIds)
                {
                    MapDefinition map = ContentLoader.Read<MapDefinition>(Path.Combine(root, "Maps", id + ".json"));
                    foreach (string policy in new[] { "random", "nearest", "dodge", "settle" })
                        for (int seed = 0; seed < seeds; seed++)
                        {
                            GameState state = GameEngine.CreateGame(map, rules, (ulong)seed);
                            var random = new Pcg32((ulong)seed, 77);
                            while (!state.dead && state.steps < limit)
                            {
                                GameCommand command = Choose(state, policy, ref random);
                                StepResult result = GameEngine.Step(state, command);
                                if (!result.Accepted) throw new InvalidOperationException("Policy returned invalid command.");
                                state = result.State;
                                StateAudit.Validate(state);
                            }
                            Console.WriteLine(string.Join(",", id, policy, seed, state.steps, state.score, state.health,
                                state.collected, state.settles, state.dead ? state.cause : "limit"));
                        }
                }
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        private static GameCommand Choose(GameState state, string policy, ref Pcg32 random)
        {
            List<GameCommand> actions = GameEngine.GetAvailableActions(state);
            if (policy == "random") return actions[random.NextInt(actions.Count)];
            if (policy == "settle" && GameEngine.CanSettle(state)) return GameCommand.Settle;

            if (policy == "dodge" || policy == "settle")
            {
                GameCommand? eat = ImmediateCollect(state, 0);
                if (eat.HasValue) return eat.Value;
                GameCommand? route = SearchForLight(state, 0, 5000);
                if (route.HasValue) return route.Value;
                if (policy == "dodge" && state.hunger >= 12 && state.health >= 2)
                {
                    route = SearchForLight(state, 1, 2000);
                    if (route.HasValue) return route.Value;
                }
                if (GameEngine.CanSettle(state)) return GameCommand.Settle;
            }

            GameCommand best = actions[0];
            double bestCost = double.MaxValue;
            foreach (GameCommand command in actions)
            {
                StepResult result = GameEngine.Step(state, command);
                if (!result.Accepted) continue;
                GameState next = result.State;
                int distance = Distance(next);
                int damage = state.health - next.health;
                double cost = (next.dead ? 100000 : 0) + damage * (policy == "nearest" ? 3 : 100) + distance -
                    (next.collected - state.collected) * 50 + (command == GameCommand.Settle ? 8 : 0);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = command;
                }
            }
            return best;
        }

        private static int Distance(GameState state)
        {
            if (state.lights.Count == 0) return 50;
            int best = int.MaxValue;
            foreach (Cell light in state.lights)
            {
                int value = Math.Abs(light.x - state.position.x) + Math.Abs(light.y - state.position.y);
                if (value < best) best = value;
            }
            return best;
        }

        private static GameCommand? ImmediateCollect(GameState state, int maxDamage)
        {
            foreach (GameCommand command in GameEngine.GetAvailableActions(state))
            {
                if (command == GameCommand.Settle) continue;
                StepResult result = GameEngine.Step(state, command);
                if (!result.Accepted) continue;
                int damage = state.health - result.State.health;
                if (!result.State.dead && damage <= maxDamage && result.State.collected > state.collected)
                    return command;
            }
            return null;
        }

        private sealed class Node
        {
            public GameState state;
            public GameCommand first;
            public int depth;
            public int damage;
            public int priority;
        }

        private static GameCommand? SearchForLight(GameState start, int maxDamage, int budget)
        {
            var frontier = new List<Node>();
            var seen = new HashSet<string>();
            frontier.Add(new Node { state = start, priority = Distance(start) });
            int expanded = 0;
            while (frontier.Count > 0 && expanded++ < budget)
            {
                int bestIndex = 0;
                for (int i = 1; i < frontier.Count; i++)
                    if (frontier[i].priority < frontier[bestIndex].priority) bestIndex = i;
                Node node = frontier[bestIndex];
                frontier.RemoveAt(bestIndex);
                if (node.depth >= 40) continue;
                foreach (GameCommand action in GameEngine.GetAvailableActions(node.state))
                {
                    if (action == GameCommand.Settle) continue;
                    StepResult result = GameEngine.Step(node.state, action);
                    if (!result.Accepted) continue;
                    GameState next = result.State;
                    int damage = node.damage + (node.state.health - next.health);
                    if (next.dead || damage > maxDamage) continue;
                    GameCommand first = node.depth == 0 ? action : node.first;
                    if (next.collected > start.collected) return first;
                    string key = next.position.x + "," + next.position.y + "," + next.lastDirection + "," +
                        string.Join("-", next.queue) + "," + damage;
                    if (!seen.Add(key)) continue;
                    frontier.Add(new Node {
                        state = next, first = first, depth = node.depth + 1, damage = damage,
                        priority = node.depth + 1 + Distance(next) + damage * 8
                    });
                }
            }
            return null;
        }
    }
}
