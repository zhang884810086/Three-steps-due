using System;
using System.Collections.Generic;

namespace SanBuQi.Core
{
    public static class GameEngine
    {
        public static Cell Offset(Cell cell, Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return new Cell(cell.x, cell.y - 1);
                case Direction.Down: return new Cell(cell.x, cell.y + 1);
                case Direction.Left: return new Cell(cell.x - 1, cell.y);
                case Direction.Right: return new Cell(cell.x + 1, cell.y);
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        public const int SecondRowAfter = 6;

        public static Direction Opposite(Direction direction) => (Direction)((int)direction ^ 1);

        // 第二排在第一排记满后再转向 6 次才出现。旧存档里已经有第二排的，保持显示。
        public static bool SecondRowVisible(GameState state) =>
            state.rules.dualRow > 0 && (state.secondTurns >= SecondRowAfter
                || (state.secondQueue != null && state.secondQueue.Count > 0));

        // 真提示与顶部箭头同向。假提示固定偏开，不会碰巧变成真的。
        public static Direction ShownHint(bool honest, Cell cell, Direction real)
        {
            if (honest) return real;
            return (Direction)(((int)real + 1 + ((cell.x + cell.y) & 1)) & 3);
        }

        public static GameState CreateGame(MapDefinition map, Rules rules, ulong seed)
        {
            rules.Validate();
            MapValidator.Validate(map, rules.lightCount);
            var random = new Pcg32(seed, 54);
            var state = new GameState {
                map = map.Copy(), rules = rules.Copy(), position = map.start,
                health = rules.initialHealth, limit = rules.initialLimit,
                randomState = random.State, randomStream = random.Stream,
                lightAge = new List<int>()
            };
            ScatterSlides(state);
            for (int i = 0; i < rules.lightCount; i++) PlaceLight(state);
            return state;
        }

        public static bool CanSettle(GameState state) => !state.dead && state.queue.Count > 0 &&
            state.score >= state.rules.settleCost && state.corners.Contains(state.position);

        public static string Rejection(GameState state, GameCommand command)
        {
            if (state.dead) return "本局已经结束。";
            if (command < GameCommand.Up || command > GameCommand.Settle) return "操作无效。";
            if (command == GameCommand.Settle)
            {
                if (CanSettle(state)) return "";
                if (state.queue.Count == 0) return "还没有箭头，无法清空。";
                if (state.score < state.rules.settleCost) return "至少需要 " + state.rules.settleCost + " 分才能清空箭头。";
                return "站到标出的格子上才能清空箭头。";
            }
            var direction = (Direction)command;
            bool turn = state.lastDirection != (int)direction;
            bool align = state.queue.Count == state.limit && turn && direction == state.queue[0];
            if (!align && state.queue.Count > 0 && turn && direction == state.queue[state.queue.Count - 1])
                return "不能朝最右边箭头的反方向转弯。";
            return "";
        }

        public static List<GameCommand> GetAvailableActions(GameState state)
        {
            var actions = new List<GameCommand>();
            for (int i = 0; i <= 4; i++)
                if (Rejection(state, (GameCommand)i).Length == 0) actions.Add((GameCommand)i);
            return actions;
        }

        public static StepResult Step(GameState input, GameCommand command) => Step(input, command, false);

        public static StepResult StepLegacyReplay(GameState input, GameCommand command) => Step(input, command, true);

        private static StepResult Step(GameState input, GameCommand command, bool uniformLightSpawn)
        {
            string rejection = Rejection(input, command);
            var events = new List<GameEvent>();
            GameState state = input.Copy();
            if (rejection.Length > 0) return new StepResult(state, false, rejection, events);
            state.steps++;
            int collectedBefore = state.collected;
            if (command == GameCommand.Settle)
            {
                state.score -= state.rules.settleCost;
                state.settles++;
                state.queue.Clear();
                if (state.secondQueue != null) state.secondQueue.Clear();
                state.secondTurns = 0;
                state.lastDirection = -1;
                events.Add(new GameEvent(EventKind.Settled, state.position, state.position));
            }
            else
            {
                PlaceDue(state, events, uniformLightSpawn);
                Cell start = state.position;
                var direction = (Direction)command;
                bool turn = state.lastDirection != (int)direction;
                bool armed = state.queue.Count == state.limit;
                bool align = armed && turn && direction == state.queue[0];
                bool secondLive = SecondRowVisible(state);
                // 这一步看到的箭头，以移动前的队头为准。推的过程中队头会换，条件不能跟着变。
                Direction? shownReal = state.queue.Count == 0 ? (Direction?)null : Opposite(state.queue[0]);
                Segment(state, direction, EventKind.Moved, events, shownReal);
                if (state.dead) return new StepResult(state, true, "", events);
                if (turn && armed && !align)
                {
                    Direction debt = state.queue[0];
                    state.queue.RemoveAt(0);
                    bool second = secondLive && state.secondQueue != null && state.secondQueue.Count == state.limit;
                    Direction extra = default;
                    if (second)
                    {
                        extra = state.secondQueue[0];
                        state.secondQueue.RemoveAt(0);
                    }
                    Segment(state, Opposite(debt), EventKind.Pushed, events, shownReal);
                    if (state.dead) return new StepResult(state, true, "", events);
                    if (second)
                    {
                        Segment(state, Opposite(extra), EventKind.Pushed, events, shownReal);
                        if (state.dead) return new StepResult(state, true, "", events);
                    }
                }
                if (turn && !align)
                {
                    state.queue.Add(direction);
                    if (state.rules.dualRow > 0)
                    {
                        if (state.secondQueue == null) state.secondQueue = new List<Direction>();
                        if (secondLive)
                            state.secondQueue.Add(PickSecond(state));
                        else if (armed)
                            state.secondTurns = Math.Min(SecondRowAfter, state.secondTurns + 1);
                    }
                    state.corners.Add(start);
                }
                state.lastDirection = (int)direction;
            }
            state.limit = Math.Min(state.rules.maximumLimit,
                state.rules.initialLimit + state.collected / state.rules.limitEvery);
            while (state.corners.Count > state.limit) state.corners.RemoveAt(0);
            if (!state.dead) AgeLights(state);
            if (state.collected == collectedBefore)
            {
                state.hunger++;
                if (state.hunger >= state.rules.hungerSteps)
                {
                    state.hunger = 0;
                    Damage(state, "连续 " + state.rules.hungerSteps + " 次没吃到光点", events);
                }
            }
            state.timeMs += state.rules.stepMs;
            return new StepResult(state, true, "", events);
        }

        private static Direction PickSecond(GameState state)
        {
            int forbidden = state.secondQueue.Count == 0 ? -1 : (int)state.secondQueue[state.secondQueue.Count - 1];
            var random = new Pcg32 { State = state.randomState, Stream = state.randomStream };
            int roll = random.NextInt(forbidden < 0 ? 4 : 3);
            state.randomState = random.State;
            if (forbidden < 0) return (Direction)roll;
            return (Direction)(roll >= forbidden ? roll + 1 : roll);
        }

        private static void Segment(GameState state, Direction direction, EventKind kind, List<GameEvent> events, Direction? shownReal)
            => Move(state, direction, kind, events, false, shownReal);

        private static void Move(GameState state, Direction direction, EventKind kind, List<GameEvent> events, bool slid, Direction? shownReal)
        {
            Cell target = Offset(state.position, direction);
            if (!state.map.IsOpen(target))
            {
                state.combo = 0;
                Damage(state, "撞墙", events, target);
                return;
            }
            events.Add(new GameEvent(kind, state.position, target));
            state.position = target;
            Collect(state, target, events);
            CollectHint(state, target, direction, shownReal, events);
            if (state.dead || slid || !state.map.IsSlide(state.position)) return;
            Move(state, direction, kind, events, true, shownReal);
        }

        // 菱形格是条件光点。顺着该格当前画出的箭头走进去才吃掉，方向不对就只是经过。
        private static void CollectHint(GameState state, Cell target, Direction direction, Direction? shownReal, List<GameEvent> events)
        {
            bool honest = state.map.IsHonestHint(target);
            if ((!honest && !state.map.IsFalseHint(target)) || !shownReal.HasValue) return;
            if (direction != ShownHint(honest, target, shownReal.Value)) return;
            char[] row = state.map.rows[target.y - 1].ToCharArray();
            row[target.x - 1] = '.';
            state.map.rows[target.y - 1] = new string(row);
            Award(state, target, events, false);
        }

        private static void Collect(GameState state, Cell target, List<GameEvent> events)
        {
            int index = state.lights.IndexOf(target);
            if (index < 0) return;
            state.lights.RemoveAt(index);
            if (state.lightAge != null && index < state.lightAge.Count) state.lightAge.RemoveAt(index);
            Award(state, target, events, true);
        }

        private static void Award(GameState state, Cell target, List<GameEvent> events, bool respawn)
        {
            state.collected++;
            state.combo++;
            state.score++;
            state.hunger = 0;
            int awarded = 1;
            if (state.combo % state.rules.bonusEvery == 0)
            {
                state.bonus++;
                state.score++;
                awarded++;
            }
            if (respawn)
            {
                int interval = state.collected >= state.rules.fastAfter ? state.rules.fastRefreshMs : state.rules.initialRefreshMs;
                state.pending.Add(state.timeMs + interval);
            }
            events.Add(new GameEvent(EventKind.Collected, target, target, awarded));
        }

        private static void AgeLights(GameState state)
        {
            if (state.rules.lightStay < 1 || state.lights.Count == 0) return;
            if (state.lightAge == null) state.lightAge = new List<int>();
            while (state.lightAge.Count < state.lights.Count) state.lightAge.Add(0);
            if (state.lightAge.Count > state.lights.Count)
                state.lightAge.RemoveRange(state.lights.Count, state.lightAge.Count - state.lights.Count);
            int pending = state.lights.Count;
            for (int i = 0; i < pending;)
            {
                int age = state.lightAge[i] + 1;
                if (age < state.rules.lightStay) { state.lightAge[i] = age; i++; continue; }
                Cell previous = state.lights[i];
                state.lights.RemoveAt(i);
                state.lightAge.RemoveAt(i);
                pending--;
                if (!PlaceLight(state).HasValue)
                {
                    state.lights.Insert(i, previous);
                    state.lightAge.Insert(i, 0);
                    pending++;
                    i++;
                }
            }
        }

        private static void Damage(GameState state, string cause, List<GameEvent> events)
            => Damage(state, cause, events, state.position);

        private static void Damage(GameState state, string cause, List<GameEvent> events, Cell blocked)
        {
            state.health--;
            events.Add(new GameEvent(EventKind.Damaged, state.position, blocked, state.health));
            if (state.health > 0) return;
            state.dead = true;
            state.cause = cause;
            events.Add(new GameEvent(EventKind.Ended, state.position, state.position));
        }

        private static void PlaceDue(GameState state, List<GameEvent> events, bool uniformLightSpawn)
        {
            for (int i = 0; i < state.pending.Count;)
            {
                if (state.pending[i] > state.timeMs) { i++; continue; }
                Cell? placed = PlaceLight(state, uniformLightSpawn);
                if (!placed.HasValue) { i++; continue; }
                state.pending.RemoveAt(i);
                events.Add(new GameEvent(EventKind.Spawned, placed.Value, placed.Value));
            }
        }

        // 以该格为中心看 5×5。空地不超过一半就是窄路，生成权重 2；更空旷的格子权重 1。
        public static int LightWeight(MapDefinition map, Cell cell)
        {
            int open = 0;
            int window = 0;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    var near = new Cell(cell.x + dx, cell.y + dy);
                    if (near.x < 1 || near.y < 1 || near.x > map.Width || near.y > map.Height) continue;
                    window++;
                    if (map.IsOpen(near)) open++;
                }
            return window > 0 && open * 2 <= window ? 2 : 1;
        }

