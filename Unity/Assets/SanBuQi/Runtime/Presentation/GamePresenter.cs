using System;
using System.Collections;
using SanBuQi.Application;
using SanBuQi.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SanBuQi.Presentation
{
    // 把会话接到输入、棋盘和界面上。每个场景建一个，场景切换时销毁。
    public sealed partial class GamePresenter : MonoBehaviour
    {
        private static readonly TutorialPart[] TutorialParts = (TutorialPart[])Enum.GetValues(typeof(TutorialPart));
        private const float TutorialResultSeconds = 2.2f;
        private const float TutorialFadeSeconds = .36f;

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
        private bool deathReviewPending;
        private Coroutine playback;
        private Coroutine tutorialTransition;
        private bool tutorialFading;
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
                if(session.WeeklyTab) { BuildWeekly(); return; }
                var maps = session.RankedMaps();
                session.NoteRankStatus();
                hud.Ranks(session.RankMode, session.RankMapId, session.RankBoard, session.RankStatus, maps, session.RankRows(),
                    runId => Go(() => session.StartLeaderboardReplay(runId)),
                    (mode, map, board) => { session.RankMode = mode; session.RankMapId = map; session.RankBoard = board; RebuildHud(); },
                    ToMenu, SetPeriod);
                hud.RestoreRankPosition(session.RankFocus,session.RankScroll);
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
                    () => Settings(null), () => Help(null), UnityEngine.Application.Quit, () => StartTutorial(TutorialParts[0]),
                    Appearance, settings.pieceAppearance);
            }
            else
            {
                GameState state = session.Snapshot;
                if (board == null)
                {
                    board = new GameObject("Board").AddComponent<BoardView>();
                    board.transform.SetParent(transform);
                    board.Initialize(state, settings.pieceAppearance);
                }
                if (session.ActiveTutorial is TutorialPart part) BuildTutorialHud(state, part);
                else hud.Game(state, session.IsReplay, session.IsReplay ? (Action)ToggleReplay : Pause,
                    () => Submit(GameCommand.Settle), SaveReplay, CycleSpeed, StepBack, StepForward,
                    session.IsReplay ? (Action)LeaveReplay : null, session.IsReplay ? ReplayReturnLabel : null,
                    () => JumpToDamage(false), () => JumpToDamage(true));
                if (!session.ActiveTutorial.HasValue)
                    hud.EnableBoardZoom(settings.boardZoom, settings.pieceAppearance, SaveZoom,
                        board.Introducing && state.steps == 0);
                hud.UpdateState(state, bestBefore);
                if (session.IsReplay)
                {
                    hud.SetReplayProgress(state.steps, session.ReplayLength);
                    RefreshReplayControls();
                }
                hud.SetSpeed(replaySpeed);
                hud.SetControls(SettleKey);
                hud.FrameBoard(board);
                StarSky.Fit(Camera.main);
                if (session.ActiveTutorial is TutorialPart lesson)
                {
                    ShowTutorialInstruction(lesson, state);
                    tutorialFading = true;
                    tutorialTransition = StartCoroutine(EnterTutorial());
                }
            }
            lastNotice = session.Notice;
            hud.SetNotice(lastNotice);
        }


        private string SettleKey => string.Equals(settings.bindings[4], "<Keyboard>/space", StringComparison.OrdinalIgnoreCase)
            ? "空格" : input.BindingName(4);

        private void Update()
        {
            if (session == null || hud == null || Time.frameCount == closedAtFrame) return;
            // 标题界面没有棋盘。换场景前模式可能已经变成回放，这里不能去演。
            if (board == null)
            {
                if (SceneManager.GetActiveScene().name == "Ranks") {
                    hud.RankKeyboard();
                    if(session.WeeklyTab) ReadWeekly(); else if(!hud.ModalOpen) RefreshRanksView();
                    if(input.PausePressed && hud.ModalOpen && escape==null){hud.CloseModal();return;}
                    if (input.PausePressed && !hud.ModalOpen)
                    {
                        if (session.WeeklyTab && session.PreviousWeek) ToggleHistory();
                        else ToMenu();
                        return;
                    }
                }
                if ((hud.ModalOpen || hud.AppearanceOpen) && input.PausePressed) escape?.Invoke();
                if (session.Notice != lastNotice) { lastNotice = session.Notice; hud.SetNotice(lastNotice); }
                return;
            }
            if (input.PausePressed)
            {
                if (hud.ModalOpen) escape?.Invoke();
                else if (!hud.CloseSkinView()) Pause();
                return;
            }
            // 失焦或 Steam 覆盖层会直接把会话暂停，这里补上暂停菜单。
            if (session.Mode == SessionMode.Paused && !hud.ModalOpen) PauseMenu();
            if (session.Mode == SessionMode.Playing && !animating && !hud.ModalOpen)
            {
                GameCommand? command = input.ReadCommand();
                if (command.HasValue) Submit(command.Value);
            }
            if (session.IsReplay) UpdateReplay();
            if (!animating && !board.Introducing && !endShown && session.Mode == SessionMode.Finished) EndMenu();
            if (session.Notice != lastNotice) { lastNotice = session.Notice; hud.SetNotice(lastNotice); }
        }

        private void SaveZoom(int level)
        {
            if (settings.boardZoom == level) return;
            settings.boardZoom = level;
            TrySave();
        }

        private void LateUpdate()
        {
            if (board == null) return;
            hud.FrameBoard(board);
            StarSky.Fit(Camera.main);
            hud.LayoutTutorialGuide();
        }

        private void Submit(GameCommand command)
        {
            if (board == null || hud.ModalOpen || animating || tutorialFading || !session.CanAcceptInput) return;
            hud.HideSkin();
            board.SkipIntro();
            StepResult result = session.Submit(command, saveDuringPresentation: true);
            bool tutorial = session.ActiveTutorial.HasValue;
            if (result == null)
            {
                if (tutorial) hud.SetNotice(UiText.Get("tutorial.tryKey"), 2f);
                return;
            }
            if (tutorial) hud.SetNotice("");
            if (result.Accepted)
            {
                if (tutorial) hud.LockTutorialGuide();
                playback = StartCoroutine(Animate(result));
            }
            else
            {
                lastNotice = session.Notice;
                feedback.Refuse(settings.volume);
                if (!tutorial || session.Mode != SessionMode.Finished) hud.SetNotice(result.Reason, 3f);
            }
        }

        // 状态已经由会话提交。这里只按事件顺序演出这一步，演完再放开输入。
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
                    float duration = (session.ActiveTutorial.HasValue ? .28f : .13f) / replaySpeed;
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
                else if (entry.Kind == EventKind.Collected) { board.Collect(entry.To); hud.SkinPickup(); feedback.Collect(settings.volume, entry.Value > 1); }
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
            if (session.ActiveTutorial is TutorialPart part && session.TutorialCommand.HasValue)
                ShowTutorialInstruction(part, result.State);
            while (session.SavingStep) yield return null;
            session.CompletePresentation();
            stepping = false;
            animating = false;
            playback = null;
            if (session.IsReplay && result.State.steps == session.ReplayLength) session.AdvanceReplay();
        }

        private bool ReplayHeld() => session.IsReplay && !session.ReplayPlaying && !stepping;

        private void RememberRank() {
            if(hud!=null && SceneManager.GetActiveScene().name=="Ranks")
                (session.RankFocus,session.RankScroll)=hud.RankPosition();
        }
        private void Go(Action begin)
        {
            // 先停掉这份界面，避免它在场景卸掉之前把回放往前推一步。
            enabled = false;
            RememberRank();
            Attempt(() => { begin(); navigate("Game"); });
            if (this != null) enabled = true;
        }
        private void ToMenu()
        {
            enabled = false;
            CancelTutorialTransition();
            if (playback != null) StopCoroutine(playback);
            session.ReturnToMenu();
            navigate("Frontend");
        }


        private void RebuildHud(bool remember = true)
        {
            if (hud != null)
            {
                if (remember) RememberRank();
                hud.gameObject.SetActive(false);
                Destroy(hud.gameObject);
            }
            BuildHud();
        }
        private void Close() { hud.CloseModal(); escape = null; closedAtFrame = Time.frameCount; }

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
