using System;
using SanBuQi.Core;

namespace SanBuQi.Application
{
    public enum TutorialPart { Score, Turn, Repay, Tail, Settle }

    internal sealed class TutorialLesson
    {
        private readonly GameCommand[] setup;
        private readonly GameCommand[] practice;
        public TutorialPart Part { get; }
        public int Step { get; private set; }
        public bool Complete => Step == practice.Length;
        public GameCommand? NextCommand => Complete ? (GameCommand?)null : practice[Step];

        public TutorialLesson(TutorialPart part)
        {
            Part = part;
            (setup, practice) = part switch
            {
                TutorialPart.Score => (Array.Empty<GameCommand>(), new[] { GameCommand.Right }),
                TutorialPart.Turn => (new[] { GameCommand.Right }, new[] { GameCommand.Right, GameCommand.Up }),
                TutorialPart.Repay => (new[] { GameCommand.Up, GameCommand.Left, GameCommand.Down }, new[] { GameCommand.Right }),
                TutorialPart.Tail => (new[] { GameCommand.Right, GameCommand.Up, GameCommand.Left, GameCommand.Right }, new[] { GameCommand.Left }),
                TutorialPart.Settle => (new[] { GameCommand.Up }, new[] { GameCommand.Down, GameCommand.Settle }),
                _ => throw new ArgumentOutOfRangeException(nameof(part))
            };
        }

        public GameState Prepare()
        {
            var map = new MapDefinition {
                id = "tutorial", name = "练习棋盘", start = new Cell(4, 4),
                rows = new[] { ".......", ".......", ".......", "...S...", ".......", ".......", "......." }
            };
            GameState state = GameEngine.CreateGame(map, new Rules { lightCount = 1 }, 1);
            state.lights[0] = Part == TutorialPart.Score ? new Cell(5, 4) : new Cell(7, 7);
            foreach (GameCommand command in setup) state = GameEngine.Step(state, command).State;
            if (Part == TutorialPart.Settle) state.score = state.collected = state.rules.settleCost;
            return state;
        }

        public StepResult Submit(GameState state, GameCommand command)
        {
            if (command != NextCommand) return null;
            StepResult result = GameEngine.Step(state, command);
            bool expectRejection = Part == TutorialPart.Tail;
            if (result.Accepted != expectRejection) Step++;
            return result;
        }
    }
}
