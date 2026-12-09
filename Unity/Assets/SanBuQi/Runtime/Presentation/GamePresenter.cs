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
                session.NoteRankStatus();
                hud.Ranks(session.RankMode, session.RankMapId, session.RankBoard, session.RankStatus, session.RankedMaps(), session.RankRows(),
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
                hud.UpdateState(state, bestBefore);
                if (session.IsReplay)
                {
                    hud.SetReplayProgress(state.steps, session.ReplayLength);
                    RefreshReplayControls();
                }
                hud.SetSpeed(replaySpeed);
                hud.SetControls(SettleKey);
                board.Frame(hud.BoardArea);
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

        private WeeklyBoard weeklyData;
        private string weeklyStatus="";
        private int weeklyRequest;
        private bool weeklyBusy;
        private float weeklyRefresh;
        private void SetPeriod(bool weekly) {
            weeklyRequest++;weeklyBusy=false;session.WeeklyTab=weekly;weeklyRefresh=0;RebuildHud();
        }
        private void BuildWeekly() {
            string mode=session.WeeklyMode;
            if(weeklyData==null && session.Weekly!=null) {
                weeklyData=session.Weekly.Cached(mode,session.PreviousWeek);
                if(weeklyData!=null)weeklyStatus="缓存 · "+DateTimeOffset.FromUnixTimeSeconds(weeklyData.fetched).LocalDateTime.ToString("MM/dd HH:mm");
            }
            hud.Ranks(mode,weeklyData?.map,Rankings.Score,session.Weekly==null?"周榜服务尚未连接":weeklyStatus,null,weeklyData?.rows,
                token=>Go(()=>session.WatchWeekly(token,weeklyData.map,mode)),
                (next,map,board)=>{session.WeeklyMode=next;ResetWeekly();},ToMenu,SetPeriod,true,session.PreviousWeek,weeklyData,
                weeklyData==null?null:session.WeeklyMap(weeklyData.map),weeklyData!=null && session.Weekly!=null?(Action)ConfirmWeekly:null,
                ()=>{session.PreviousWeek=!session.PreviousWeek;ResetWeekly();},()=>{
                    hud.OpenModal("周榜奖励");escape=Close;
                    hud.ModalText("困难榜、极限榜分别发奖，可以同时获得。",64);
                    hud.ModalText("第 1 名  20 棋印     第 2–3 名  15 棋印\n第 4–10 名  10 棋印     第 11–100 名  5 棋印",100);
                    hud.ModalButton("返回",Close,true);
                },()=>weeklyRefresh=0);
            hud.RestoreRankPosition(session.RankFocus,session.RankScroll);
        }
        private void ResetWeekly() { weeklyRequest++;weeklyBusy=false;weeklyData=null;weeklyStatus="正在读取";weeklyRefresh=0;RebuildHud(); }
        private async void ReadWeekly() {
            if(session.Weekly==null || weeklyBusy || hud.ModalOpen || Time.unscaledTime<weeklyRefresh) return;
            weeklyBusy=true;int request=++weeklyRequest;
            try {
                await session.Weekly.Flush();
                var result=await session.Weekly.Request("board",session.WeeklyMode,session.PreviousWeek);
                if(this==null || request!=weeklyRequest)return;
                foreach(var row in result.rows) row.CanWatch=row.Self && session.HasWeeklyReplay(row.RunId);
                weeklyData=result;weeklyStatus="更新于 "+DateTime.Now.ToString("HH:mm")+"    周榜棋印 "+result.balance;
            } catch(Exception) { if(this!=null && request==weeklyRequest)weeklyStatus="连接失败，可刷新重试"; }
            if(this==null || request!=weeklyRequest)return;
            weeklyBusy=false;weeklyRefresh=Time.unscaledTime+60;
            if(!hud.ModalOpen)RebuildHud();
        }
        private void ConfirmWeekly() {
            if(!session.HasRun){StartWeekly();return;}
            hud.OpenModal(UiText.Get("menu.unfinished"));escape=Close;
            hud.ModalText(UiText.Get("menu.unfinishedBody"),72);
            hud.ModalButton("保留原局",Close,true);
            hud.ModalButton("放弃原局并参赛",StartWeekly);
        }
        private async void StartWeekly() {
            if(session.Weekly==null)return;
            int request=++weeklyRequest;
            string mode=session.WeeklyMode;
            hud.OpenModal("正在连接周榜");escape=()=>{weeklyRequest++;weeklyBusy=false;Close();};
            hud.ModalButton("取消",escape,true);
            try {
                var data=await session.Weekly.Request("start",mode);
                if(this!=null && request==weeklyRequest)Go(()=>session.StartWeekly(data,mode));
            } catch(Exception) {if(this!=null && request==weeklyRequest){Close();hud.SetNotice("周榜连接失败，请重试");weeklyBusy=false;}}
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
                if (SceneManager.GetActiveScene().name == "Ranks") {
                    hud.RankKeyboard();
                    if(session.WeeklyTab) ReadWeekly(); else if(!hud.ModalOpen) RefreshRanksView();
                    if(input.PausePressed && hud.ModalOpen && escape==null){hud.CloseModal();return;}
                    if(input.PausePressed && !hud.ModalOpen){ToMenu();return;}
                }
                if ((hud.ModalOpen || hud.AppearanceOpen) && input.PausePressed) escape?.Invoke();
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
            if (session.IsReplay) UpdateReplay();
            if (!animating && !board.Introducing && !endShown && session.Mode == SessionMode.Finished) EndMenu();
            if (session.Notice != lastNotice) { lastNotice = session.Notice; hud.SetNotice(lastNotice); }
        }

        private void LateUpdate()
        {
            if (board == null) return;
            board.Frame(hud.BoardArea);
            StarSky.Fit(Camera.main);
            hud.LayoutTutorialGuide();
        }

        private void Submit(GameCommand command)
        {
            if (board == null || hud.ModalOpen || animating || tutorialFading || !session.CanAcceptInput) return;
            board.SkipIntro();
            StepResult result = session.Submit(command);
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
            if (session.ActiveTutorial is TutorialPart part && session.TutorialCommand.HasValue)
                ShowTutorialInstruction(part, result.State);
            session.CompletePresentation();
            stepping = false;
            animating = false;
            playback = null;
            if (session.IsReplay && result.State.steps == session.ReplayLength) session.AdvanceReplay();
        }

        private bool ReplayHeld() => session.IsReplay && !session.ReplayPlaying && !stepping;

        private void RememberRank() {
            if(hud!=null && SceneManager.GetActiveScene().name=="Ranks" && !hud.ModalOpen)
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

        private string ReplayReturnLabel => UiText.Get(session.ReplaySource switch
        {
            ReplayOrigin.Result => "replay.backToResult",
            ReplayOrigin.Leaderboard => "rank.back",
            _ => "replay.leave"
        });

        private void LeaveReplay()
        {
            deathReviewPending = false;
            CancelPlayback();
            if (session.ReplaySource == ReplayOrigin.Result)
            {
                session.ReturnToResult();
                board.CutTo(session.Snapshot);
                RebuildHud();
                EndMenu();
                return;
            }
            bool ranking = session.RankingReplay;
            enabled = false;
            session.ReturnToMenu();
            navigate(ranking ? "Ranks" : "Replay");
        }

        private void RebuildHud()
        {
            if (hud != null) { RememberRank(); Destroy(hud.gameObject); }
            BuildHud();
        }
        private void Close() { hud.CloseModal(); escape = null; closedAtFrame = Time.frameCount; }

        private static string TutorialKey(TutorialPart part) => "tutorial." + part.ToString().ToLowerInvariant();

        private void CancelTutorialTransition()
        {
            if (tutorialTransition != null) StopCoroutine(tutorialTransition);
            tutorialTransition = null;
            tutorialFading = false;
        }

        private void StartTutorial(TutorialPart part)
        {
            CancelTutorialTransition();
            CancelPlayback();
            Go(() => session.StartTutorial(part));
        }

        private void BuildTutorialHud(GameState state, TutorialPart part)
        {
            int index = Array.IndexOf(TutorialParts, part);
            Action settle = part == TutorialPart.Settle ? (Action)(() => Submit(GameCommand.Settle)) : null;
            hud.Tutorial(state, UiText.Get(TutorialKey(part)), UiText.Format("tutorial.progress", index + 1, TutorialParts.Length), settle);
            board.SkipIntro();
        }

        private void ShowTutorialInstruction(TutorialPart part, GameState state)
        {
            GameCommand? expected = session.TutorialCommand;
            string phase = expected.HasValue ? session.TutorialStep.ToString() : "done";
            string message = UiText.Format(TutorialKey(part) + "." + phase, SettleKey);
            Func<Rect> target = () => hud.TutorialQueueBounds(0, state.limit - 1);
            bool clickTarget = false;

            if (part == TutorialPart.Score)
            {
                if (expected.HasValue)
                {
                    Cell light = state.lights[0];
                    target = () => TutorialBoardBounds(light, light);
                    clickTarget = true;
                }
                else target = () => hud.TutorialScoreBounds;
            }
            else if (part == TutorialPart.Repay && expected is GameCommand turn)
            {
                Cell landing = GameEngine.Step(state, turn).State.position;
                target = () => TutorialBoardBounds(state.position, landing);
            }
            else if (part == TutorialPart.Tail)
            {
                int tail = state.queue.Count - 1;
                target = () => hud.TutorialQueueBounds(tail, tail);
            }
            else if (expected == GameCommand.Settle) target = () => hud.TutorialSettleBounds;
            else if (part == TutorialPart.Settle && expected.HasValue)
            {
                Cell marker = state.corners[0];
                target = () => TutorialBoardBounds(marker, marker);
                clickTarget = true;
            }

            if (expected is GameCommand move && move != GameCommand.Settle)
            {
                string key = UiText.Get("tutorial.move." + move.ToString().ToLowerInvariant());
                hud.SetTutorialGuide(message, target, key, () => Submit(move), clickTarget);
            }
            else hud.SetTutorialGuide(message, target);
        }

        private Rect TutorialBoardBounds(Cell first, Cell last)
        {
            Camera view = Camera.main;
            if (view == null) return Rect.zero;
            Vector3 a = board.World(first), b = board.World(last);
            Vector3 halfCell = new Vector3(.5f, .5f, 0f);
            Vector3 lower = view.WorldToScreenPoint(Vector3.Min(a, b) - halfCell);
            Vector3 upper = view.WorldToScreenPoint(Vector3.Max(a, b) + halfCell);
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        private IEnumerator EnterTutorial()
        {
            yield return FadeTutorial(1f, 0f);
            tutorialTransition = null;
        }

        private IEnumerator AdvanceTutorial(TutorialPart part)
        {
            float elapsed = 0f;
            while (elapsed < TutorialResultSeconds)
            {
                yield return null;
                if (session.Mode != SessionMode.Paused) elapsed += Time.unscaledDeltaTime;
            }
            yield return FadeTutorial(0f, 1f);
            tutorialTransition = null;
            int next = Array.IndexOf(TutorialParts, part) + 1;
            if (next < TutorialParts.Length) StartTutorial(TutorialParts[next]);
            else ToMenu();
        }

        private IEnumerator FadeTutorial(float from, float to)
        {
            tutorialFading = true;
            hud.SetTutorialFade(from);
            for (float elapsed = 0f; elapsed < TutorialFadeSeconds;)
            {
                yield return null;
                if (session.Mode == SessionMode.Paused) continue;
                elapsed += Time.unscaledDeltaTime;
                hud.SetTutorialFade(Mathf.Lerp(from, to, Motion.Ease(Mathf.Clamp01(elapsed / TutorialFadeSeconds))));
            }
            hud.SetTutorialFade(to);
            tutorialFading = false;
        }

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
            if (session.ActiveTutorial.HasValue)
            {
                hud.ModalButton(UiText.Get("tutorial.retry"), () => StartTutorial(TutorialParts[0]));
                hud.ModalButton(UiText.Get("menu.main"), ToMenu);
                return;
            }
            if (!session.IsReplay) hud.ModalButton(UiText.Get("game.restart"), ConfirmRestart);
            hud.ModalButton(UiText.Get("menu.settings"), () => Settings(PauseMenu));
            hud.ModalButton(UiText.Get("menu.help"), () => Help(PauseMenu));
            if (session.IsReplay) hud.ModalButton(ReplayReturnLabel, LeaveReplay);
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
            if (session.ActiveTutorial is TutorialPart part)
            {
                ShowTutorialInstruction(part, session.Snapshot);
                tutorialTransition = StartCoroutine(AdvanceTutorial(part));
                return;
            }
            GameState state = session.Snapshot;
            hud.OpenModal(UiText.Get("game.ended"));
            hud.ResultSummary(state, state.score > bestBefore);
            if(!session.WeeklyGame) foreach (string note in session.RankNotes)
                hud.ModalText(note, 36);
            if(session.WeeklyGame) {
                ShowWeeklyResult(hud.ModalLabel("正在确认周榜成绩…",40),state);
                hud.ModalButton("查看本周榜",()=>{session.ReturnToMenu();session.WeeklyTab=true;session.PreviousWeek=false;navigate("Ranks");},true);
                hud.ModalButton("再挑战一次",StartWeekly);
            } else hud.ModalButton(UiText.Get("game.again"), () => ChooseDifficulty(EndMenu), true);
            hud.ModalButton(UiText.Get("replay.deathReview"), StartDeathReview);
            hud.ModalButton(UiText.Get("replay.save"), SaveReplay);
            hud.ModalButton(UiText.Get("menu.main"), ToMenu);
        }

        private async void ShowWeeklyResult(TMPro.TextMeshProUGUI label,GameState state) {
            if(session.Weekly==null){label.text="周榜服务未连接";return;}
            if(session.WeeklyEnd<=DateTimeOffset.UtcNow.ToUnixTimeSeconds()){label.text="本周已封榜 · 长期榜照常结算";return;}
            try {
                string difficulty=Rankings.ModeOf(state);
                session.WeeklyMode=difficulty;
                await session.Weekly.Flush();
                var confirmed=await session.Weekly.Request("board",difficulty);
                if(label==null)return;
                string place=confirmed.personalRank>0?"第 "+confirmed.personalRank+" 名":"暂未上榜";
                label.text=session.Weekly.Pending(session.CurrentRunId)?"成绩待上传 · 联网后重试":$"当周最佳 {confirmed.personalScore} 分   ·   {place}";
            } catch(Exception){if(label!=null)label.text="连接暂不可用 · 稍后进入周榜查看";}
        }

        private void StartDeathReview()
        {
            if (!session.StartDeathReview()) return;
            Close();
            replaySpeed = 1;
            deathReviewPending = true;
            RebuildHud();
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
            if (!session.CanOperateReplay || deathReviewPending || hud.ModalOpen) return;
            if (session.Mode == SessionMode.ReplayFinished)
            {
                CancelPlayback();
                session.RestartCurrentReplay();
                ShowReplayFrame();
                return;
            }
            bool play = !session.ReplayPlaying;
            session.SetReplayPlaying(play);
            if (!play) stepping = false;
            hud.SetReplayHold(!play);
        }

        private void StepForward()
        {
            if (!session.CanOperateReplay || deathReviewPending || hud.ModalOpen || session.Mode != SessionMode.Replay) return;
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
            if (!session.CanOperateReplay || deathReviewPending || hud.ModalOpen) return;
            session.SetReplayPlaying(false);
            hud.SetReplayHold(true);
            CancelPlayback();
            session.RewindReplay();
            ShowReplayFrame();
        }

        private void JumpToDamage(bool forward)
        {
            if (hud.ModalOpen || deathReviewPending || !session.CanJumpToDamage(forward)) return;
            CancelPlayback();
            if (session.JumpToDamage(forward)) ShowReplayFrame();
        }

        private void UpdateReplay()
        {
            session.IndexReplayDamage();
            if (session.ReplayInvalid && animating) ShowReplayFrame();
            if (deathReviewPending && !session.IndexingDamage && session.Mode == SessionMode.Replay && !hud.ModalOpen)
            {
                deathReviewPending = false;
                if (session.SeekDeathStep())
                {
                    ShowReplayFrame();
                    StepForward();
                }
            }
            if (session.CanOperateReplay && session.Mode == SessionMode.Replay && session.ReplayPlaying && !animating && !board.Introducing)
            {
                StepResult result = session.AdvanceReplay();
                if (result != null && result.Accepted) playback = StartCoroutine(Animate(result));
            }
            RefreshReplayControls();
        }

        private void RefreshReplayControls()
        {
            bool enabled = session.CanOperateReplay && !deathReviewPending;
            int cursor = session.ReplayCursor;
            string status = session.IndexingDamage ? UiText.Get("replay.indexingDamage") :
                session.SelectedDamageStep is int step ? UiText.Format("replay.damageStep", step) :
                session.Mode == SessionMode.ReplayFinished && !session.ReplayInvalid ? UiText.Get("replay.ended") : "";
            hud.SetReplayControls(enabled, !session.ReplayPlaying, session.Mode == SessionMode.ReplayFinished,
                enabled && cursor > 0, enabled && cursor < session.ReplayLength,
                enabled && session.CanJumpToDamage(false), enabled && session.CanJumpToDamage(true), status);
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
            RefreshReplayControls();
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

        private void Appearance()
        {
            escape = CloseAppearance;
            hud.OpenAppearance(settings.pieceAppearance, SelectPiece, CloseAppearance);
        }

        private void CloseAppearance()
        {
            hud.CloseAppearance();
            escape = null;
            closedAtFrame = Time.frameCount;
        }

        private bool SelectPiece(PieceAppearance appearance)
        {
            PieceAppearance previous = settings.pieceAppearance;
            if (appearance == previous) return true;
            settings.pieceAppearance = appearance;
            if (!TrySave())
            {
                settings.pieceAppearance = previous;
                return false;
            }
            hud.SetMenuPiece(appearance);
            return true;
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
