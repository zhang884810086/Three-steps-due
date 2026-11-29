using System;
using System.Collections.Generic;

namespace SanBuQi.Core
{
    public enum Direction { Up, Down, Left, Right }
    public enum GameCommand { Up, Down, Left, Right, Settle }
    public enum EventKind { Moved, Pushed, Collected, Damaged, Spawned, Settled, Ended }

    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int x;
        public int y;
        public Cell(int x, int y) { this.x = x; this.y = y; }
        public bool Equals(Cell other) => x == other.x && y == other.y;
        public override bool Equals(object other) => other is Cell cell && Equals(cell);
        public override int GetHashCode() => unchecked(x * 397 ^ y);
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
    }

    [Serializable]
    public sealed class MapDefinition
    {
        public string id;
        public string name;
        public int version = 1;
        public string difficulty = "standard";  // 难度标签：standard, hard
        public string[] rows;
        public Cell start = new Cell(11, 11);
        public int Width => rows[0].Length;
        public int Height => rows.Length;
        public bool IsOpen(Cell p) => Contains(p) && rows[p.y - 1][p.x - 1] != '#';
        public bool IsSlide(Cell p) => Contains(p) && rows[p.y - 1][p.x - 1] == '~';
        public bool IsHonestHint(Cell p) => Contains(p) && rows[p.y - 1][p.x - 1] == 'o';
        public bool IsFalseHint(Cell p) => Contains(p) && rows[p.y - 1][p.x - 1] == 'x';
        private bool Contains(Cell p) => p.x >= 1 && p.y >= 1 && p.x <= Width && p.y <= Height;
        public MapDefinition Copy() => new MapDefinition {
            id = id, name = name, version = version, difficulty = difficulty, start = start,
            rows = rows == null ? null : (string[])rows.Clone()
        };
    }

    [Serializable]
    public sealed class Rules
    {
        public string version = "rules-v1";
        public int initialHealth = 5;
        public int initialLimit = 3;
        public int maximumLimit = 6;
        public int lightCount = 8;
        public int settleCost = 5;
        public int hungerSteps = 30;
        public int limitEvery = 10;
        public int bonusEvery = 5;
        public int fastAfter = 20;
        public int initialRefreshMs = 500;
        public int fastRefreshMs = 300;
        public int stepMs = 400;
        public int lightStay = 0;
        public int dualRow = 0;
        public Rules Copy() => (Rules)MemberwiseClone();
        public void Validate()
        {
            if (version != "rules-v1" || initialHealth < 1 || initialLimit < 1 ||
                maximumLimit < initialLimit || maximumLimit > 32 || lightCount < 1 ||
                settleCost < 1 || hungerSteps < 1 || limitEvery < 1 || bonusEvery < 1 ||
                fastAfter < 1 || initialRefreshMs < 1 || fastRefreshMs < 1 || stepMs < 1 || lightStay < 0 ||
                dualRow < 0 || dualRow > 1)
                throw new ArgumentException("规则配置无效或版本不兼容。");
        }
    }

    [Serializable]
    public sealed class GameState
    {
        public MapDefinition map;
        public Rules rules;
        public Cell position;
        public int health;
        public int score;
        public int collected;
        public int combo;
        public int bonus;
        public int settles;
        public int hunger;
        public int limit;
        public int steps;
        public long timeMs;
        public int lastDirection = -1;
        // 第一排已经记满之后，又转向了几次。满 6 次才出现第二排。清空箭头后归零。
        public int secondTurns;
        public bool dead;
        public string cause = "";
        public ulong randomState;
        public ulong randomStream;
        public List<Direction> queue = new List<Direction>();
        public List<Direction> secondQueue = new List<Direction>();
        public List<Cell> corners = new List<Cell>();
        public List<Cell> lights = new List<Cell>();
        public List<int> lightAge = new List<int>();
        public List<long> pending = new List<long>();

        public GameState Copy()
        {
            var copy = (GameState)MemberwiseClone();
            copy.map = map.Copy();
            copy.rules = rules.Copy();
            copy.queue = new List<Direction>(queue);
            copy.secondQueue = secondQueue == null ? new List<Direction>() : new List<Direction>(secondQueue);
            copy.corners = new List<Cell>(corners);
            copy.lights = new List<Cell>(lights);
            copy.lightAge = lightAge == null ? new List<int>() : new List<int>(lightAge);
            copy.pending = new List<long>(pending);
            return copy;
        }
    }

    public sealed class GameEvent
    {
        public readonly EventKind Kind;
        public readonly Cell From;
        public readonly Cell To;
        public readonly int Value;
        public GameEvent(EventKind kind, Cell from, Cell to, int value = 0)
        { Kind = kind; From = from; To = to; Value = value; }
    }

    public sealed class StepResult
    {
        public GameState State { get; }
        public bool Accepted { get; }
        public string Reason { get; }
        public IReadOnlyList<GameEvent> Events { get; }
        public StepResult(GameState state, bool accepted, string reason, List<GameEvent> events)
        { State = state; Accepted = accepted; Reason = reason; Events = events.AsReadOnly(); }
    }
}