        // 本局把地图上的滑格重抽到其他空地，数量不变。起点和地上提示留在原处。没有滑格时不消耗随机数。
        private static void ScatterSlides(GameState state)
        {
            MapDefinition map = state.map;
            var rows = new char[map.Height][];
            int count = 0;
            for (int y = 0; y < map.Height; y++)
            {
                rows[y] = map.rows[y].ToCharArray();
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == '~') { count++; rows[y][x] = '.'; }
            }
            if (count == 0) return;
            var spots = new List<Cell>();
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x] == '.') spots.Add(new Cell(x + 1, y + 1));
            int place = Math.Min(count, spots.Count);
            if (place == 0) return;
            var random = new Pcg32 { State = state.randomState, Stream = state.randomStream };
            for (int i = 0; i < place; i++)
            {
                int pick = i + random.NextInt(spots.Count - i);
                Cell held = spots[i];
                spots[i] = spots[pick];
                spots[pick] = held;
                rows[spots[i].y - 1][spots[i].x - 1] = '~';
            }
            state.randomState = random.State;
            for (int y = 0; y < map.Height; y++) map.rows[y] = new string(rows[y]);
        }

        private static Cell? PlaceLight(GameState state, bool uniformLightSpawn = false)
        {
            var candidates = new List<Cell>();
            var weights = new List<int>();
            int total = 0;
            for (int y = 1; y <= state.map.Height; y++)
                for (int x = 1; x <= state.map.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (!state.map.IsOpen(cell) || cell == state.position || state.lights.Contains(cell)) continue;
                    int weight = uniformLightSpawn ? 1 : LightWeight(state.map, cell);
                    candidates.Add(cell);
                    weights.Add(weight);
                    total += weight;
                }
            if (candidates.Count == 0) return null;
            var random = new Pcg32 { State = state.randomState, Stream = state.randomStream };
            int roll = random.NextInt(total);
            state.randomState = random.State;
            int cursor = 0;
            Cell result = candidates[0];
            for (int i = 0; i < candidates.Count; i++)
            {
                cursor += weights[i];
                if (roll < cursor) { result = candidates[i]; break; }
            }
            state.lights.Add(result);
            if (state.lightAge == null) state.lightAge = new List<int>();
            state.lightAge.Add(0);
            return result;
        }
    }
}
