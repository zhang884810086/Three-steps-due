using System;
using System.Collections;
using SanBuQi.Application;
using SanBuQi.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SanBuQi.Presentation
{
    // 把会话接到输入、棋盘和界面上。每个场景建一个，场景切换时销毁。
    public sealed class GamePresenter : MonoBehaviour
    {
        private GameSession session;
        private PlayerSettings settings;
        private Action saveSettings;
        private Action<string> navigate;
        private GameInput input;
        private GameHud hud;
        private BoardView board;
        private FeedbackPlayer feedback;
        private Action escape;      // 弹窗打开时 Esc 做什么；为空表示这个弹窗不能用 Esc 关
        private bool animating;
        private bool endShown;
        private int replaySpeed = 1;
        private bool stepping;
        private Coroutine playback;
        private int bestBefore;
        private int closedAtFrame = -1;
        private string lastNotice = "";

        public void Initialize(GameSession session, PlayerSettings settings, Action saveSettings, Action<string> navigate)
        {
            this.session = session; this.settings = settings; this.saveSettings = saveSettings; this.navigate = navigate;
            input = new GameInput(settings);
            feedback = gameObject.AddComponent<FeedbackPlayer>();
            feedback.Initialize();
            bestBefore = session.BestScore;
            BuildHud();
        }

        private void BuildHud()
        {
            Shapes.SetUseSprites(settings.useSprites);
            EnsureTheme(settings.uiTheme);
            hud = new GameObject("HUD").AddComponent<GameHud>();
            hud.transform.SetParent(transform);
            hud.Initialize();
            if (SceneManager.GetActiveScene().name == "Ranks")
            {
                session.NoteRankStatus();
                hud.Ranks(session.RankMode, session.RankMapId, session.RankBoard, session.RankStatus, session.RankedMaps(), session.RankRows(),
                    runId => Go(() => session.StartLeaderboardReplay(runId)),
                    (mode, map, board) => { session.RankMode = mode; session.RankMapId = map; session.RankBoard = board; RebuildHud(); },
                    ToMenu);
            }
            else if (SceneManager.GetActiveScene().name == "Replay")
            {
                hud.ReplayLibrary(session.ListReplays(), index => Go(() => session.StartReplay(index)), ConfirmDeleteReplay, ToMenu);
            }
            else if (session.Mode == SessionMode.Menu)
            {
                hud.Menu(session.BestScore, NewGameFromMenu,
                    session.HasRun ? (Action)(() => Go(session.ContinueGame)) : null,
                    session.HasReplay ? (Action)(() => navigate("Replay")) : null,
                    "",
                    () => navigate("Ranks"),
                    () => Settings(null), () => Help(null), UnityEngine.Application.Quit);
            }
            else
            {
                GameState state = session.Snapshot;
                if (board == null)
                {
                    board = new GameObject("Board").AddComponent<BoardView>();
                    board.transform.SetParent(transform);
                    board.Initialize(state);
                }
                hud.Game(state, session.IsReplay, session.IsReplay ? (Action)ToggleReplay : Pause, () => Submit(GameCommand.Settle), SaveReplay, CycleSpeed, StepBack, StepForward, session.IsReplay ? (Action)ToReplayList : null, session.RankingReplay ? UiText.Get("rank.back") : null);
                hud.UpdateState(state, bestBefore);
                if (session.IsReplay) hud.SetReplayProgress(state.steps, session.ReplayLength);
                hud.SetSpeed(replaySpeed);
                hud.SetControls(SettleKey);
                board.Frame(hud.BoardArea);
                StarSky.Fit(Camera.main);
            }
            lastNotice = session.Notice;
            hud.SetNotice(lastNotice);
        }

        private float nextRankCheck;
        private void RefreshRanksView()
        {
            if (Time.unscaledTime < nextRankCheck) return;
            nextRankCheck = Time.unscaledTime + 1f;
            session.RefreshPublicRanks(() =>
            {
                if (this != null && SceneManager.GetActiveScene().name == "Ranks") RebuildHud();
            });
        }

        private string SettleKey => string.Equals(settings.bindings[4], "<Keyboard>/space", StringComparison.OrdinalIgnoreCase)
            ? "空格" : input.BindingName(4);

        private void Update()
        {
            if (session == null || hud == null || Time.frameCount == closedAtFrame) return;
            // 标题界面没有棋盘。换场景前模式可能已经变成回放，这里不能去演。
            if (board == null)
            {
                if (SceneManager.GetActiveScene().name == "Ranks") RefreshRanksView();
                if (hud.ModalOpen && input.PausePressed) escape?.Invoke();
                if (session.Notice != lastNotice) { lastNotice = session.Notice; hud.SetNotice(lastNotice); }
                return;
            }
            if (input.PausePressed)
            {
                if (hud.ModalOpen) escape?.Invoke();
                else Pause();
                return;
            }
            // 失焦或 Steam 覆盖层会直接把会话暂停，这里补上暂停菜单。
            if (session.Mode == SessionMode.Paused && !hud.ModalOpen) PauseMenu();
            if (session.Mode == SessionMode.Playing && !animating && !hud.ModalOpen)
            {
                GameCommand? command = input.ReadCommand();
                if (command.HasValue) Submit(command.Value);
            }
            if (session.Mode == SessionMode.Replay && session.ReplayPlaying && !animating && !board.Introducing)
            {
                StepResult result = session.AdvanceReplay();
                if (result != null && result.Accepted) playback = StartCoroutine(Animate(result));
            }
            if (!animating && !board.Introducing && !endShown && (session.Mode == SessionMode.Finished || session.Mode == SessionMode.ReplayFinished)) EndMenu();
            if (session.Notice != lastNotice) { lastNotice = session.Notice; hud.SetNotice(lastNotice); }
        }

        private void LateUpdate()
        {
            if (board == null) return;
            board.Frame(hud.BoardArea);
            StarSky.Fit(Camera.main);
        }

        private void Submit(GameCommand command)
        {
            if (board == null || hud.ModalOpen || animating || !session.CanAcceptInput) return;
            board.SkipIntro();
            StepResult result = session.Submit(command);
            if (result == null) return;
            if (result.Accepted) StartCoroutine(Animate(result));
            else
            {
                lastNotice = session.Notice;
                feedback.Refuse(settings.volume);
                hud.SetNotice(result.Reason, 3f);
            }
        }

        // 状态已经由会话提交并保存。这里只按事件顺序把这一步演出来，演完再放开输入。
        private IEnumerator Animate(StepResult result)
        {
            animating = true;
            if (board == null)
            {
                session.CompletePresentation();
                stepping = false;
                animating = false;
                playback = null;
                yield break;
            }
            foreach (GameEvent entry in result.Events)
            {
                while (session.Mode == SessionMode.Paused || ReplayHeld()) yield return null;
                if (entry.Kind == EventKind.Moved || entry.Kind == EventKind.Pushed)
                {
                    Vector3 from = board.World(entry.From), to = board.World(entry.To);
                    float duration = .13f / replaySpeed;
                    for (float time = 0; time < duration;)
                    {
                        if (session.Mode != SessionMode.Paused && !ReplayHeld())
                        {
                            time += Time.unscaledDeltaTime;
                            board.PlayerPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, time / duration));
                        }
                        yield return null;
                    }
                    board.PlayerPosition = to;
                }
                else if (entry.Kind == EventKind.Collected) { board.Collect(entry.To); feedback.Collect(settings.volume, entry.Value > 1); }
                else if (entry.Kind == EventKind.Spawned) board.AddLight(entry.To);
                else if (entry.Kind == EventKind.Settled) feedback.Settle(settings.volume);
                else if (entry.Kind == EventKind.Damaged)
                {
                    if (entry.From != entry.To)
                        yield return board.StartCoroutine(board.Bump(entry.From, entry.To, replaySpeed, () => session.Mode == SessionMode.Paused || ReplayHeld()));
                    yield return feedback.Damage(settings.volume, settings.feedback, hud.SetFlash, board.SetShake);
                }
            }
            board.Sync(result.State);
            hud.UpdateState(result.State, bestBefore);
            if (session.IsReplay) hud.SetReplayProgress(result.State.steps, session.ReplayLength);
            session.CompletePresentation();
            stepping = false;
            animating = false;
            playback = null;
        }

        private bool ReplayHeld() => session.IsReplay && !session.ReplayPlaying && !stepping;

        private void Go(Action begin)
        {
            // 先停掉这份界面，避免它在场景卸掉之前把回放往前推一步。
            enabled = false;
            Attempt(() => { begin(); navigate("Game"); });
            if (this != null) enabled = true;
        }
        private void ToMenu()
        {
            enabled = false;
            if (playback != null) StopCoroutine(playback);
            session.ReturnToMenu();
            navigate("Frontend");
        }

        private void ToReplayList()
        {
            bool ranking = session.RankingReplay;
            enabled = false;
            if (playback != null) StopCoroutine(playback);
            session.ReturnToMenu();
            navigate(ranking ? "Ranks" : "Replay");
        }

        private void RebuildHud()
        {
            if (hud != null) Destroy(hud.gameObject);
            BuildHud();
        }
        private void Close() { hud.CloseModal(); escape = null; closedAtFrame = Time.frameCount; }

        private void NewGameFromMenu()
        {
            if (!session.HasRun) { ChooseDifficulty(Close); return; }
            hud.OpenModal(UiText.Get("menu.unfinished"));
            escape = Close;
            hud.ModalText(UiText.Get("menu.unfinishedBody"), 70);
            hud.ModalButton(UiText.Get("menu.continue"), () => Go(session.ContinueGame), true);
            hud.ModalButton(UiText.Get("menu.abandon"), () => ChooseDifficulty(NewGameFromMenu));
            hud.ModalButton(UiText.Get("menu.back"), Close);
        }

        private void ChooseDifficulty(Action back)
        {
            Action leave = back ?? Close;
            hud.OpenModal(UiText.Get("menu.difficulty"));
            escape = leave;
            hud.DifficultyOption(UiText.Get("menu.easy"), UiText.Get("menu.easyBody"), () => Go(session.StartNewGame), true);
            hud.DifficultyOption(UiText.Get("menu.hard"), UiText.Get("menu.hardBody"),
                () => Go(() => session.StartNewGameForDifficulty("hard")), false, true);
            hud.DifficultyOption(UiText.Get("menu.extreme"), UiText.Get("menu.extremeBody"),
                () => Go(() => session.StartNewGameForDifficulty("extreme")), false, true);
            hud.ModalButton(UiText.Get("menu.back"), leave);
        }

        private void Pause()
        {
            session.Pause();
            if (session.Mode == SessionMode.Paused) PauseMenu();
        }

        private void Resume() { session.Resume(); Close(); }

        private void PauseMenu()
        {
            hud.OpenModal(UiText.Get(session.IsReplay ? "replay.paused" : "game.paused"));
            escape = Resume;
            hud.ModalButton(UiText.Get("game.resume"), Resume, true);
            if (!session.IsReplay) hud.ModalButton(UiText.Get("game.restart"), ConfirmRestart);
            hud.ModalButton(UiText.Get("menu.settings"), () => Settings(PauseMenu));
            hud.ModalButton(UiText.Get("menu.help"), () => Help(PauseMenu));
            if (session.IsReplay) hud.ModalButton(session.RankingReplay ? UiText.Get("rank.back") : UiText.Get("replay.leave"), ToReplayList);
            else hud.ModalButton(UiText.Get("menu.main"), ToMenu);
        }

        private void ConfirmRestart()
        {
            hud.OpenModal(UiText.Get("game.restartTitle"));
            escape = PauseMenu;
            hud.ModalText(UiText.Get("game.restartBody"), 70);
            hud.ModalButton(UiText.Get("game.restartYes"), () => ChooseDifficulty(ConfirmRestart));
            hud.ModalButton(UiText.Get("menu.back"), PauseMenu, true);
        }

        private void EndMenu()
        {
            endShown = true;
            escape = null;
            GameState state = session.Snapshot;
            if (session.IsReplay)
            {
                hud.OpenModal(UiText.Get("replay.ended"));
                hud.ResultSummary(state, false);
                hud.ModalButton(UiText.Get("replay.again"), () => Go(() => session.StartReplay()), true);
                hud.ModalButton(session.RankingReplay ? UiText.Get("rank.back") : UiText.Get("replay.leave"), ToReplayList);
            }
            else
            {
                hud.OpenModal(UiText.Get("game.ended"));
                hud.ResultSummary(state, state.score > bestBefore);
                foreach (string note in session.RankNotes)
                    hud.ModalText(note, 36);
                hud.ModalButton(UiText.Get("game.again"), () => ChooseDifficulty(EndMenu), true);
                hud.ModalButton(UiText.Get("replay.save"), SaveReplay);
                hud.ModalButton(UiText.Get("menu.main"), ToMenu);
            }
        }

        private void SaveReplay()
        {
            if (session.IsReplay) return;
            CommitReplay(session.Mode == SessionMode.Finished ? (Action)EndMenu : null);
        }

        private void ConfirmDeleteReplay(int index)
        {
            string name = "";
            var picks = session.ListReplays();
            for (int i = 0; i < picks.Count; i++)
                if (picks[i].Index == index) name = picks[i].MapName;
            hud.OpenModal(UiText.Get("replay.deleteTitle"));
            escape = Close;
            if (name.Length > 0) hud.ModalText(name, 40);
            hud.ModalButton(UiText.Get("replay.deleteYes"), () =>
            {
                session.DeleteReplay(index);
                if (hud != null) Destroy(hud.gameObject);
                BuildHud();
            }, true);
            hud.ModalButton(UiText.Get("menu.back"), Close);
        }

        private void CommitReplay(Action back)
        {
            bool saved = session.SaveReplay();
            lastNotice = session.Notice;
            hud.SetNotice(saved ? UiText.Get("replay.saved") : lastNotice, saved ? 3f : 0f);
            if (back != null) back();
        }

        private void ToggleReplay()
        {
            if (!session.IsReplay) return;
            bool play = !session.ReplayPlaying;
            session.SetReplayPlaying(play);
            if (!play) stepping = false;
            hud.SetReplayHold(!play);
        }

        private void StepForward()
        {
            if (board == null || hud.ModalOpen || session.Mode != SessionMode.Replay) return;
            session.SetReplayPlaying(false);
            hud.SetReplayHold(true);
            if (animating) ShowReplayFrame();
            stepping = true;
            StepResult result = session.AdvanceReplay();
            if (result != null && result.Accepted) playback = StartCoroutine(Animate(result));
            else stepping = false;
        }

        private void StepBack()
        {
            if (board == null || hud.ModalOpen || session.Mode != SessionMode.Replay) return;
            session.SetReplayPlaying(false);
            hud.SetReplayHold(true);
            CancelPlayback();
            session.RewindReplay();
            ShowReplayFrame();
        }

        // 停掉正在演的这一步，并把棋盘画到会话里已经落下的那一格。
        private void ShowReplayFrame()
        {
            CancelPlayback();
            if (board == null) return;
            board.CutTo(session.Snapshot);
            hud.SetFlash(0f);
            hud.UpdateState(session.Snapshot, bestBefore);
            hud.SetReplayProgress(session.Snapshot.steps, session.ReplayLength);
        }

        private void CancelPlayback()
        {
            Coroutine running = playback;
            playback = null;
            if (running != null) StopCoroutine(running);
            stepping = false;
            animating = false;
            session.CompletePresentation();
        }

        private void CycleSpeed()
        {
            replaySpeed = replaySpeed == 1 ? 2 : replaySpeed == 2 ? 4 : 1;
            hud.SetSpeed(replaySpeed);
        }

        // back 是离开时要回到的弹窗。从主菜单进来时为空，直接关掉。
        private void Help(Action back)
        {
            Action leave = back ?? Close;
            Rules rules = session.Rules;
            hud.OpenModal(UiText.Get("menu.help"), true);
            escape = leave;
            hud.ModalColumns(
                UiText.Format("help.left", rules.initialLimit, SettleKey),
                UiText.Format("help.right", rules.settleCost, rules.bonusEvery, rules.hungerSteps,
                    rules.initialHealth, rules.limitEvery, rules.maximumLimit));
            hud.ModalButton(UiText.Get("menu.back"), leave, true);
        }

        private void Settings(Action back)
        {
            hud.OpenModal(UiText.Get("menu.settings"));
            escape = () => CloseSettings(back);
            hud.ModalSlider(UiText.Get("settings.volume"), settings.volume, value => settings.volume = value);
            hud.ModalSlider(UiText.Get("settings.feedback"), settings.feedback, value => settings.feedback = value);
            hud.ModalButton(UiText.Get(settings.fullscreen ? "settings.windowed" : "settings.fullscreen"), () => {
                settings.fullscreen = !settings.fullscreen;
                DisplayMode.Apply(settings.fullscreen);
                Settings(back);
            });
            hud.ModalButton(UiText.Get(settings.useSprites ? "settings.graphicsCode" : "settings.graphicsSprites"), () => {
                settings.useSprites = !settings.useSprites;
                if (!TrySave()) { settings.useSprites = !settings.useSprites; return; }
                RefreshAppearance(back);
            });
            hud.ModalButton(UiText.Get(settings.uiTheme == "warm" ? "settings.themeCool" : "settings.themeWarm"), () => {
                string previous = settings.uiTheme;
                settings.uiTheme = previous == "warm" ? "modern-flat" : "warm";
                if (!TrySave()) { settings.uiTheme = previous; return; }
                RefreshAppearance(back);
            });
            hud.ModalText(UiText.Get("settings.keys"), 30);
            string[] names = UiText.Get("settings.keyNames").Split(',');
            for (int i = 0; i < names.Length; i++) names[i] += "  " + input.BindingName(i);
            hud.ModalChoices(names, index => {
                hud.SetNotice(UiText.Get("settings.rebind"));
                hud.SetBindingCapture(true);
                input.Rebind(index, settings, duplicate => StartCoroutine(FinishBinding(back, duplicate)));
            });
            hud.ModalButton(UiText.Get("settings.save"), () => CloseSettings(back), true);
        }

        private IEnumerator FinishBinding(Action back, bool duplicate)
        {
            // 绑定 Enter 或方向键时，等本次按键事件结束再把导航交还给菜单。
            yield return null;
            Settings(back);
            hud.SetControls(SettleKey);
            hud.SetNotice(duplicate ? UiText.Get("settings.duplicate") : "", 4f);
        }

        private void RefreshAppearance(Action back)
        {
            hud.gameObject.SetActive(false);
            Destroy(hud.gameObject);
            BuildHud();
            Settings(back);
        }

        private void CloseSettings(Action back)
        {
            if (input.IsRebinding) return;
            if (!TrySave()) return;
            hud.SetNotice("");
            if (back != null) back(); else Close();
        }

        private void Attempt(Action action)
        {
            try { action(); }
            catch (Exception error) { hud.SetNotice(error.Message); Debug.LogException(error); }
        }

        private bool TrySave()
        {
            try { saveSettings(); return true; }
            catch (Exception error) { hud.SetNotice(error.Message); Debug.LogException(error); return false; }
        }

        private static void EnsureTheme(string themeName)
        {
            if (UIThemeManager.Instance == null)
                new GameObject("UITheme").AddComponent<UIThemeManager>();
            UIThemeManager.Instance.LoadTheme(string.IsNullOrEmpty(themeName) ? "modern-flat" : themeName);
        }

        private void OnDestroy()
        {
            input?.Dispose();
            StopAllCoroutines();
            session?.CompletePresentation();
        }
    }

    // 窗口和全屏的切换。全屏用桌面分辨率，窗口默认 1440×900，屏幕放不下就按比例缩小。
    public static class DisplayMode
    {
        public static void Apply(bool fullscreen)
        {
            int screenWidth = Display.main.systemWidth, screenHeight = Display.main.systemHeight;
            if (fullscreen) { Screen.SetResolution(screenWidth, screenHeight, FullScreenMode.FullScreenWindow); return; }
            float scale = Mathf.Min(1, (screenWidth - 120) / 1440f, (screenHeight - 160) / 900f);
            Screen.SetResolution(Mathf.RoundToInt(1440 * scale), Mathf.RoundToInt(900 * scale), FullScreenMode.Windowed);
        }
    }
}
