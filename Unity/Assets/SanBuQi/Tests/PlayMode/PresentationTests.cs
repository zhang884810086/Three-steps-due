using System.Collections;
using System.IO;
using NUnit.Framework;
using SanBuQi.Application;
using SanBuQi.Core;
using SanBuQi.Infrastructure;
using SanBuQi.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SanBuQi.Tests
{
    public sealed class PresentationTests
    {
        [UnityTest]
        public IEnumerator ReplayListFollowsBothPlayAndDeleteFocus()
        {
            var events = new GameObject("ReplayEvents", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var hud = new GameObject("ReplayHUD").AddComponent<GameHud>();
            try
            {
                hud.Initialize();
                var picks = new ReplayPick[12];
                for (int i = 0; i < picks.Length; i++)
                    picks[i] = new ReplayPick { Index = i + 10, MapName = "棋盘" + i, Steps = i + 1 };
                int played = -1, deleted = -1;
                hud.ReplayLibrary(picks, i => played = i, i => deleted = i, () => { });
                yield return null;
                var scroll = hud.GetComponentInChildren<ScrollRect>();
                var buttons = scroll.content.GetComponentsInChildren<Button>();
                Assert.AreEqual(picks.Length * 2, buttons.Length);
                var last = buttons[buttons.Length - 1];
                last.Select();
                yield return null;
                Assert.AreEqual(scroll.content.rect.height - scroll.viewport.rect.height,
                    scroll.content.anchoredPosition.y, 1f);
                last.onClick.Invoke();
                Assert.AreEqual(21, deleted);
                Assert.AreEqual(-1, played);
                buttons[0].Select();
                yield return null;
                Assert.AreEqual(0, scroll.content.anchoredPosition.y, 1f);
                buttons[0].onClick.Invoke();
                Assert.AreEqual(10, played);
            }
            finally
            {
                Object.Destroy(hud.gameObject);
                Object.Destroy(events);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator WeeklyResultsShowBothAwardsAndOpenTheSelectedRow()
        {
            var events = new GameObject("RankUI", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var hud = new GameObject("RankHUD").AddComponent<GameHud>();
            try {
                hud.Initialize();
                var data = new WeeklyBoard {
                    rows = new[] { new RankRow { Rank=1, Name="棋手", Score=30, Steps=65, Self=true } },
                    awards = new[] { new WeeklyAward { mode="hard",rank=1,amount=20 }, new WeeklyAward { mode="extreme",rank=3,amount=15 } }
                };
                hud.Ranks("hard","map","score","",null,data.rows,null,(m,id,b)=>{},()=>{},_=>{},true,true,data,null,null,()=>{},()=>{},()=>{});
                Assert.IsTrue(System.Array.Exists(hud.GetComponentsInChildren<TextMeshProUGUI>(), t=>t.text.Contains("合计 35 棋印")));
                hud.RestoreRankPosition("成绩 1",1);
                var row=EventSystem.current.currentSelectedGameObject.GetComponent<Button>();
                row.onClick.Invoke();
                Assert.IsTrue(hud.ModalOpen);
                hud.CloseModal();
                Assert.AreSame(row.gameObject,EventSystem.current.currentSelectedGameObject);
            } finally {
                Object.Destroy(hud.gameObject);Object.Destroy(events);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RankedReplayFocusReturnsToTheCorrectRowInAFullBoard()
        {
            var events = new GameObject("RankUI", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var hud = new GameObject("RankHUD").AddComponent<GameHud>();
            try
            {
                hud.Initialize();
                var rows = new RankRow[100];
                for (int i = 0; i < rows.Length; i++)
                    rows[i] = new RankRow { Rank = i + 1, CanWatch = true, RunId = "r" + i, Name = new string('棋', 48) };
                string watched = null;
                hud.Ranks("hard", "map", "score", "", new RankMap[0], rows,
                    run => watched = run, (mode, map, board) => {}, () => {});
                hud.RestoreRankPosition("回放 100", 1);
                yield return null;
                var selected = EventSystem.current.currentSelectedGameObject.GetComponent<Button>();
                Assert.AreEqual("回放 100", selected.name);
                Assert.AreEqual("成绩 100", selected.navigation.selectOnLeft.name);
                Assert.Less(hud.RankPosition().Item2, .05f);
                selected.onClick.Invoke();
                Assert.AreEqual("r99", watched);

                // 从底部往上恢复焦点。成绩按钮和较矮的回放按钮都要露出完整一行。
                var list = hud.GetComponentInChildren<ScrollRect>();
                foreach (string key in new[] { "成绩 50", "回放 50" })
                {
                    hud.RestoreRankPosition(key, 0);
                    yield return null;
                    Assert.AreEqual(key, EventSystem.current.currentSelectedGameObject.name);
                    Assert.AreEqual(49 * 72f, list.content.anchoredPosition.y, 1f);
                }
                hud.RestoreRankPosition("成绩 1", 0);
                Assert.AreEqual(1f, hud.RankPosition().Item2, .001f);
            }
            finally
            {
                Object.Destroy(events);
                Object.Destroy(hud.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator MenuAndBoardCanRenderWithChineseFont()
        {
            var camera = new GameObject("TestCamera", typeof(Camera)); camera.tag = "MainCamera";
            var hud = new GameObject("TestHud").AddComponent<GameHud>(); hud.Initialize();
            hud.Menu(0, () => { }, null, null, "", null, () => { }, () => { }, () => { });
            yield return null;
            Assert.IsNotNull(TMP_Settings.instance);
            TextMeshProUGUI[] labels = hud.GetComponentsInChildren<TextMeshProUGUI>();
            Assert.IsTrue(System.Array.Exists(labels, label => label.text == "开始游戏"));
            foreach (TextMeshProUGUI label in labels)
            {
                Assert.IsNotNull(label.font); Assert.IsTrue(label.font.HasCharacter('棋', false, true));
            }
            var rows = new string[21]; for (int y = 0; y < 21; y++) rows[y] = new string('.', 21);
            rows[10] = "..........S..........";
            GameState state = GameEngine.CreateGame(new MapDefinition { id = "test", name = "测试", rows = rows }, new Rules(), 1);
            var board = new GameObject("TestBoard").AddComponent<BoardView>(); board.Initialize(state);
            yield return null;
            Assert.AreEqual(board.World(state.position), board.PlayerPosition);
            Object.Destroy(hud.gameObject); Object.Destroy(board.gameObject); Object.Destroy(camera);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator OnlyTheMinimapUsesCompactArt()
        {
            var camera = new GameObject("CrestCamera", typeof(Camera));
            camera.tag = "MainCamera";
            var rows = new string[21];
            for (int i = 0; i < rows.Length; i++) rows[i] = new string('.', 21);
            rows[10] = "..........S..........";
            var state = GameEngine.CreateGame(new MapDefinition { id = "test", name = "测试", rows = rows }, new Rules(), 1);
            try
            {
                foreach (var piece in new[] { PieceAppearance.Frost, PieceAppearance.Phoenix, PieceAppearance.MoonDragon })
                {
                    var board = new GameObject("CrestBoard").AddComponent<BoardView>();
                    try
                    {
                        board.Initialize(state, piece);
                        var body = board.transform.Find("Root/Player/Body").GetComponent<SpriteRenderer>();
                        board.Frame(new Rect(0, 0, 240, 240), miniMap: true);
                        var compact = body.sprite;
                        Assert.AreEqual("BoardCrests.png", compact.texture.name);
                        Assert.AreEqual(piece.ToString(), compact.name);
                        board.Frame(new Rect(0, 0, 600, 600));
                        Assert.AreEqual("Relic-" + piece + ".png", body.sprite.texture.name);
                        Assert.GreaterOrEqual(body.sprite.rect.width, 1200);
                        Assert.AreEqual(body.sprite.rect.width, body.sprite.rect.height);
                        Assert.AreEqual(compact.bounds.size, body.sprite.bounds.size);
                        board.Frame(new Rect(0, 0, 300, 300), miniMap: true);
                        Assert.AreSame(compact, body.sprite);
                    }
                    finally { Object.Destroy(board.gameObject); }
                    yield return null;
                }
            }
            finally { Object.Destroy(camera); }
        }

        [UnityTest]
        public IEnumerator DialogKeepsFocusInsideAndReturnsToMenuAction()
        {
            var events = new GameObject("UI", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var hud = new GameObject("HUD").AddComponent<GameHud>();
            try
            {
                hud.Initialize();
                hud.Menu(8, () => { }, () => { }, null, "", null, () => { }, () => { }, () => { });
                var system = events.GetComponent<EventSystem>();
                GameObject resume = system.currentSelectedGameObject;
                Assert.AreEqual(UiText.Get("menu.continue"), resume.GetComponentInChildren<TextMeshProUGUI>().text);
                hud.OpenModal(UiText.Get("menu.difficulty"));
                hud.DifficultyOption("标准", "标准地图", () => { }, true);
                Assert.IsFalse(resume.GetComponent<Button>().IsInteractable());
                Assert.AreNotSame(resume, system.currentSelectedGameObject);
                hud.CloseModal();
                Assert.AreSame(resume, system.currentSelectedGameObject);
                Assert.IsTrue(resume.GetComponent<Button>().IsInteractable());
            }
            finally
            {
                Object.Destroy(hud.gameObject);
                Object.Destroy(events);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator AppearancePickerSavesTheChoiceAndUsesItOnTheBoard()
        {
            string directory = Path.Combine(Path.GetTempPath(), "SanBuQiAppearance-" + System.Guid.NewGuid().ToString("N"));
            var store = new SettingsRepository(directory);
            PlayerSettings settings = store.Load();
            string content = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Content");
            MapCatalog catalog = ContentLoader.Load(content, out Rules rules);
            var repository = new FileRepository(Path.Combine(directory, "Runs"));
            var session = new GameSession(catalog, rules, repository, 42);
            var events = new GameObject("AppearanceTestUi", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var camera = new GameObject("AppearanceTestCamera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            var presenter = new GameObject("AppearanceTestPresenter").AddComponent<GamePresenter>();
            Button FindButton(string key) => System.Array.Find(presenter.GetComponentsInChildren<Button>(),
                button => button.GetComponentInChildren<TextMeshProUGUI>().text == UiText.Get(key));
            try
            {
                presenter.Initialize(session, settings, () => store.Save(settings), _ => Assert.Fail("Appearance stays on the main menu."));
                Button entry = FindButton("menu.appearance");
                entry.Select();
                entry.onClick.Invoke();
                Assert.IsTrue(presenter.GetComponentInChildren<GameHud>().AppearanceOpen);
                Assert.IsFalse(entry.gameObject.activeInHierarchy);
                foreach (var option in new[] { ("appearance.jade", "Jade"), ("appearance.chalcedony", "Chalcedony"),
                    ("appearance.amethyst", "Amethyst"), ("appearance.frost", "Frost"),
                    ("appearance.phoenix", "Phoenix"), ("appearance.dragon", "MoonDragon") })
                {
                    Button card = FindButton(option.Item1);
                    Assert.IsTrue(System.Array.Exists(card.GetComponentsInChildren<Image>(),
                        image => image.sprite != null && image.sprite.name == option.Item2));
                }

                FindButton("appearance.jade").Select();
                Assert.AreEqual(PieceAppearance.Default, store.Load().pieceAppearance);
                FindButton("appearance.apply").onClick.Invoke();
                Assert.AreEqual(PieceAppearance.Jade, store.Load().pieceAppearance);
                FindButton("appearance.default").onClick.Invoke();
                Assert.AreEqual(PieceAppearance.Jade, store.Load().pieceAppearance);
                FindButton("appearance.apply").onClick.Invoke();
                Assert.AreEqual(PieceAppearance.Default, store.Load().pieceAppearance);
                Button amethyst = FindButton("appearance.amethyst");
                amethyst.onClick.Invoke();
                FindButton("appearance.apply").onClick.Invoke();
                Assert.IsTrue(System.Array.Exists(amethyst.GetComponentsInChildren<TextMeshProUGUI>(),
                    label => label.text == UiText.Get("appearance.selected")));
                FindButton("appearance.chalcedony").onClick.Invoke();
                FindButton("menu.main").onClick.Invoke();
                Assert.AreSame(entry.gameObject, events.GetComponent<EventSystem>().currentSelectedGameObject);
                Assert.IsFalse(repository.HasRun);
                Assert.AreEqual(SessionMode.Menu, session.Mode);
                Object.Destroy(presenter.gameObject);
                yield return null;

                PlayerSettings reloaded = store.Load();
                Assert.AreEqual(PieceAppearance.Amethyst, reloaded.pieceAppearance);
                session.StartNewGame();
                presenter = new GameObject("AppearanceTestBoardPresenter").AddComponent<GamePresenter>();
                presenter.Initialize(session, reloaded, () => store.Save(reloaded), _ => { });
                Transform player = presenter.GetComponentInChildren<BoardView>().transform.Find("Root/Player");
                Assert.AreEqual("Amethyst", player.Find("Body").GetComponent<SpriteRenderer>().sprite.name);
                Assert.IsNotNull(player.Find("NextPush"));
                Assert.IsNull(player.Find("Ring"));
            }
            finally
            {
                if (presenter != null) Object.Destroy(presenter.gameObject);
                Object.Destroy(events);
                Object.Destroy(camera);
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator TutorialDirectionKeyCollectsLightAndAdvancesAutomatically()
        {
            string content = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Content");
            var catalog = ContentLoader.Load(content, out Rules rules);
            var repository = new FileRepository(Path.Combine(Path.GetTempPath(), "SanBuQiTutorial-" + System.Guid.NewGuid().ToString("N")));
            var session = new GameSession(catalog, rules, repository, 42);
            session.StartTutorial(TutorialPart.Score);

            var camera = new GameObject("TutorialTestCamera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            var presenter = new GameObject("TutorialTestPresenter").AddComponent<GamePresenter>();
            InputSettings.UpdateMode previousMode = InputSystem.settings.updateMode;
            InputSettings.BackgroundBehavior previousBackground = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            InputSettings.EditorInputBehaviorInPlayMode previousEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                string destination = null;
                presenter.Initialize(session, new PlayerSettings(), () => { }, scene => destination = scene);
                yield return new WaitForSecondsRealtime(.6f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
                InputSystem.Update();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();

                Assert.AreEqual(1, session.Snapshot.score);
                Assert.AreEqual(SessionMode.Finished, session.Mode);
                Assert.IsNull(destination);
                float deadline = Time.realtimeSinceStartup + 5f;
                while (destination == null && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.AreEqual("Game", destination);
                Assert.AreEqual(TutorialPart.Turn, session.ActiveTutorial);
                Assert.IsFalse(repository.HasRun);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.updateMode = previousMode;
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditor;
#endif
                Object.Destroy(presenter.gameObject);
                Object.Destroy(camera);
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void KeyboardProducesOneCommandPerPress()
        {
            InputSettings.UpdateMode previousMode = InputSystem.settings.updateMode;
            InputSettings.BackgroundBehavior previousBackground = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            InputSettings.EditorInputBehaviorInPlayMode previousEditor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var events = new GameObject("TestPointerUI", typeof(EventSystem), typeof(InputSystemUIInputModule));
            GameInput.ConfigurePointerUi(events.GetComponent<InputSystemUIInputModule>());
            try
            {
                using (var input = new GameInput(new PlayerSettings()))
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); InputSystem.Update();
                    Assert.IsTrue(keyboard.wKey.isPressed, "Simulated W event must reach the keyboard device.");
                    Assert.AreEqual(GameCommand.Up, input.ReadCommand());
                    InputSystem.Update(); Assert.IsNull(input.ReadCommand());
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow)); InputSystem.Update();
                    Assert.AreEqual(GameCommand.Right, input.ReadCommand());
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space)); InputSystem.Update();
                    Assert.AreEqual(GameCommand.Settle, input.ReadCommand());
                }
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                Object.DestroyImmediate(events);
                InputSystem.settings.updateMode = previousMode;
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditor;
#endif
            }
        }

        [UnityTest]
        public IEnumerator DeathReviewPlaysOneStepAndReturnsToTheOriginalResult()
        {
            string directory = Path.Combine(Path.GetTempPath(), "SanBuQiDeathReview-" + System.Guid.NewGuid().ToString("N"));
            var repository = new FileRepository(directory);
            var rules = new Rules { initialHealth = 1, hungerSteps = 1 };
            var rows = new string[21];
            for (int y = 0; y < rows.Length; y++) rows[y] = new string('.', 21);
            rows[10] = "..........S..........";
            var map = new MapDefinition { id = "test", name = "测试", rows = rows };
            var session = new GameSession(new MapCatalog(new[] { map }, rules), rules, repository, 42);
            session.StartNewGame();
            foreach (GameCommand command in new[] { GameCommand.Right, GameCommand.Left, GameCommand.Up, GameCommand.Down })
            {
                GameState state = session.Snapshot;
                if (state.lights.Contains(GameEngine.Offset(state.position, (Direction)command))) continue;
                session.Submit(command);
                session.CompletePresentation();
                break;
            }
            Assert.AreEqual(SessionMode.Finished, session.Mode);
            string final = StateAudit.Fingerprint(session.Snapshot);
            var camera = new GameObject("ReviewCamera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            var presenter = new GameObject("ReviewPresenter").AddComponent<GamePresenter>();
            Button FindButton(string key) => System.Array.Find(presenter.GetComponentsInChildren<Button>(),
                button => button.GetComponentInChildren<TextMeshProUGUI>().text == UiText.Get(key));
            try
            {
                presenter.Initialize(session, new PlayerSettings(), () => { }, _ => Assert.Fail("Review should stay in the Game scene."));
                float deadline = Time.realtimeSinceStartup + 10f;
                while (FindButton("replay.deathReview") == null && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsNotNull(FindButton("replay.deathReview"));
                FindButton("replay.deathReview").onClick.Invoke();
                Assert.AreEqual(ReplayOrigin.Result, session.ReplaySource);
                deadline = Time.realtimeSinceStartup + 5f;
                while (session.Mode != SessionMode.ReplayFinished && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.AreEqual(SessionMode.ReplayFinished, session.Mode);
                Assert.AreEqual(1, session.ReplayCursor);
                FindButton("replay.previousDamage").onClick.Invoke();
                Assert.AreEqual(0, session.ReplayCursor);
                Assert.AreEqual(1, session.Snapshot.health);
                FindButton("replay.backToResult").onClick.Invoke();
                Assert.AreEqual(SessionMode.Finished, session.Mode);
                Assert.AreEqual(final, StateAudit.Fingerprint(session.Snapshot));
                Assert.IsFalse(repository.HasReplay);
            }
            finally
            {
                Object.Destroy(presenter.gameObject);
                Object.Destroy(camera);
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }
    }
}
