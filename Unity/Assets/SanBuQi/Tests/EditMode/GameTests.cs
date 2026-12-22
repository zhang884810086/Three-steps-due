using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SanBuQi.Application;
using SanBuQi.Core;
using SanBuQi.Infrastructure;

namespace SanBuQi.Tests
{
    public sealed class GameTests
    {
        private string directory;
        [SetUp] public void Setup() { directory = Path.Combine(Path.GetTempPath(), "SanBuQiTests-" + Guid.NewGuid().ToString("N")); }
        [TearDown] public void Cleanup() { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        private static MapDefinition OpenMap(string id = "open")
        {
            var rows = new string[21]; for (int y = 0; y < 21; y++) rows[y] = new string('.', 21);
            rows[10] = "..........S..........";
            return new MapDefinition { id = id, name = id, rows = rows };
        }
        private static GameState State()
        {
            GameState state = GameEngine.CreateGame(OpenMap(), new Rules(), 42);
            state.lights.Clear(); state.pending.Clear();
            for (int i = 0; i < 8; i++) state.lights.Add(new Cell(i + 1, 1));
            return state;
        }
        private static GameState Armed()
        {
            GameState state = State();
            state.queue.AddRange(new[] { Direction.Up, Direction.Right, Direction.Left });
            state.lastDirection = (int)Direction.Left; return state;
        }
        private GameSession Session(IGameRepository repository, ulong seed = 42)
        {
            var rules = new Rules();
            return new GameSession(new MapCatalog(new[] { OpenMap("a"), OpenMap("b") }, rules), rules, repository, seed);
        }

        [Test] public void PieceSettingsPreserveOldIdsAndAllSevenSelections()
        {
            var store = new SettingsRepository(directory);
            var pieces = new[] { PieceAppearance.Default, PieceAppearance.Jade, PieceAppearance.Chalcedony,
                PieceAppearance.Amethyst, PieceAppearance.Frost, PieceAppearance.Phoenix, PieceAppearance.MoonDragon };
            for (int index = 0; index < pieces.Length; index++)
            {
                Assert.AreEqual(index, (int)pieces[index]);
                store.Save(new PlayerSettings { pieceAppearance = pieces[index], uiTheme = "warm" });
                var saved = store.Load();
                Assert.AreEqual(pieces[index], saved.pieceAppearance);
                Assert.AreEqual("warm", saved.uiTheme);
            }
            store.Save(new PlayerSettings { pieceAppearance = (PieceAppearance)999 });
            Assert.AreEqual(PieceAppearance.Default, store.Load().pieceAppearance);
        }

        [Test] public void ZoomDefaultsToOverviewAndKeepsTheEquippedPiece()
        {
            var store = new SettingsRepository(directory);
            Assert.AreEqual(1, store.Load().boardZoom);
            var settings = new PlayerSettings { pieceAppearance = PieceAppearance.MoonDragon };
            Assert.AreEqual(3, PlayerSettings.MaxBoardZoom);
            foreach (var (level, expected) in new[] { (2, 2), (3, 3), (4, 3), (1, 1), (0, 1), (-1, 1), (5, 1) })
            {
                settings.boardZoom = level;
                store.Save(settings);
                var loaded = new SettingsRepository(directory).Load();
                Assert.AreEqual(expected, loaded.boardZoom);
                Assert.AreEqual(PieceAppearance.MoonDragon, loaded.pieceAppearance);
            }
        }

        [Test] public void BundleVersionFollowsVersionJson()
        {
            Assert.AreEqual("1.0.0", BundleVersion.FromJson("{\"major\":1,\"minor\":0,\"patch\":0,\"label\":\"release\"}"));
            Assert.AreEqual("1.2.3-beta1", BundleVersion.FromJson("{\"major\":1,\"minor\":2,\"patch\":3,\"label\":\"beta1\"}"));
            Assert.Throws<FormatException>(() => BundleVersion.FromJson("{\"major\":-1,\"minor\":0,\"patch\":0}"));
            string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "version.json"));
            Assert.AreEqual("1.0.0", BundleVersion.Read(path));
            string configPath = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "build-config.json"));
            string config = File.ReadAllText(configPath);
            StringAssert.Contains("\"scriptingBackend\": \"Mono2x\"", config);
            StringAssert.Contains("\"stripEngineCode\": false", config);
            StringAssert.Contains("Assets/SanBuQi/Scenes/Replay.unity", config);
            StringAssert.Contains("Assets/SanBuQi/Scenes/Ranks.unity", config);
        }
        [Test] public void PcgMatchesReferenceVector()
        {
            var random = new Pcg32(42, 54);
            Assert.AreEqual(0xa15c02b7u, random.Next()); Assert.AreEqual(0x7b47f409u, random.Next());
        }
        [Test] public void StraightLineFreezesDebt()
        {
            GameState state = State();
            for (int i = 0; i < 5; i++) state = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual(new Cell(16, 11), state.position); Assert.AreEqual(1, state.queue.Count);
            Assert.AreEqual(1, state.corners.Count); StateAudit.Validate(state);
        }
        [Test] public void FullTurnWalksBeforePush()
        {
            GameState state = Armed();
            StepResult result = GameEngine.Step(state, GameCommand.Right);
            Assert.AreEqual(new Cell(12, 12), result.State.position);
            Assert.AreEqual(EventKind.Moved, result.Events[0].Kind); Assert.AreEqual(EventKind.Pushed, result.Events[1].Kind);
            CollectionAssert.AreEqual(new[] { Direction.Right, Direction.Left, Direction.Right }, result.State.queue);
            Assert.AreEqual(new Cell(11, 11), result.State.corners[0]);
        }
        [Test] public void AlignDoesNotRotateOrRecordCorner()
        {
            GameState state = Armed(); GameState next = GameEngine.Step(state, GameCommand.Up).State;
            Assert.AreEqual(new Cell(11, 10), next.position); CollectionAssert.AreEqual(state.queue, next.queue);
            Assert.AreEqual(0, next.corners.Count); Assert.AreEqual((int)Direction.Up, next.lastDirection);
        }
        [Test] public void AlignWinsWhenHeadEqualsTail()
        {
            GameState state = Armed(); state.queue = new List<Direction> { Direction.Up, Direction.Right, Direction.Up };
            state.lastDirection = (int)Direction.Right;
            Assert.IsTrue(GameEngine.Step(state, GameCommand.Up).Accepted);
        }
        [Test] public void InvalidTailDoesNotRefreshOrConsumeRandom()
        {
            GameState state = Armed(); state.lastDirection = (int)Direction.Up;
            state.lights.RemoveAt(0); state.pending.Add(0);
            string before = StateAudit.Fingerprint(state);
            StepResult result = GameEngine.Step(state, GameCommand.Left);
            Assert.IsFalse(result.Accepted); Assert.AreEqual(before, StateAudit.Fingerprint(result.State));
            Assert.AreEqual(before, StateAudit.Fingerprint(state));
        }
        [Test] public void StepDoesNotMutateInputOrShareCollections()
        {
            GameState state = State(); string before = StateAudit.Fingerprint(state);
            GameState after = GameEngine.Step(state, GameCommand.Right).State;
            after.map.rows[0] = new string('#', 21); after.rules.initialHealth = 10; after.lights.Clear();
            Assert.AreEqual(before, StateAudit.Fingerprint(state));
        }
        [Test] public void FatalWalkCancelsPushAndPreservesDirection()
        {
            GameState state = Armed(); state.position = new Cell(21, 11); state.health = 1;
            GameState after = GameEngine.Step(state, GameCommand.Right).State;
            Assert.IsTrue(after.dead); Assert.AreEqual(3, after.queue.Count); Assert.AreEqual(0, after.timeMs);
            Assert.AreEqual(state.lastDirection, after.lastDirection); Assert.AreEqual(1, after.steps);
        }
        [Test] public void FatalPushRemovesOnlyHead()
        {
            GameState state = Armed(); state.position = new Cell(11, 21); state.health = 1;
            GameState after = GameEngine.Step(state, GameCommand.Right).State;
            Assert.IsTrue(after.dead); Assert.AreEqual(new Cell(12, 21), after.position);
            CollectionAssert.AreEqual(new[] { Direction.Right, Direction.Left }, after.queue);
            Assert.AreEqual(0, after.corners.Count);
        }
        [Test] public void WallDamagePointsAtTheBlockedCell()
        {
            GameState state = State();
            state.position = new Cell(21, 11);
            StepResult result = GameEngine.Step(state, GameCommand.Right);
            GameEvent hit = result.Events[0];
            Assert.AreEqual(EventKind.Damaged, hit.Kind);
            Assert.AreEqual(new Cell(21, 11), hit.From);
            Assert.AreEqual(new Cell(22, 11), hit.To);
        }
        [Test] public void HungerDamageStaysOnTheSameCell()
        {
            GameState state = State();
            state.hunger = 29;
            StepResult result = GameEngine.Step(state, GameCommand.Right);
            GameEvent hit = null;
            foreach (GameEvent entry in result.Events)
                if (entry.Kind == EventKind.Damaged) hit = entry;
            Assert.AreEqual(result.State.position, hit.From);
            Assert.AreEqual(hit.From, hit.To);
        }
        [Test] public void BothSegmentsCanDamage()
        {
            GameState state = Armed(); state.position = new Cell(21, 21);
            Assert.AreEqual(3, GameEngine.Step(state, GameCommand.Right).State.health);
        }
        [Test] public void HungerDoesNotResetCombo()
        {
            GameState state = State(); state.hunger = 29; state.combo = state.collected = state.score = 2;
            GameState after = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual(4, after.health); Assert.AreEqual(2, after.combo); Assert.AreEqual(0, after.hunger);
        }
        [Test] public void CollisionAndHungerCanBothDamage()
        {
            GameState state = State(); state.position = new Cell(21, 11); state.hunger = 29;
            Assert.AreEqual(3, GameEngine.Step(state, GameCommand.Right).State.health);
        }
        [Test] public void SettleCostsScoreAndKeepsCornersWithoutRefreshing()
        {
            GameState state = Armed(); state.corners.Add(state.position); state.score = state.collected = 5;
            state.lights.RemoveAt(0); state.pending.Add(0);
            GameState after = GameEngine.Step(state, GameCommand.Settle).State;
            Assert.AreEqual(0, after.score); Assert.AreEqual(0, after.queue.Count); Assert.AreEqual(-1, after.lastDirection);
            Assert.AreEqual(1, after.corners.Count); Assert.AreEqual(1, after.pending.Count); Assert.AreEqual(400, after.timeMs);
            Assert.IsFalse(GameEngine.Step(after, GameCommand.Settle).Accepted);
        }
        [Test] public void TwoCollectionsAwardBonusAndGrowLimitAtEnd()
        {
            GameState state = Armed(); state.collected = state.score = 9; state.combo = 4;
            state.lights[0] = new Cell(12, 11); state.lights[1] = new Cell(12, 12);
            GameState after = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual(11, after.collected); Assert.AreEqual(12, after.score); Assert.AreEqual(6, after.combo);
            Assert.AreEqual(4, after.limit); Assert.AreEqual(3, after.queue.Count); Assert.AreEqual(2, after.pending.Count);
            StateAudit.Validate(after);
        }
        [TestCase(19)] [TestCase(39)] [TestCase(59)]
        public void TwentiethAndLaterLightsUseFastRefresh(int collected)
        {
            GameState state = State(); state.collected = state.score = collected; state.lights[0] = new Cell(12, 11);
            GameState after = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual(300, after.pending[0]); Assert.LessOrEqual(after.limit, 6);
        }
        [Test] public void DueLightsStayUniqueAndPreserveTotal()
        {
            GameState state = State(); state.lights.Clear();
            for (int i = 0; i < 8; i++) state.pending.Add(0);
            GameState after = GameEngine.Step(state, GameCommand.Right).State;
            StateAudit.Validate(after); Assert.AreEqual(8, after.lights.Count + after.pending.Count);
        }
        [Test] public void DeadGameRejectsFurtherCommands()
        {
            GameState state = State(); state.health = 0; state.dead = true;
            Assert.IsFalse(GameEngine.Step(state, GameCommand.Right).Accepted);
        }
        [Test] public void EmptyCatalogFailsClearly() => Assert.Throws<ArgumentException>(() => new MapCatalog(Array.Empty<MapDefinition>(), new Rules()));
        [Test] public void DuplicateIdsAreRejected() => Assert.Throws<ArgumentException>(() => new MapCatalog(new[] { OpenMap(), OpenMap() }, new Rules()));
        [Test] public void RandomCatalogOnlyChoosesEnabledMapsAndAllowsRepeats()
        {
            var random = new Pcg32(7, 11); var catalog = new MapCatalog(new[] { OpenMap("a"), OpenMap("b") }, new Rules());
            var counts = new Dictionary<string, int> { ["a"] = 0, ["b"] = 0 };
            bool repeated = false; string previous = "";
            for (int i = 0; i < 1000; i++) { string id = catalog.Select(ref random).id; counts[id]++; repeated |= id == previous; previous = id; }
            Assert.IsTrue(repeated); Assert.That(counts["a"], Is.InRange(400, 600)); Assert.That(counts["b"], Is.InRange(400, 600));
        }
        [Test] public void OfficialMapsPassValidationAndRandomSequences()
        {
            string root = Path.Combine(UnityEngine.Application.dataPath, "SanBuQi/Content");
            ContentLoader.Load(root, out Rules rules);
            foreach (string path in Directory.GetFiles(Path.Combine(root, "Maps"), "*.json"))
            {
                MapDefinition map = ContentLoader.Read<MapDefinition>(path); MapValidator.Validate(map, rules.lightCount, true);
                for (ulong seed = 0; seed < 20; seed++)
                {
                    GameState state = GameEngine.CreateGame(map, rules, seed);
                    var random = new Pcg32(seed, 13);
                    for (int step = 0; step < 400 && !state.dead; step++)
                    {
                        state = GameEngine.Step(state, (GameCommand)random.NextInt(5)).State; StateAudit.Validate(state);
                    }
                }
            }
        }
        [Test] public void CorruptPrimaryRecoversBackupAndPreservesItOnNextSave()
        {
            var store = new AtomicJsonStore(directory);
            store.Save("value.json", 1, value => Assert.Greater(value, 0));
            store.Save("value.json", 2, value => Assert.Greater(value, 0));
            File.WriteAllText(Path.Combine(directory, "value.json"), "broken");
            Assert.AreEqual(1, store.Load<int>("value.json", value => Assert.Greater(value, 0)));
            store.Save("value.json", 3, value => Assert.Greater(value, 0));
            File.WriteAllText(Path.Combine(directory, "value.json"), "broken again");
            Assert.AreEqual(1, store.Load<int>("value.json", value => Assert.Greater(value, 0)));
        }
        [Test] public void SlideMovesOneExtraCellAndStopsAtAWall()
        {
            GameState state = GameEngine.CreateGame(OpenMap(), new Rules(), 1);
            state.lights.Clear(); state.pending.Clear();
            Paint(state, 12, 11, '~');
            Assert.AreEqual(new Cell(13, 11), GameEngine.Step(state, GameCommand.Right).State.position);

            state = GameEngine.CreateGame(OpenMap(), new Rules { initialHealth = 5 }, 1);
            state.lights.Clear(); state.pending.Clear();
            Paint(state, 21, 11, '~');
            state.position = new Cell(20, 11);
            GameState hit = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual(new Cell(21, 11), hit.position);
            Assert.AreEqual(4, hit.health);
        }
        [Test] public void SlidesMoveEachGameButKeepCountAndSpecials()
        {
            var rows = new string[21];
            for (int y = 0; y < 21; y++) rows[y] = new string('.', 21);
            rows[4] = "....~...............x";
            rows[10] = ".....~....S....o.....";
            rows[16] = "~....................";
            var map = new MapDefinition { id = "slides", name = "滑格", rows = rows };
            string authored = string.Join("\n", map.rows);
            GameState first = GameEngine.CreateGame(map, new Rules(), 11);
            GameState again = GameEngine.CreateGame(map, new Rules(), 11);
            Assert.AreEqual(string.Join("\n", first.map.rows), string.Join("\n", again.map.rows));
            Assert.AreEqual(authored, string.Join("\n", map.rows));
            Assert.AreEqual(3, CountChar(first, '~'));
            Assert.AreEqual('S', first.map.rows[10][10]);
            Assert.AreEqual('o', first.map.rows[10][15]);
            Assert.AreEqual('x', first.map.rows[4][20]);
            bool moved = false;
            for (ulong seed = 12; seed < 24 && !moved; seed++)
                moved = string.Join("\n", GameEngine.CreateGame(map, new Rules(), seed).map.rows) != string.Join("\n", first.map.rows);
            Assert.IsTrue(moved);
            StateAudit.Validate(first);
        }
        [Test] public void OpenGroundKeepsUniformLightPlacement()
        {
            MapDefinition map = OpenMap();
            GameState state = GameEngine.CreateGame(map, new Rules { lightCount = 1 }, 42);
            var candidates = new List<Cell>();
            for (int y = 1; y <= map.Height; y++)
                for (int x = 1; x <= map.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (map.IsOpen(cell) && cell != map.start) candidates.Add(cell);
                }
            var random = new Pcg32(42, 54);
            Assert.AreEqual(candidates[random.NextInt(candidates.Count)], state.lights[0]);
        }
        [Test] public void NarrowCellsAreTwiceAsLikelyToReceiveALight()
        {
            var rows = new[] {
                "###########",
                "#.........#",
                "#....S....#",
                "#.........#",
                "#####.#####",
                "#####.#####",
                "#####.#####",
                "#####.#####",
                "#####.#####",
                "###########"
            };
            var map = new MapDefinition { id = "mix", name = "宽窄", rows = rows, start = new Cell(6, 3) };
            var narrow = new Cell(6, 8);
            var open = new Cell(6, 2);
            Assert.AreEqual(2, GameEngine.LightWeight(map, narrow));
            Assert.AreEqual(1, GameEngine.LightWeight(map, open));
            var rules = new Rules { lightCount = 1 };
            int narrowHits = 0, openHits = 0;
            for (ulong seed = 0; seed < 8000; seed++)
            {
                Cell light = GameEngine.CreateGame(map, rules, seed).lights[0];
                if (light == narrow) narrowHits++;
                else if (light == open) openHits++;
            }
            Assert.Greater(openHits, 0);
            Assert.That((double)narrowHits / openHits, Is.InRange(1.6, 2.5));
        }
        private static void Paint(GameState state, int x, int y, char tile)
        {
            char[] row = state.map.rows[y - 1].ToCharArray();
            row[x - 1] = tile;
            state.map.rows[y - 1] = new string(row);
        }
        private static int CountChar(GameState state, char tile)
        {
            int count = 0;
            foreach (string row in state.map.rows)
                foreach (char cell in row) if (cell == tile) count++;
            return count;
        }
        // 这里的 10 是测试自己写入的停留值，用来检查「满 N-1 步还在、第 N 步重抽」。困难和极限的参数是 20。
        [Test] public void CustomLightStayOfTenRelocatesOnThatStep()
        {
            Assert.AreEqual(20, GameRules.Hard.LightStay);
            Assert.AreEqual(20, GameRules.Extreme.LightStay);
            var rows = new[] { "#####", "#S..#", "#####" };
            var rules = new Rules { lightStay = 10, lightCount = 1, initialHealth = 20 };
            var map = new MapDefinition { id = "lane", name = "窄道", rows = rows, start = new Cell(2, 2) };
            GameState state = GameEngine.CreateGame(map, rules, 3);
            Cell light = state.lights[0];
            for (int i = 0; i < 9; i++) state = GameEngine.Step(state, GameCommand.Up).State;
            Assert.AreEqual(light, state.lights[0]);
            Assert.AreEqual(9, state.lightAge[0]);
            state = GameEngine.Step(state, GameCommand.Up).State;
            Assert.AreEqual(0, state.lightAge[0]);
            Assert.AreEqual(1, state.lights.Count);
            Assert.AreNotEqual(state.position, state.lights[0]);
            StateAudit.Validate(state);
        }
        [Test] public void FingerprintChangesWhenExtendedFieldsChange()
        {
            MapDefinition map = OpenMap("hard-a");
            map.difficulty = "hard";
            GameState state = GameEngine.CreateGame(map, GameRules.Hard.ToRules(), 4);
            state = GameEngine.Step(state, GameCommand.Right).State;
            string full = StateAudit.Fingerprint(state);
            string legacy = StateAudit.FingerprintV1(state);
            Assert.AreNotEqual(full, legacy);

            GameState age = state.Copy();
            age.lightAge[0] = 3;
            Assert.AreNotEqual(full, StateAudit.Fingerprint(age));
            Assert.AreEqual(legacy, StateAudit.FingerprintV1(age));

            GameState stay = state.Copy();
            stay.rules.lightStay = 0;
            Assert.AreNotEqual(full, StateAudit.Fingerprint(stay));
            Assert.AreEqual(legacy, StateAudit.FingerprintV1(stay));

            GameState row = state.Copy();
            row.rules.dualRow = 0;
            Assert.AreNotEqual(full, StateAudit.Fingerprint(row));
            Assert.AreEqual(legacy, StateAudit.FingerprintV1(row));

            GameState turns = state.Copy();
            turns.secondTurns = 1;
            Assert.AreNotEqual(full, StateAudit.Fingerprint(turns));
            Assert.AreEqual(legacy, StateAudit.FingerprintV1(turns));

            GameState extra = state.Copy();
            extra.secondQueue.Add(Direction.Left);
            Assert.AreNotEqual(full, StateAudit.Fingerprint(extra));
            Assert.AreEqual(legacy, StateAudit.FingerprintV1(extra));

            GameState named = state.Copy();
            named.map.difficulty = "standard";
            Assert.AreNotEqual(full, StateAudit.Fingerprint(named));
            Assert.AreEqual(legacy, StateAudit.FingerprintV1(named));
        }
        [Test] public void V1HashLoadsWhenReplayMatchesAndRejectsTamperedExtendedState()
        {
            var repository = new FileRepository(directory);
            GameSession session = Session(repository);
            session.StartNewGame();
            session.Submit(GameCommand.Right);
            session.CompletePresentation();
            RunRecord record = repository.LoadRun();
            record.finalHash = StateAudit.FingerprintV1(record.current);
            Assert.AreNotEqual(StateAudit.Fingerprint(record.current), record.finalHash);
            repository.SaveRun(record);
            Assert.AreEqual(1, repository.LoadRun().current.steps);

            record = repository.LoadRun();
            record.current.lightAge[0] = 4;
            Assert.Throws<InvalidDataException>(() => repository.SaveRun(record));

            MapDefinition hard = OpenMap("hard-a");
            hard.difficulty = "hard";
            var hardSession = new GameSession(new MapCatalog(new[] { hard }, new Rules()), new Rules(), repository, 9);
            hardSession.StartNewGameForDifficulty("hard");
            for (int i = 0; i < 6 && !hardSession.Snapshot.dead; i++)
            {
                hardSession.Submit(i % 2 == 0 ? GameCommand.Right : GameCommand.Up);
                hardSession.CompletePresentation();
            }
            RunRecord hardRun = repository.LoadRun();
            Assert.AreEqual(20, hardRun.current.rules.lightStay);
            hardRun.finalHash = StateAudit.FingerprintV1(hardRun.current);
            repository.SaveRun(hardRun);
            hardRun = repository.LoadRun();
            hardRun.current.rules.lightStay = 10;
            Assert.Throws<InvalidDataException>(() => repository.SaveRun(hardRun));
            hardRun = repository.LoadRun();
            hardRun.current.map.difficulty = "standard";
            Assert.Throws<InvalidDataException>(() => repository.SaveRun(hardRun));
            hardRun = repository.LoadRun();
            hardRun.current.secondTurns = hardRun.current.secondTurns == 0 ? 1 : 0;
            Assert.Throws<InvalidDataException>(() => repository.SaveRun(hardRun));
        }
        [TestCase(false)]
        [TestCase(true)]
        public void LegacyReplayWithV1HashStillPlays(bool missingAges)
        {
            var repository = new FileRepository(directory);
            MapDefinition map = OpenMap("legacy-v1");
            for (int y = 0; y < 21; y++)
                map.rows[y] = y < 10 ? "##########.##########" : "##########...........";
            map.rows[10] = "##########S..........";
            GameState initial = GameEngine.CreateGame(map, new Rules { hungerSteps = 1 }, 1);
            initial.pending.Add(0);
            initial.lights.RemoveAt(0);
            initial.lightAge.Clear();
            var commands = new List<GameCommand> { GameCommand.Left };
            GameState final = GameEngine.StepLegacyReplay(initial, commands[0]).State;
            if (missingAges) final.lightAge.Clear();
            repository.SaveReplay(new RunRecord {
                runId = "legacy-v1", initial = initial, current = final, commands = commands,
                finalHash = StateAudit.FingerprintV1(final)
            });
            GameSession session = Session(repository);
            session.StartReplay();
            while (session.IndexingDamage) session.IndexReplayDamage();
            Assert.IsFalse(session.ReplayInvalid);
            while (session.Mode == SessionMode.Replay)
            {
                session.AdvanceReplay();
                session.CompletePresentation();
            }
            Assert.AreEqual(SessionMode.ReplayFinished, session.Mode);
            Assert.IsFalse(session.ReplayInvalid);
            Assert.AreEqual(StateAudit.FingerprintV1(final), StateAudit.FingerprintV1(session.Snapshot));
            if (!missingAges) Assert.AreEqual(StateAudit.Fingerprint(final), StateAudit.Fingerprint(session.Snapshot));
        }
        [Test] public void HardDualRowAppearsAfterSixFullTurns()
        {
            var rules = new Rules {
                dualRow = 1, initialLimit = 2, maximumLimit = 2, lightCount = 1,
                initialHealth = 8, hungerSteps = 40
            };
            GameState state = GameEngine.CreateGame(OpenMap(), rules, 5);
            state = GameEngine.Step(state, GameCommand.Right).State;
            state = GameEngine.Step(state, GameCommand.Up).State;
            Assert.AreEqual(2, state.queue.Count);
            Assert.AreEqual(0, state.secondQueue.Count);
            Assert.AreEqual(0, state.secondTurns);
            var turns = new[] { GameCommand.Left, GameCommand.Down, GameCommand.Right, GameCommand.Up };
            for (int i = 0; i < GameEngine.SecondRowAfter; i++)
            {
                int pushes = 0;
                StepResult stepped = GameEngine.Step(state, turns[i % turns.Length]);
                foreach (GameEvent entry in stepped.Events)
                    if (entry.Kind == EventKind.Pushed) pushes++;
                state = stepped.State;
                Assert.AreEqual(1, pushes);
                Assert.AreEqual(0, state.secondQueue.Count);
                Assert.IsTrue(stepped.Accepted);
            }
            Assert.AreEqual(GameEngine.SecondRowAfter, state.secondTurns);
            Assert.IsTrue(GameEngine.SecondRowVisible(state));
            ulong random = state.randomState;
            state = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual(1, state.secondQueue.Count);
            Assert.AreNotEqual(random, state.randomState);
            Direction firstExtra = state.secondQueue[0];
            state = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual(1, state.secondQueue.Count);
            Assert.AreEqual(firstExtra, state.secondQueue[0]);
            state = GameEngine.Step(state, GameCommand.Up).State;
            Assert.AreEqual(2, state.secondQueue.Count);
            Assert.AreNotEqual(firstExtra, state.secondQueue[1]);
            StateAudit.Validate(state);

            GameState blocked = state.Copy();
            blocked.lastDirection = (int)Direction.Left;
            string blockedHash = StateAudit.Fingerprint(blocked);
            Assert.IsFalse(GameEngine.Step(blocked, GameCommand.Up).Accepted);
            Assert.AreEqual(blockedHash, StateAudit.Fingerprint(blocked));

            int before = 0;
            StepResult both = GameEngine.Step(state, GameCommand.Left);
            foreach (GameEvent entry in both.Events)
                if (entry.Kind == EventKind.Pushed) before++;
            state = both.State;
            Assert.AreEqual(2, before);
            Assert.AreEqual(2, state.queue.Count);
            Assert.AreEqual(2, state.secondQueue.Count);
            StateAudit.Validate(state);

            state.bonus = 0;
            state.combo = 0;
            state.score = state.collected = 8;
            state.corners.Add(state.position);
            state = GameEngine.Step(state, GameCommand.Settle).State;
            Assert.AreEqual(0, state.queue.Count);
            Assert.AreEqual(0, state.secondQueue.Count);
            Assert.AreEqual(0, state.secondTurns);
            Assert.AreEqual(3, state.score); // 默认结清消耗 5，8 分扣完剩 3。
            Assert.IsFalse(GameEngine.SecondRowVisible(state));
            StateAudit.Validate(state);

            GameState edge = GameEngine.CreateGame(OpenMap(), rules, 9);
            edge.position = new Cell(21, 11);
            edge.health = 1;
            edge.queue.Clear(); edge.secondQueue.Clear();
            edge.queue.Add(Direction.Up); edge.secondQueue.Add(Direction.Left);
            edge.lastDirection = (int)Direction.Up;
            GameState crashed = GameEngine.Step(edge, GameCommand.Right).State;
            Assert.IsTrue(crashed.dead);
            Assert.AreEqual(1, crashed.queue.Count);
            Assert.AreEqual(Direction.Left, crashed.secondQueue[0]);

            GameState easy = GameEngine.Step(GameEngine.CreateGame(OpenMap(), new Rules(), 3), GameCommand.Right).State;
            Assert.AreEqual(0, easy.secondQueue.Count);
            Assert.AreEqual(0, easy.secondTurns);
            StateAudit.Validate(easy);
        }
        [Test] public void ConditionalLightIsEatenOnlyAlongItsArrow()
        {
            GameState state = State();
            state.queue.Add(Direction.Left);
            state.lastDirection = (int)Direction.Down;
            char[] row = state.map.rows[10].ToCharArray();
            row[11] = 'o';
            state.map.rows[10] = new string(row);
            state.position = new Cell(12, 10);
            GameState missed = GameEngine.Step(state, GameCommand.Down).State;
            Assert.AreEqual(new Cell(12, 11), missed.position);
            Assert.AreEqual('o', missed.map.rows[10][11]);
            Assert.AreEqual(0, missed.collected);

            state.position = new Cell(11, 11);
            state.lastDirection = (int)Direction.Right;
            GameState eaten = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual('.', eaten.map.rows[10][11]);
            Assert.AreEqual(1, eaten.collected);
            Assert.AreEqual(1, eaten.score);
            Assert.AreEqual(0, eaten.hunger);
            Assert.AreEqual(8, eaten.lights.Count + eaten.pending.Count);
            StateAudit.Validate(eaten);

            char[] lie = state.map.rows[10].ToCharArray();
            lie[11] = 'x';
            state.map.rows[10] = new string(lie);
            Direction shown = GameEngine.ShownHint(false, new Cell(12, 11), Direction.Right);
            Assert.AreNotEqual(Direction.Right, shown);
            GameState ignored = GameEngine.Step(state, GameCommand.Right).State;
            Assert.AreEqual('x', ignored.map.rows[10][11]);
            state.position = GameEngine.Offset(new Cell(12, 11), GameEngine.Opposite(shown));
            state.lastDirection = (int)shown;
            GameState believed = GameEngine.Step(state, (GameCommand)shown).State;
            Assert.AreEqual('.', believed.map.rows[10][11]);
            Assert.AreEqual(1, believed.collected);
            StateAudit.Validate(believed);
        }
        [Test] public void FalseHintDoesNotMatchTheRealArrow()
        {
            var cell = new Cell(4, 6);
            Assert.AreEqual(Direction.Left, GameEngine.ShownHint(true, cell, Direction.Left));
            Assert.AreNotEqual(Direction.Left, GameEngine.ShownHint(false, cell, Direction.Left));
            Assert.AreNotEqual(Direction.Down, GameEngine.ShownHint(false, cell, Direction.Down));
        }
        [Test] public void HardStartUsesHardRulesAndOnlyHardMaps()
        {
            var rules = new Rules();
            MapDefinition hardA = OpenMap("hard-a"); hardA.difficulty = "hard";
            MapDefinition hardB = OpenMap("hard-b"); hardB.difficulty = "hard";
            var session = new GameSession(new MapCatalog(new[] { OpenMap("easy"), hardA, hardB }, rules),
                rules, new FileRepository(directory), 7);
            session.StartNewGameForDifficulty("hard");
            Assert.AreEqual(3, session.Snapshot.health);
            Assert.AreEqual(2, session.Snapshot.limit);
            Assert.AreEqual(3, session.Snapshot.rules.maximumLimit);
            Assert.AreEqual(20, session.Snapshot.rules.limitEvery);
            Assert.AreEqual(4, session.Snapshot.rules.lightCount);
            Assert.AreEqual(4, session.Snapshot.lights.Count);
            Assert.AreEqual(8, session.Snapshot.rules.settleCost);
            Assert.AreEqual(16, session.Snapshot.rules.hungerSteps);
            Assert.AreEqual(1000, session.Snapshot.rules.initialRefreshMs);
            Assert.AreEqual(800, session.Snapshot.rules.fastRefreshMs);
            Assert.AreEqual(20, session.Snapshot.rules.lightStay);
            Assert.AreEqual(1, session.Snapshot.rules.dualRow);
            Assert.AreEqual(0, session.Snapshot.secondQueue.Count);
            Assert.AreEqual("hard", session.Snapshot.map.difficulty);
            session.ReturnToMenu();
            session.StartNewGame();
            Assert.AreEqual(5, session.Snapshot.health);
            Assert.AreEqual(3, session.Snapshot.limit);
            Assert.AreEqual("standard", session.Snapshot.map.difficulty);
        }
        [Test] public void ExtremeStartHasOneHealthAndUsesHardMaps()
        {
            var rules = new Rules();
            MapDefinition hardA = OpenMap("hard-a"); hardA.difficulty = "hard";
            MapDefinition hardB = OpenMap("hard-b"); hardB.difficulty = "hard";
            var session = new GameSession(new MapCatalog(new[] { OpenMap("easy"), hardA, hardB }, rules),
                rules, new FileRepository(directory), 7);
            session.StartNewGameForDifficulty("extreme");
            Assert.AreEqual(1, session.Snapshot.health);
            Assert.AreEqual(1, session.Snapshot.rules.initialHealth);
            Assert.AreEqual(2, session.Snapshot.limit);
            Assert.AreEqual(3, session.Snapshot.rules.maximumLimit);
            Assert.AreEqual(20, session.Snapshot.rules.limitEvery);
            Assert.AreEqual(4, session.Snapshot.rules.lightCount);
            Assert.AreEqual(8, session.Snapshot.rules.settleCost);
            Assert.AreEqual(16, session.Snapshot.rules.hungerSteps);
            Assert.AreEqual(20, session.Snapshot.rules.lightStay);
            Assert.AreEqual(1, session.Snapshot.rules.dualRow);
            Assert.AreEqual("hard", session.Snapshot.map.difficulty);
        }
        [Test] public void LeaderboardKeepsBestScoreAndDropsTheWorst()
        {
            LeaderboardFile file = new LeaderboardFile();
            Rankings.SubmitDeath(file, DeadRun("low", "hard-maze", "高密迷宫", 3, 4, 10));
            Rankings.SubmitDeath(file, DeadRun("high", "hard-maze", "高密迷宫", 3, 20, 30));
            Rankings.SubmitDeath(file, DeadRun("other", "hard-spiral", "螺旋陷阱", 1, 99, 5));
            List<RankRow> scores = Rankings.Rows(file, "hard", "hard-maze", Rankings.Score);
            Assert.AreEqual(2, scores.Count);
            Assert.AreEqual("high", scores[0].RunId);
            Assert.AreEqual(20, scores[0].Score);
            List<RankRow> extreme = Rankings.Rows(file, "extreme", "hard-spiral", Rankings.Score);
            Assert.AreEqual(1, extreme.Count);
            Assert.AreEqual(99, extreme[0].Score);
            Assert.IsTrue(extreme[0].CanWatch);
        }
        [Test] public void PublicBoardWaitsThirtyMinutesAndKeepsABetterLocalScore()
        {
            DateTime now = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
            Assert.IsTrue(Rankings.Due(0, 0, now));
            Assert.IsFalse(Rankings.Due(now.Ticks, 0, now));
            Assert.IsTrue(Rankings.Due(now.AddMinutes(-30).Ticks, 0, now));
            Assert.IsFalse(Rankings.Due(0, now.AddMinutes(5).Ticks, now));
            var published = new List<RankRow> {
                new RankRow { Rank = 1, AccountId = "other", Name = "别人", Score = 40, Steps = 80 },
                new RankRow { Rank = 2, AccountId = "me", Name = "我", Score = 10, Steps = 20 }
            };
            var local = new List<RankRow> { new RankRow { RunId = "mine", Score = 30, Steps = 15, CanWatch = true } };
            List<RankRow> shown = Rankings.Show(published, local, "me", Rankings.Score);
            Assert.AreEqual("mine", shown[1].RunId);
            Assert.AreEqual(30, shown[1].Score);
            Assert.IsTrue(shown[1].Self);
            Assert.IsTrue(shown[1].CanWatch);
            Assert.AreEqual("other", shown[0].AccountId);
        }
        [Test] public void PublicBoardRetainsTieOrderAndLimitsLocalInsertions()
        {
            var published = new List<RankRow>();
            for (int i = 1; i <= 100; i++)
                published.Add(new RankRow { AccountId = "p" + i, Rank = i, Score = 12, Steps = 50 });
            var local = new RankRow { RunId = "local", Score = 12, Steps = 50, CanWatch = true };
            List<RankRow> shown = Rankings.Show(published, new[] { local }, "me", Rankings.Score);
            Assert.AreEqual(100, shown.Count);
            for (int i = 0; i < shown.Count; i++) Assert.AreEqual(published[i].AccountId, shown[i].AccountId);
            local.Steps = 49;
            shown = Rankings.Show(published, new[] { local }, "me", Rankings.Score);
            Assert.AreEqual(100, shown.Count);
            Assert.IsTrue(shown[0].Self && shown[0].CanWatch);
            Assert.AreEqual("p99", shown[99].AccountId);
            Assert.AreEqual("p100", published[99].AccountId);
        }

        [Test] public void WeeklySummaryDistinguishesParticipationRewardAndTieBreak()
        {
            var board = new WeeklyBoard();
            StringAssert.Contains("没有成绩", board.Summary(false));
            board.participated = true;
            StringAssert.Contains("暂未进入前 100", board.Summary(false));
            board.rows = new[] {
                new RankRow { Rank = 3, Score = 47, Steps = 193 },
                new RankRow { Rank = 4, Score = 41, Steps = 165, Self = true }
            };
            StringAssert.Contains("相差 6 分", board.Summary(false));
            StringAssert.Contains("10 棋印", board.Summary(false));
            board.rows[1].Score = 47;
            board.rows[1].Steps = 195;
            StringAssert.Contains("少于 193 步", board.Summary(false));
            board.awards = new[] {
                new WeeklyAward { mode = "hard", rank = 4, amount = 10 },
                new WeeklyAward { mode = "extreme", rank = 2, amount = 15 }
            };
            StringAssert.Contains("合计 25 棋印", board.Summary(true));
            board.awards[1].amount = 0;
            StringAssert.Contains("待到账", board.Summary(true));
            StringAssert.Contains("合计 10 棋印", board.Summary(true));
        }

        [Test] public void ExpiredWeeklyStartDoesNotReplaceAnUnfinishedGame()
        {
            var repository = new FileRepository(directory);
            var hard = OpenMap("weekly");
            hard.difficulty = "hard";
            var rules = new Rules();
            var session = new GameSession(new MapCatalog(new[] { hard }, rules), rules, repository, 1);
            session.StartNewGameForDifficulty("hard");
            string id = session.CurrentRunId;
            var start = new WeeklyBoard { map = hard.id, run = "expired", seed = "2", ends = 1 };
            Assert.Throws<InvalidOperationException>(() => session.StartWeekly(start, "extreme"));
            Assert.AreEqual(id, repository.LoadRun().runId);
            Assert.AreEqual(id, session.CurrentRunId);
        }

        [Test] public void AchievementsFollowTheRunAndKeepModesApart()
        {
            var state = new GameState {
                map = new MapDefinition { difficulty = "standard", rows = new[] { "." } },
                rules = GameRules.Standard.ToRules(),
                collected = 1, settles = 1, bonus = 1, score = 20, steps = 100
            };
            List<string> standard = Achievements.Earned(state);
            CollectionAssert.Contains(standard, Achievements.Light);
            CollectionAssert.Contains(standard, Achievements.Score20);
            CollectionAssert.DoesNotContain(standard, Achievements.Hard);
            CollectionAssert.DoesNotContain(standard, Achievements.Thousand);
            state.map.difficulty = "hard";
            state.rules = GameRules.Hard.ToRules();
            state.score = 30;
            state.steps = 1;
            state.secondTurns = GameEngine.SecondRowAfter;
            List<string> hard = Achievements.Earned(state);
            CollectionAssert.Contains(hard, Achievements.Hard);
            CollectionAssert.Contains(hard, Achievements.HardScore);
            CollectionAssert.Contains(hard, Achievements.Second);
            CollectionAssert.DoesNotContain(hard, Achievements.Extreme);
            state.rules = GameRules.Extreme.ToRules();
            state.score = 10;
            state.steps = 100;
            List<string> extreme = Achievements.Earned(state);
            CollectionAssert.Contains(extreme, Achievements.Extreme);
            CollectionAssert.Contains(extreme, Achievements.ExtremeScore);
            CollectionAssert.Contains(extreme, Achievements.ExtremeSteps);
            CollectionAssert.DoesNotContain(extreme, Achievements.Hard);
            CollectionAssert.DoesNotContain(hard, Achievements.Hard100);
            CollectionAssert.DoesNotContain(extreme, Achievements.Extreme100);
            state.rules = GameRules.Hard.ToRules();
            state.score = 500;
            state.steps = 2000;
            state.dead = false;
            List<string> genius = Achievements.Earned(state);
            CollectionAssert.Contains(genius, Achievements.Hard100);
            CollectionAssert.Contains(genius, Achievements.Hard500);
            CollectionAssert.Contains(genius, Achievements.Steps2000);
            CollectionAssert.DoesNotContain(genius, Achievements.Extreme500);
            state.dead = true;
            CollectionAssert.DoesNotContain(Achievements.Earned(state), Achievements.Steps2000);
            state.rules = GameRules.Extreme.ToRules();
            state.dead = false;
            List<string> ultimate = Achievements.Earned(state);
            CollectionAssert.Contains(ultimate, Achievements.Extreme100);
            CollectionAssert.Contains(ultimate, Achievements.Extreme500);
            CollectionAssert.DoesNotContain(ultimate, Achievements.Hard500);
        }
        private static RunRecord DeadRun(string id, string mapId, string mapName, int health, int score, int steps)
        {
            MapDefinition map = OpenMap(mapId);
            map.name = mapName;
            map.difficulty = "hard";
            Rules rules = health <= 1 ? GameRules.Extreme.ToRules() : GameRules.Hard.ToRules();
            GameState initial = GameEngine.CreateGame(map, rules, 3);
            GameState current = initial.Copy();
            current.health = 0;
            current.dead = true;
            current.score = score;
            current.collected = score;
            current.steps = steps;
            return new RunRecord {
                runId = id, initial = initial, current = current,
                commands = new List<GameCommand>(), finalHash = StateAudit.Fingerprint(current)
            };
        }
        [Test] public void MissingHardMapsThrowInsteadOfUsingEasyMaps()
        {
            var rules = new Rules();
            var session = new GameSession(new MapCatalog(new[] { OpenMap("a") }, rules), rules, new FileRepository(directory), 1);
            Assert.Throws<ArgumentException>(() => session.StartNewGameForDifficulty("hard"));
        }
        [Test] public void ContinuePreservesMapAndNextRandomSequence()
        {
            var repository = new FileRepository(directory); GameSession first = Session(repository); first.StartNewGame();
            first.Submit(GameCommand.Right); first.CompletePresentation();
            GameSession resumed = Session(repository, 999); resumed.ContinueGame();
            Assert.AreEqual(StateAudit.Fingerprint(first.Snapshot), StateAudit.Fingerprint(resumed.Snapshot));
            foreach (GameCommand command in new[] { GameCommand.Up, GameCommand.Left, GameCommand.Down })
            {
                first.Submit(command); first.CompletePresentation(); resumed.Submit(command); resumed.CompletePresentation();
                Assert.AreEqual(StateAudit.Fingerprint(first.Snapshot), StateAudit.Fingerprint(resumed.Snapshot));
            }
        }
        [Test] public void SessionLocksInputUntilPresentationCompletes()
        {
            GameSession session = Session(new FileRepository(directory)); session.StartNewGame();
            Assert.IsTrue(session.Submit(GameCommand.Right).Accepted); Assert.IsNull(session.Submit(GameCommand.Up));
            session.CompletePresentation(); Assert.IsNotNull(session.Submit(GameCommand.Up));
        }
        [Test] public void PauseAndNewGameResetSessionBoundaries()
        {
            GameSession session = Session(new FileRepository(directory)); session.StartNewGame(); session.Pause();
            Assert.IsNull(session.Submit(GameCommand.Right)); session.Resume(); session.Submit(GameCommand.Right);
            session.StartNewGame(); Assert.AreEqual(0, session.Snapshot.steps); Assert.IsTrue(session.CanAcceptInput);
        }
        [Test] public void TutorialPartsCanEachStartAndDemonstrateTheirRule()
        {
            var repository = new FileRepository(directory);
            GameSession session = Session(repository);

            StepResult Press(GameCommand command)
            {
                StepResult result = session.Submit(command);
                Assert.IsNotNull(result);
                session.CompletePresentation();
                StateAudit.Validate(session.Snapshot);
                return result;
            }

            session.StartTutorial(TutorialPart.Settle);
            Assert.AreEqual(GameCommand.Down, session.TutorialCommand);
            Assert.AreEqual(5, session.Snapshot.score);
            Assert.IsFalse(GameEngine.CanSettle(session.Snapshot));
            Assert.IsNull(session.Submit(GameCommand.Settle));
            Assert.IsTrue(Press(GameCommand.Down).Accepted);
            Assert.IsTrue(GameEngine.CanSettle(session.Snapshot));
            Assert.AreEqual(GameCommand.Settle, session.TutorialCommand);
            Assert.AreEqual(EventKind.Settled, Press(GameCommand.Settle).Events[0].Kind);
            Assert.IsEmpty(session.Snapshot.queue);
            Assert.AreEqual(0, session.Snapshot.score);
            Assert.AreEqual(SessionMode.Finished, session.Mode);
            Assert.IsNull(session.TutorialCommand);

            session.StartTutorial(TutorialPart.Tail);
            string before = StateAudit.Fingerprint(session.Snapshot);
            Assert.IsFalse(Press(GameCommand.Left).Accepted);
            Assert.AreEqual(before, StateAudit.Fingerprint(session.Snapshot));
            Assert.AreEqual(SessionMode.Finished, session.Mode);
            session.Pause();
            Assert.AreEqual(SessionMode.Paused, session.Mode);
            session.Resume();
            Assert.AreEqual(SessionMode.Finished, session.Mode);

            session.StartTutorial(TutorialPart.Repay);
            StepResult repay = Press(GameCommand.Right);
            Assert.AreEqual(EventKind.Moved, repay.Events[0].Kind);
            Assert.AreEqual(EventKind.Pushed, repay.Events[1].Kind);
            Assert.AreEqual(new Cell(4, 5), session.Snapshot.position);
            Assert.AreEqual(SessionMode.Finished, session.Mode);

            session.StartTutorial(TutorialPart.Turn);
            Assert.IsTrue(Press(GameCommand.Right).Accepted);
            CollectionAssert.AreEqual(new[] { Direction.Right }, session.Snapshot.queue);
            Assert.AreEqual(SessionMode.Playing, session.Mode);
            Assert.IsTrue(Press(GameCommand.Up).Accepted);
            CollectionAssert.AreEqual(new[] { Direction.Right, Direction.Up }, session.Snapshot.queue);
            Assert.AreEqual(SessionMode.Finished, session.Mode);

            session.StartTutorial(TutorialPart.Score);
            Assert.IsTrue(Press(GameCommand.Right).Accepted);
            Assert.AreEqual(1, session.Snapshot.score);
            Assert.AreEqual(SessionMode.Finished, session.Mode);
            Assert.IsFalse(repository.HasRun);
            Assert.IsEmpty(repository.LoadProfile().scores);
        }
        [Test] public void TutorialRetryAndExitPreserveTheSavedGameAndReplay()
        {
            var repository = new FileRepository(directory);
            GameSession session = Session(repository);
            session.StartNewGame();
            session.Submit(GameCommand.Right);
            session.CompletePresentation();
            Assert.IsTrue(session.SaveReplay());
            string saved = repository.LoadRun().finalHash;
            session.ReturnToMenu();

            session.StartTutorial(TutorialPart.Score);
            string initial = StateAudit.Fingerprint(session.Snapshot);
            session.Submit(GameCommand.Right);
            session.CompletePresentation();
            Assert.IsFalse(session.SaveReplay());
            session.StartTutorial(TutorialPart.Score);
            Assert.AreEqual(initial, StateAudit.Fingerprint(session.Snapshot));
            Assert.IsTrue(session.HasRun);
            session.ReturnToMenu();

            Assert.IsNull(session.ActiveTutorial);
            Assert.AreEqual(saved, repository.LoadRun().finalHash);
            Assert.AreEqual(saved, repository.LoadReplay().finalHash);
            session.ContinueGame();
            Assert.AreEqual(saved, StateAudit.Fingerprint(session.Snapshot));
            Assert.IsTrue(session.Submit(GameCommand.Up).Accepted);
        }
        [Test] public void ReplayDamageJumpStopsBeforeTheStepAndCoalescesMultipleHits()
        {
            var repository = new FileRepository(directory);
            var rules = new Rules { hungerSteps = 1 };
            GameState initial = GameEngine.CreateGame(OpenMap(), rules, 42);
            initial.position = new Cell(21, 11);
            var commands = new List<GameCommand> { GameCommand.Right, GameCommand.Right, GameCommand.Right };
            GameState final = initial;
            foreach (GameCommand command in commands) final = GameEngine.Step(final, command).State;
            repository.SaveReplay(new RunRecord { runId = "damage", initial = initial, current = final,
                commands = commands, finalHash = StateAudit.Fingerprint(final) });
            GameSession session = Session(repository);
            session.StartReplay();
            Assert.IsFalse(session.CanJumpToDamage(true));
            session.IndexReplayDamage();
            Assert.IsFalse(session.CanJumpToDamage(false));
            Assert.IsTrue(session.JumpToDamage(true));
            Assert.AreEqual(1, session.SelectedDamageStep);
            Assert.AreEqual(0, session.ReplayCursor);
            Assert.IsFalse(session.ReplayPlaying);
            Assert.IsTrue(session.JumpToDamage(true));
            Assert.AreEqual(2, session.SelectedDamageStep);
            Assert.AreEqual(3, session.Snapshot.health);
            Assert.IsTrue(session.JumpToDamage(false));
            Assert.AreEqual(1, session.SelectedDamageStep);
            StepResult hit = session.AdvanceReplay();
            session.CompletePresentation();
            Assert.AreEqual(3, hit.State.health);
            Assert.IsNull(session.SelectedDamageStep);
            Assert.IsTrue(session.JumpToDamage(false));
            Assert.AreEqual(1, session.SelectedDamageStep);
            Assert.IsTrue(session.JumpToDamage(true));
            Assert.IsTrue(session.JumpToDamage(true));
            Assert.AreEqual(3, session.SelectedDamageStep);
            Assert.IsFalse(session.CanJumpToDamage(true));
            Assert.IsTrue(session.AdvanceReplay().State.dead);
            session.CompletePresentation();
            Assert.IsNull(session.AdvanceReplay());
            Assert.AreEqual(SessionMode.ReplayFinished, session.Mode);
            Assert.IsTrue(session.JumpToDamage(false));
            session.RestartCurrentReplay();
            Assert.AreEqual(0, session.ReplayCursor);
            Assert.IsTrue(session.CanJumpToDamage(true));
        }

        [Test] public void ReplayDeathReviewReturnsToTheUnsavedOriginalResult()
        {
            var repository = new FileRepository(directory);
            GameSession session = Session(repository);
            session.StartNewGame();
            while (session.Mode == SessionMode.Playing)
            {
                session.Submit(GameCommand.Right);
                session.CompletePresentation();
            }
            string hash = StateAudit.Fingerprint(session.Snapshot);
            Assert.IsTrue(session.StartDeathReview());
            Assert.AreEqual(ReplayOrigin.Result, session.ReplaySource);
            while (session.IndexingDamage) session.IndexReplayDamage();
            Assert.IsTrue(session.SeekDeathStep());
            Assert.IsFalse(session.Snapshot.dead);
            Assert.IsTrue(session.AdvanceReplay().State.dead);
            session.CompletePresentation();
            Assert.IsFalse(session.SaveReplay());
            session.ReturnToResult();
            Assert.AreEqual(SessionMode.Finished, session.Mode);
            Assert.IsFalse(session.HasRun);
            Assert.AreEqual(hash, StateAudit.Fingerprint(session.Snapshot));
            Assert.AreEqual(hash, repository.LoadRun().finalHash);
            Assert.AreEqual(1, repository.LoadProfile().scores.Count);
            Assert.IsFalse(repository.HasReplay);
            Assert.IsTrue(session.SaveReplay());
            Assert.AreEqual(hash, repository.LoadReplay().finalHash);
        }

        [Test] public void ReplayDamageIndexRejectsCommandsThatDoNotReproduceTheFinalState()
        {
            var repository = new FileRepository(directory);
            GameSession session = Session(repository);
            session.StartNewGame();
            session.Submit(GameCommand.Right);
            session.CompletePresentation();
            Assert.IsTrue(session.SaveReplay());
            RunRecord replay = repository.LoadReplay();
            replay.commands[0] = GameCommand.Left;
            repository.SaveReplay(replay);
            session.StartReplay();
            session.IndexReplayDamage();
            Assert.IsTrue(session.ReplayInvalid);
            Assert.IsFalse(session.CanJumpToDamage(true));
            Assert.IsFalse(session.CanOperateReplay);
            Assert.IsNotEmpty(session.Notice);
        }

        [Test] public void ReplayDamageIndexSupportsLegacyUniformLightSpawns()
        {
            var repository = new FileRepository(directory);
            MapDefinition map = OpenMap("legacy");
            for (int y = 0; y < 21; y++)
                map.rows[y] = y < 10 ? "##########.##########" : "##########...........";
            map.rows[10] = "##########S..........";
            GameState initial = GameEngine.CreateGame(map, new Rules { hungerSteps = 1 }, 1);
            initial.pending.Add(0);
            initial.lights.RemoveAt(0);
            initial.lightAge.Clear();
            var commands = new List<GameCommand> { GameCommand.Left };
            GameState final = GameEngine.StepLegacyReplay(initial, commands[0]).State;
            string expected = StateAudit.Fingerprint(final);
            Assert.AreNotEqual(expected, StateAudit.Fingerprint(GameEngine.Step(initial, commands[0]).State));
            repository.SaveReplay(new RunRecord { runId = "legacy", initial = initial, current = final,
                commands = commands, finalHash = expected });

            GameSession session = Session(repository);
            session.StartReplay();
            session.IndexReplayDamage();
            Assert.IsTrue(session.IndexingDamage);
            session.IndexReplayDamage();
            Assert.IsFalse(session.IndexingDamage);
            Assert.IsTrue(session.JumpToDamage(true));
            Assert.AreEqual(0, session.ReplayCursor);
            Assert.AreEqual(expected, StateAudit.Fingerprint(session.AdvanceReplay().State));
            session.CompletePresentation();
            Assert.IsTrue(session.RewindReplay());
            Assert.AreEqual(expected, StateAudit.Fingerprint(session.AdvanceReplay().State));
        }

        [Test] public void ReplayMatchesFinalHashAndDoesNotWriteSaveOrProfile()
        {
            var repository = new FileRepository(directory); GameSession session = Session(repository); session.StartNewGame();
            for (int i = 0; i < 4; i++) { session.Submit(GameCommand.Right); session.CompletePresentation(); }
            session.SaveReplay(); string expected = StateAudit.Fingerprint(session.Snapshot);
            string save = File.ReadAllText(Path.Combine(directory, "run.json"));
            session.StartReplay();
            for (int i = 0; i < 6; i++) { session.AdvanceReplay(); session.CompletePresentation(); }
            Assert.AreEqual(expected, StateAudit.Fingerprint(session.Snapshot)); Assert.AreEqual(SessionMode.ReplayFinished, session.Mode);
            Assert.AreEqual(save, File.ReadAllText(Path.Combine(directory, "run.json")));
            Assert.AreEqual(0, repository.LoadProfile().scores.Count);
        }
        [Test] public void ReplaySummaryUpdatesWhenReplacedAndReplayStillMatches()
        {
            var repository = new FileRepository(directory);
            GameSession session = Session(repository);
            session.StartNewGame();
            for (int i = 0; i < 4; i++) { session.Submit(GameCommand.Right); session.CompletePresentation(); }
            Assert.IsTrue(session.SaveReplay());
            Assert.IsTrue(session.TryReadReplay(out string map, out int score, out int steps));
            Assert.AreEqual(session.Snapshot.map.name, map);
            Assert.AreEqual(session.Snapshot.score, score);
            Assert.AreEqual(4, steps);

            session.StartNewGame();
            session.Submit(GameCommand.Up);
            session.CompletePresentation();
            Assert.IsTrue(session.SaveReplay());
            Assert.IsTrue(session.TryReadReplay(out map, out score, out steps));
            Assert.AreEqual(session.Snapshot.map.name, map);
            Assert.AreEqual(session.Snapshot.score, score);
            Assert.AreEqual(1, steps);

            string hash = StateAudit.Fingerprint(session.Snapshot);
            session.StartReplay();
            while (session.Mode == SessionMode.Replay)
            {
                session.AdvanceReplay();
                session.CompletePresentation();
            }
            Assert.AreEqual(SessionMode.ReplayFinished, session.Mode);
            Assert.AreEqual(1, session.Snapshot.steps);
            Assert.AreEqual(hash, StateAudit.Fingerprint(session.Snapshot));
        }
        [Test] public void CorruptRunStateIsRejected()
        {
            var repository = new FileRepository(directory); GameSession session = Session(repository); session.StartNewGame();
            RunRecord record = repository.LoadRun(); record.current.score = 100;
            Assert.Throws<InvalidDataException>(() => repository.SaveRun(record));
        }
        [Test] public void IncompatibleRulesAreRejected()
        {
            GameState state = State(); state.rules.version = "future";
            Assert.Throws<ArgumentException>(() => StateAudit.Validate(state));
        }

        [Test] public void BackgroundSaveIsIsolatedAndFinishesBeforePauseOrRestart()
        {
            var repository = new FileRepository(directory);
            GameSession session = Session(repository);
            session.StartNewGame();
            StepResult step = session.Submit(GameCommand.Right, saveDuringPresentation: true);
            step.State.score = 99;
            Assert.IsFalse(session.CanAcceptInput);
            session.Pause();
            Assert.AreEqual(StateAudit.Fingerprint(session.Snapshot), repository.LoadRun().finalHash);
            Assert.AreEqual(1, repository.LoadRun().commands.Count);
            session.Resume();
            session.CompletePresentation();
            session.Submit(GameCommand.Up, saveDuringPresentation: true);
            session.StartNewGame();
            Assert.AreEqual(0, repository.LoadRun().current.steps);
            Assert.AreEqual(session.CurrentRunId, repository.LoadRun().runId);
        }

        [Test] public void BackgroundSaveFailurePreservesPreviousFileAndNextStepRecovers()
        {
            var repository = new FileRepository(directory);
            GameSession session = Session(repository);
            session.StartNewGame();
            using (File.Open(Path.Combine(directory, "run.json.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                session.Submit(GameCommand.Right, saveDuringPresentation: true);
                session.CompletePresentation();
                Assert.IsNotEmpty(session.Notice);
                Assert.AreEqual(0, repository.LoadRun().current.steps);
            }
            session.Submit(GameCommand.Up, saveDuringPresentation: true);
            session.CompletePresentation();
            Assert.IsEmpty(session.Notice);
            Assert.AreEqual(2, repository.LoadRun().commands.Count);
            Assert.AreEqual(StateAudit.Fingerprint(session.Snapshot), repository.LoadRun().finalHash);
        }

        [Test] public void RankedRunReadsBoardOnlyAtWindowAndDeath()
        {
            var repository = new TrackingRepository(directory);
            MapDefinition map = OpenMap("hard-test");
            map.difficulty = "hard";
            // 用高生命值走到第 1000 步，完整生成可重放的历史，避免为准备数据写盘 999 次。
            Rules rules = GameRules.Hard.ToRules();
            rules.initialHealth = Rankings.Window - 8;
            rules.hungerSteps = Rankings.Window * 2;
            var session = new GameSession(new MapCatalog(new[] { map }, rules), rules, repository, 9);
            session.StartDeveloperGame(map, 9);
            session.Submit(GameCommand.Up);
            session.CompletePresentation();
            Assert.AreEqual(0, repository.BoardReads);

            RunRecord record = repository.LoadRun();
            record.weeklyToken = "weekly-run";
            while (record.current.steps < Rankings.Window - 1)
            {
                record.current = GameEngine.Step(record.current, GameCommand.Up).State;
                record.commands.Add(GameCommand.Up);
            }
            record.finalHash = StateAudit.Fingerprint(record.current);
            repository.SaveRun(record);
            session.ContinueGame();
            session.Submit(GameCommand.Up, saveDuringPresentation: true);
            session.CompletePresentation();
            Assert.AreEqual(1, repository.BoardReads);
            session.ReturnToMenu();
            Assert.AreEqual(1, repository.BoardReads);
            session.ContinueGame();
            while (!session.Snapshot.dead)
            {
                session.Submit(GameCommand.Up, saveDuringPresentation: true);
                session.CompletePresentation();
            }
            Assert.AreEqual(2, repository.BoardReads);
            LeaderboardFile board = repository.LoadLeaderboard();
            Assert.AreEqual(3, board.entries.Count);
            Assert.AreEqual(Rankings.Window, board.entries.Find(e => e.board == Rankings.WindowBoard).replay.current.steps);
            Assert.IsTrue(board.entries.Find(e => e.board == Rankings.Score).replay.current.dead);
            session.WatchWeekly("weekly-run", map.id, "hard");
            Assert.Greater(session.ReplayLength, Rankings.Window);
            while (session.IndexingDamage) session.IndexReplayDamage();
            Assert.IsFalse(session.ReplayInvalid);
        }

        [Test] public void FinishedScoreRecoversAfterPartialSaveFailureExactlyOnce()
        {
            var repository = new TrackingRepository(directory) { FailNextProfileSave = true };
            GameSession session = Session(repository); session.StartNewGame();
            while (!session.Snapshot.dead) { session.Submit(GameCommand.Up); session.CompletePresentation(); }
            Assert.AreEqual(0, repository.LoadProfile().scores.Count);
            GameSession recovered = Session(repository);
            Assert.IsFalse(recovered.HasRun); Assert.AreEqual(1, repository.LoadProfile().scores.Count);
            Session(repository); Assert.AreEqual(1, repository.LoadProfile().scores.Count);
        }

        private sealed class TrackingRepository : IGameRepository
        {
            private readonly FileRepository inner;
            public bool FailNextProfileSave;
            public int BoardReads { get; private set; }
            public TrackingRepository(string path) { inner = new FileRepository(path); }
            public bool HasRun => inner.HasRun;
            public bool HasReplay => inner.HasReplay;
            public string Notice => inner.Notice;
            public void SaveRun(RunRecord record) => inner.SaveRun(record);
            public RunRecord LoadRun() => inner.LoadRun();
            public void SaveReplay(RunRecord record) => inner.SaveReplay(record);
            public void DeleteReplay(int index) => inner.DeleteReplay(index);
            public RunRecord LoadReplay() => inner.LoadReplay();
            public System.Collections.Generic.IReadOnlyList<RunRecord> LoadReplays() => inner.LoadReplays();
            public LeaderboardFile LoadLeaderboard() { BoardReads++; return inner.LoadLeaderboard(); }
            public void SaveLeaderboard(LeaderboardFile file) => inner.SaveLeaderboard(file);
            public PublicBoardFile LoadPublicBoards() => inner.LoadPublicBoards();
            public void SavePublicBoards(PublicBoardFile file) => inner.SavePublicBoards(file);
            public PlayerProfile LoadProfile() => inner.LoadProfile();
            public void SaveProfile(PlayerProfile profile)
            {
                if (FailNextProfileSave) { FailNextProfileSave = false; throw new IOException("Injected profile write failure"); }
                inner.SaveProfile(profile);
            }
        }
    }
}
