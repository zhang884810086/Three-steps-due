using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

namespace SanBuQi.Core
{
    public static class StateAudit
    {
        public static void Validate(GameState state)
        {
            if (state == null || state.rules == null) throw new InvalidDataException("对局缺少规则。");
            state.rules.Validate();
            MapValidator.Validate(state.map, state.rules.lightCount);
            if (state.queue == null || state.corners == null || state.lights == null || state.pending == null)
                throw new InvalidDataException("对局数据不完整。");
            if (!state.map.IsOpen(state.position) || state.health < 0 || state.health > state.rules.initialHealth ||
                state.dead != (state.health == 0) || state.collected < 0 || state.combo < 0 ||
                state.combo > state.collected || state.bonus < 0 || state.bonus > state.collected / state.rules.bonusEvery ||
                state.settles < 0 || state.steps < 0 || state.timeMs < 0 || state.score < 0 ||
                state.score != (long)state.collected + state.bonus - (long)state.rules.settleCost * state.settles ||
                state.hunger < 0 || state.hunger >= state.rules.hungerSteps || state.lastDirection < -1 || state.lastDirection > 3 ||
                state.limit < state.rules.initialLimit || state.limit > state.rules.maximumLimit ||
                state.queue.Count > state.limit || state.corners.Count > state.limit || (state.randomStream & 1) == 0)
                throw new InvalidDataException("对局状态违反规则约束。");
            if (!state.dead && state.limit != Math.Min(state.rules.maximumLimit,
                state.rules.initialLimit + state.collected / state.rules.limitEvery))
                throw new InvalidDataException("能记的方向数量不对。");
            for (int i = 0; i < state.queue.Count; i++)
                if ((int)state.queue[i] < 0 || (int)state.queue[i] > 3 || (i > 0 && state.queue[i] == state.queue[i - 1]))
                    throw new InvalidDataException("记下的方向无效。");
            if (state.queue.Count > 0 && state.lastDirection < 0) throw new InvalidDataException("方向记录缺失。");
            if (state.rules.dualRow > 0)
            {
                if (state.secondQueue == null || state.secondTurns < 0 || state.secondTurns > GameEngine.SecondRowAfter)
                    throw new InvalidDataException("第二排出现进度无效。");
                if (state.secondTurns < GameEngine.SecondRowAfter && state.secondQueue.Count > 0
                    && state.secondQueue.Count != state.queue.Count)
                    throw new InvalidDataException("第二排还没出现，不该有方向。");
                if (state.secondQueue.Count > state.limit)
                    throw new InvalidDataException("第二排方向太多。");
                for (int i = 0; i < state.secondQueue.Count; i++)
                    if ((int)state.secondQueue[i] < 0 || (int)state.secondQueue[i] > 3 ||
                        (i > 0 && state.secondQueue[i] == state.secondQueue[i - 1]))
                        throw new InvalidDataException("第二排方向无效。");
            }
            else if ((state.secondQueue != null && state.secondQueue.Count > 0) || state.secondTurns != 0)
                throw new InvalidDataException("这局不该有第二排方向。");
            if (state.lights.Count + state.pending.Count != state.rules.lightCount ||
                new HashSet<Cell>(state.lights).Count != state.lights.Count)
                throw new InvalidDataException("光点数量不一致。");
            foreach (Cell cell in state.lights)
                if (!state.map.IsOpen(cell) || cell == state.position) throw new InvalidDataException("光点位置无效。");
            if (state.rules.lightStay > 0)
            {
                if (state.lightAge == null || state.lightAge.Count != state.lights.Count)
                    throw new InvalidDataException("光点停留时间不一致。");
                foreach (int age in state.lightAge)
                    if (age < 0 || age >= state.rules.lightStay) throw new InvalidDataException("光点停留时间无效。");
            }
            foreach (Cell cell in state.corners)
                if (!state.map.IsOpen(cell)) throw new InvalidDataException("拐角位置无效。");
            foreach (long due in state.pending)
                if (due < 0) throw new InvalidDataException("刷新时间无效。");
        }

        public static string Fingerprint(GameState state)
        {
            using (var stream = new MemoryStream())
            {
                using (var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true))
                {
                    writer.Write(state.map.id); writer.Write(state.map.version); writer.Write(state.map.name);
                    writer.Write(state.map.rows.Length);
                    foreach (string row in state.map.rows) writer.Write(row);
                    WriteCell(writer, state.map.start);
                    Rules rules = state.rules;
                    writer.Write(rules.version);
                    foreach (int value in new[] { rules.initialHealth, rules.initialLimit, rules.maximumLimit,
                        rules.lightCount, rules.settleCost, rules.hungerSteps, rules.limitEvery, rules.bonusEvery,
                        rules.fastAfter, rules.initialRefreshMs, rules.fastRefreshMs, rules.stepMs }) writer.Write(value);
                    WriteCell(writer, state.position);
                    foreach (int value in new[] { state.health, state.score, state.collected, state.combo,
                        state.bonus, state.settles, state.hunger, state.limit, state.steps, state.lastDirection }) writer.Write(value);
                    writer.Write(state.timeMs); writer.Write(state.dead); writer.Write(state.cause ?? "");
                    writer.Write(state.randomState); writer.Write(state.randomStream);
                    writer.Write(state.queue.Count);
                    foreach (Direction direction in state.queue) writer.Write((int)direction);
                    writer.Write(state.corners.Count);
                    foreach (Cell cell in state.corners) WriteCell(writer, cell);
                    writer.Write(state.lights.Count);
                    foreach (Cell cell in state.lights) WriteCell(writer, cell);
                    writer.Write(state.pending.Count);
                    foreach (long due in state.pending) writer.Write(due);
                }
                using (SHA256 hash = SHA256.Create())
                    return BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-", "").ToLowerInvariant();
            }
        }

        private static void WriteCell(BinaryWriter writer, Cell cell) { writer.Write(cell.x); writer.Write(cell.y); }
    }
}
