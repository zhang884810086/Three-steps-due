using System;
using System.Collections;
using System.Collections.Generic;
using SanBuQi.Application;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace SanBuQi.Presentation
{
    // 两栏之间的区域为棋盘相机取景；整个布局按窗口短边约束等比缩放。
    public sealed partial class GameHud : MonoBehaviour
    {
        private const float Column = 288;
        private const float SideWidth = Column + 48;
        private static float Margin = 32;
        private const float ChipSize = 56;
        private static float ChipGap = 8;
        private const float ModalWidth = 568;
        private static int Display = 52, Headline = 42, Title = 34, Body = 24, Caption = 22;
        private static int SpXxs = 4, SpXs = 8, SpSm = 12, SpMd = 16, SpLg = 24, SpXl = 32, SpXxl = 48;
        private static readonly Vector2 TopLeft = new Vector2(0, 1);
        private static readonly Vector2 TopCenter = new Vector2(.5f, 1);
        private static readonly Vector2 TopRight = new Vector2(1, 1);
        private static readonly Vector2 BottomCenter = new Vector2(.5f, 0);
        private static Color Ink = new Color(.86f, .92f, .91f);
        private static Color Dim = new Color(.47f, .58f, .60f);
        private static Color Accent = new Color(.61f, .91f, .81f);
        private static Color Amber = new Color(1f, .70f, .30f);
        private static Color Danger = new Color(.95f, .36f, .30f);
        private static Color Surface = new Color(.11f, .20f, .23f);
        private static Color Hollow = new Color(.075f, .125f, .145f);
        private static Color Night = new Color(.04f, .063f, .078f);

        private readonly Vector3[] corners = new Vector3[4];
        private Font sourceFont;
        private readonly Dictionary<int, TMP_FontAsset> bitmapFonts = new Dictionary<int, TMP_FontAsset>();
        private float textScale = -1f;
        private RectTransform canvasRoot;
        private RectTransform root;
        private CanvasGroup contentGroup;
        private RectTransform dialog;
        private CanvasGroup dialogGroup;
        private GameObject returnFocus;
        private GameObject menuDefault;
        private bool menuActive;
        private TextMeshProUGUI keysHint;
        private TextMeshProUGUI roomDetails;
        private TextMeshProUGUI queueLabel;
        private RectTransform overlay;
        private float modalY;
        private RectTransform boardArea;
        private TextMeshProUGUI notice;
        private Image noticePlate;
        private float noticeUntil;
        private Image flash;
        private TextMeshProUGUI mapName;
        private TextMeshProUGUI hungerText;
        private TextMeshProUGUI scoreText;
        private TextMeshProUGUI comboText;
        private TextMeshProUGUI bestText;
        private TextMeshProUGUI status;
        private TextMeshProUGUI settleHint;
        private TextMeshProUGUI pauseLabel;
        private TextMeshProUGUI speedLabel;
        private TextMeshProUGUI replayProgress;
        private Button replayPlayButton, replayBackButton, replayForwardButton, previousDamageButton, nextDamageButton;
        private TextMeshProUGUI replayDamageStatus;
        private Image[] hearts;
        private Image[] comboDots;
        private Image[] chips;
        private Image[] chipArrows;
        private TextMeshProUGUI secondLabel;
        private Image[] secondChips;
        private Image[] secondArrows;
        private Image hungerFill;
        private Button settleButton;
        private TextMeshProUGUI settleLabel;
        private bool replay;
        private RectTransform menuStage;
        private readonly List<Image> menuPulses = new List<Image>();
        private readonly List<float> menuPhases = new List<float>();
        private bool menuMapReady = true;
        private int menuCardIndex;

        public bool ModalOpen => overlay != null;

        // 留给棋盘的屏幕区域，单位是像素。
        public Rect BoardArea => boardArea == null ? Rect.zero : ScreenBounds(boardArea);

        private Rect ScreenBounds(RectTransform element)
        {
            element.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        public void Initialize()
        {
            ApplyTheme();
            sourceFont = Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
            if (sourceFont == null) throw new InvalidOperationException("中文字体资源缺失。");
            var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasRoot = canvasObject.GetComponent<RectTransform>();
            root = new GameObject("Content", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            Place(root, canvasRoot, Vector2.one * .5f, 0, 0, 1440, 900);
            contentGroup = root.GetComponent<CanvasGroup>();
            noticePlate = Box(canvasRoot, BottomCenter, 0, 46, 500, 44, Surface, true);
            noticePlate.raycastTarget = false;
            notice = Label(noticePlate.rectTransform, TopCenter, 0, 0, 0, 0, "", Body, Ink, TextAlignmentOptions.Center);
            Stretch(notice.rectTransform);
            notice.margin = new Vector4(18, 6, 18, 6);
            noticePlate.gameObject.SetActive(false);
            flash = Box(canvasRoot, TopLeft, 0, 0, 0, 0, new Color(Danger.r, Danger.g, Danger.b, 0), false);
            Stretch(flash.rectTransform);
            flash.raycastTarget = false;
        }

        public void Menu(int best, Action start, Action resume, Action replay, string replayLine, Action ranks, Action settings, Action help,
            Action quit, Action tutorial = null, Action appearance = null, PieceAppearance pieceAppearance = PieceAppearance.Default)
            => BuildTitleScreen(best, start, resume, replay, replayLine, ranks, settings, help, quit, tutorial, appearance, pieceAppearance);

        public void Game(GameState state, bool replay, Action pause, Action settle, Action saveReplay, Action speed, Action stepBack, Action stepForward, Action leave, string leaveLabel = null, Action previousDamage = null, Action nextDamage = null)
        {
            this.replay = replay;
            BuildGameFrame(state);

            RectTransform stats = Panel(root, TopLeft, Margin, SpXl, SideWidth, 392);
            Label(stats, TopLeft, SpLg, 14, Column, 30, UiText.Get("hud.room"), Body, Dim, TextAlignmentOptions.Left);
            mapName = Label(stats, TopLeft, SpLg, 46, Column, 40, "", Title, Ink, TextAlignmentOptions.Left);
            roomDetails = Label(stats, TopLeft, SpLg, 90, Column, 30, "", Body, Accent, TextAlignmentOptions.Left);
            Divider(stats, SpLg, 128, Column);
            Label(stats, TopLeft, SpLg, 140, Column, 30, UiText.Get("hud.score"), Body, Dim, TextAlignmentOptions.Left);
            scoreText = Label(stats, TopLeft, SpLg, 172, Column, 60, "0", Display, Ink, TextAlignmentOptions.Left);
            bestText = Label(stats, TopLeft, SpLg, 236, Column, 30, "", Body, Dim, TextAlignmentOptions.Left);
            Divider(stats, SpLg, 274, Column);
            comboText = Label(stats, TopLeft, SpLg, 286, Column, 30, "", Body, Ink, TextAlignmentOptions.Left);
            comboDots = new Image[Mathf.Min(state.rules.bonusEvery, 10)];
            for (int i = 0; i < comboDots.Length; i++)
                comboDots[i] = Box(stats, TopLeft, SpLg + i * 21, 328, 16, 8, Hollow, true);

            RectTransform vitals = Panel(root, TopLeft, Margin, 440, SideWidth, 196);
            Label(vitals, TopLeft, SpLg, 14, Column, 30, UiText.Get("hud.health"), Body, Dim, TextAlignmentOptions.Left);
            hearts = new Image[Mathf.Min(state.rules.initialHealth, 10)];
            Sprite heart = UiSprites.Get("icons", "heart");
            for (int i = 0; i < hearts.Length; i++)
            {
                float stride = Mathf.Min(30, Column / hearts.Length);
                hearts[i] = Icon(vitals, TopLeft, SpLg + i * stride, 56, stride - 4, stride - 4, heart ?? Shapes.Disc, Accent);
            }
            Divider(vitals, SpLg, 99, Column);
            Label(vitals, TopLeft, SpLg, 116, 150, 30, UiText.Get("hud.hunger"), Body, Dim, TextAlignmentOptions.Left);
            hungerText = Label(vitals, TopRight, -SpLg, 116, 120, 30, "", Body, Ink, TextAlignmentOptions.Right);
            Box(vitals, TopLeft, SpLg, 156, Column, 8, Surface, true);
            hungerFill = Box(vitals, TopLeft, SpLg, 156, Column, 8, Accent, true);

            RectTransform actions = Panel(root, TopRight, -Margin, SpXl, SideWidth, replay ? 540 : 342);
            Button pauseButton = AddButton(actions, TopLeft, SpLg, SpLg, Column, 48, UiText.Get(replay ? "replay.pause" : "game.pause"), pause, false);
            if (replay)
            {
                replayPlayButton = pauseButton;
                pauseLabel = pauseButton.GetComponentInChildren<TextMeshProUGUI>();
            }
            Divider(actions, SpLg, 92, Column);
            if (replay)
            {
                Button speedButton = AddButton(actions, TopLeft, SpLg, 112, Column, 50, "", speed, false);
                speedLabel = speedButton.GetComponentInChildren<TextMeshProUGUI>();
                replayProgress = Label(actions, TopLeft, SpLg, 178, Column, 40, "", Body, Ink, TextAlignmentOptions.TopLeft);
                replayBackButton = AddButton(actions, TopLeft, SpLg, 228, Column, 44, UiText.Get("replay.back"), stepBack, false);
                replayForwardButton = AddButton(actions, TopLeft, SpLg, 280, Column, 44, UiText.Get("replay.forward"), stepForward, false);
                previousDamageButton = AddButton(actions, TopLeft, SpLg, 338, Column, 44, UiText.Get("replay.previousDamage"), previousDamage, false);
                nextDamageButton = AddButton(actions, TopLeft, SpLg, 390, Column, 44, UiText.Get("replay.nextDamage"), nextDamage, false);
                replayDamageStatus = Label(actions, TopLeft, SpLg, 442, Column, 32, "", Body, Accent, TextAlignmentOptions.Left);
                if (leave != null)
                    AddButton(actions, TopLeft, SpLg, 478, Column, 44, string.IsNullOrEmpty(leaveLabel) ? UiText.Get("replay.leave") : leaveLabel, leave, false);
            }
            else
            {
                BuildSettleButton(actions, 112, settle);
                settleHint = Label(actions, TopLeft, SpLg, 180, Column, 70, "", Body, Dim, TextAlignmentOptions.TopLeft);
                Divider(actions, SpLg, 250, Column);
                AddButton(actions, TopLeft, SpLg, 270, Column, 48, UiText.Get("replay.save"), saveReplay, false);
                keysHint = Label(root, BottomCenter, 0, 10, 800, 32, "", Body, Dim, TextAlignmentOptions.Center);
            }
            SetControls("空格");
            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        private void BuildGameFrame(GameState state)
        {
            bool dual = state.rules.dualRow > 0;
            boardArea = new GameObject("BoardArea", typeof(RectTransform)).GetComponent<RectTransform>();
            boardArea.SetParent(root, false);
            Stretch(boardArea);
            SetNavigation(false);
            boardArea.offsetMin = new Vector2(Margin + SideWidth + SpMd, 68);
            boardArea.offsetMax = new Vector2(-(Margin + SideWidth + SpMd), dual ? -236 : -150);

            chips = new Image[Mathf.Min(state.rules.maximumLimit, 12)];
            chipArrows = new Image[chips.Length];
            queueLabel = Label(root, TopCenter, 0, 2, 720, 30, "", Body, Ink, TextAlignmentOptions.Center);
            BuildArrowRow(root, chips, chipArrows, dual ? .74f : .62f);
            if (dual)
            {
                secondLabel = Label(root, TopCenter, 0, 98, 720, 30, "", Body, Accent, TextAlignmentOptions.Center);
                secondChips = new Image[chips.Length];
                secondArrows = new Image[chips.Length];
                BuildArrowRow(root, secondChips, secondArrows, .74f);
            }
            status = Label(root, TopCenter, 0, dual ? 196 : 112, 720, 30, "", Body, Dim, TextAlignmentOptions.Center);
        }

        private void BuildSettleButton(RectTransform parent, float y, Action settle)
        {
            settleButton = AddButton(parent, TopLeft, SpLg, y, Column, 52, "", settle, false);
            settleLabel = settleButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        public void UpdateState(GameState state, int best)
        {
            if (state == null || status == null) return;
            scoreText.text = state.score.ToString();
            if (mapName != null) UpdateGameStats(state, best);

            int slots = Mathf.Min(state.limit, chips.Length);
            bool reserveDual = state.rules.dualRow > 0 && secondChips != null;
            bool secondLive = reserveDual && GameEngine.SecondRowVisible(state);
            queueLabel.text = UiText.Format(reserveDual ? "hud.queueDual" : "hud.queue", state.queue.Count, state.limit);
            bool armed = !state.dead && state.queue.Count == state.limit;
            PlaceArrowRow(chips, chipArrows, state.queue, slots, armed, reserveDual ? -30 : -36, reserveDual ? 1 : 0);
            if (reserveDual)
            {
                secondLabel.gameObject.SetActive(secondLive);
                if (!secondLive)
                {
                    for (int i = 0; i < secondChips.Length; i++)
                        secondChips[i].gameObject.SetActive(false);
                }
                else
                {
                    secondLabel.text = UiText.Format("hud.secondQueue", state.secondQueue == null ? 0 : state.secondQueue.Count, state.limit);
                    bool secondArmed = !state.dead && state.secondQueue != null && state.secondQueue.Count == state.limit;
                    PlaceArrowRow(secondChips, secondArrows, state.secondQueue, slots, secondArmed, -132, 2);
                }
            }
            if (state.queue.Count == 0)
            {
                status.text = UiText.Get(reserveDual ? "game.firstMoveDual" : "game.firstMove");
                status.color = Dim;
            }
            else if (reserveDual && !secondLive && armed)
            {
                status.text = UiText.Format("game.secondWaiting", GameEngine.SecondRowAfter - state.secondTurns);
                status.color = Amber;
            }
            else
            {
                status.text = UiText.Get(secondLive ? (state.secondQueue != null && state.secondQueue.Count == state.limit ? "game.armedDual" : "game.warmupDual") : (armed ? "game.armed" : "game.warmup"));
                status.color = armed && (!reserveDual || secondLive && state.secondQueue.Count == state.limit) ? Amber : Dim;
            }

            if (settleButton == null) return;
            bool can = GameEngine.CanSettle(state);
            settleButton.interactable = can;
            Tint(settleButton, can ? Amber : Surface);
            settleLabel.color = can ? Night : Dim;
            if (settleHint != null)
            {
                settleHint.text = can ? UiText.Format("hud.canSettle", state.rules.settleCost) : GameEngine.Rejection(state, GameCommand.Settle);
                settleHint.color = can ? Amber : Dim;
            }
        }

        private void UpdateGameStats(GameState state, int best)
        {
            mapName.text = state.map.name;
            string mode = state.rules.initialHealth == 1 ? "menu.extreme"
                : state.map.difficulty == "hard" ? "menu.hard" : "menu.easy";
            roomDetails.text = UiText.Format("hud.roomDetails", UiText.Get(mode), state.steps);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i >= state.health ? Hollow : state.health == 1 ? Danger : Accent;
            int left = state.rules.hungerSteps - state.hunger;
            hungerText.text = UiText.Format("hud.hungerLeft", left);
            hungerFill.rectTransform.sizeDelta = new Vector2(Column * left / state.rules.hungerSteps, SpXs);
            float remaining = left / (float)state.rules.hungerSteps;
            hungerFill.color = remaining <= .2f ? Danger : remaining <= .4f ? Amber : Accent;
            hungerText.color = remaining <= .4f ? hungerFill.color : Ink;
            comboText.text = UiText.Format("hud.combo", state.combo);
            for (int i = 0; i < comboDots.Length; i++)
                comboDots[i].color = i < state.combo % state.rules.bonusEvery ? Amber : Hollow;
            bestText.text = UiText.Format("hud.best", Mathf.Max(best, replay ? 0 : state.score));
        }

        public void SetControls(string settleKey)
        {
            if (settleLabel != null) settleLabel.text = UiText.Format("game.settle", settleKey);
            if (keysHint != null) keysHint.text = UiText.Format("hud.keys", settleKey);
        }

        private RectTransform Panel(RectTransform parent, Vector2 anchor, float x, float y, float width, float height)
        {
            return Box(parent, anchor, x, y, width, height, Color.Lerp(Night, Surface, .53f), true).rectTransform;
        }

        private void Divider(RectTransform parent, float x, float y, float width)
        {
            Box(parent, TopLeft, x, y, width, 2, Color.Lerp(Surface, Ink, .34f), false).raycastTarget = false;
        }

        public void SetSpeed(int speed) { if (speedLabel != null) speedLabel.text = UiText.Format("replay.speed", speed); }
        public void SetReplayHold(bool held)
        {
            if (pauseLabel != null) pauseLabel.text = UiText.Get(held ? "replay.resume" : "replay.pause");
        }
        public void SetReplayControls(bool enabled, bool held, bool finished, bool canBack, bool canForward,
            bool previousDamage, bool nextDamage, string damageStatus)
        {
            if (replayPlayButton == null) return;
            replayPlayButton.interactable = enabled;
            SetReplayHold(held);
            if (finished) pauseLabel.text = UiText.Get("replay.again");
            replayBackButton.interactable = canBack;
            replayForwardButton.interactable = canForward;
            previousDamageButton.interactable = previousDamage;
            nextDamageButton.interactable = nextDamage;
            replayDamageStatus.text = damageStatus;
        }
        public void SetReplayProgress(int step, int total)
        {
            if (replayProgress != null) replayProgress.text = UiText.Format("hud.replayProgress", step, total);
        }
        public void SetNotice(string value, float seconds = 0)
        {
            bool visible = !string.IsNullOrEmpty(value);
            noticePlate.gameObject.SetActive(visible);
            noticeUntil = seconds > 0 ? Time.unscaledTime + seconds : 0;
            if (!visible) return;
            notice.text = value;
            float width = Mathf.Clamp(notice.GetPreferredValues(value).x + 48, 160, 900);
            float height = notice.GetPreferredValues(value, width - 36, Mathf.Infinity).y + 20;
            noticePlate.rectTransform.sizeDelta = new Vector2(width, Mathf.Max(44, height));
            noticePlate.transform.SetAsLastSibling();
        }
        public void SetFlash(float alpha) { flash.color = new Color(Danger.r, Danger.g, Danger.b, alpha); flash.transform.SetAsLastSibling(); }

        public void OpenModal(string title, bool wide = false)
        {
            if (overlay == null)
                returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            else RemoveDialog();
            menuCardIndex = 0;

            contentGroup.interactable = contentGroup.blocksRaycasts = false;
            SetNavigation(true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Color scrim = Color.Lerp(Night, Color.black, .45f);
            scrim.a = .84f;
            overlay = Box(canvasRoot, TopLeft, 0, 0, 0, 0, scrim, false).rectTransform;
            Stretch(overlay);
            dialog = Panel(overlay, Vector2.one * .5f, 0, 0, wide ? 1056 : ModalWidth + 80, 180);
            dialogGroup = dialog.gameObject.AddComponent<CanvasGroup>();
            float inside = dialog.sizeDelta.x - 80;
            Box(dialog, TopLeft, 40, 30, 40, 3, Accent, false);
            Label(dialog, TopLeft, 40, 44, inside, 54, title, Headline, Ink, TextAlignmentOptions.Left);
            Divider(dialog, 40, 108, inside);
            modalY = 130;
            noticePlate.transform.SetAsLastSibling();
        }

        private static void SetNavigation(bool enabled)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return;
            var module = events.GetComponent<InputSystemUIInputModule>();
            if (module != null) GameInput.SetMenuNavigation(module, enabled);
            else events.sendNavigationEvents = enabled;
        }

        public void SetBindingCapture(bool capturing)
        {
            if (dialogGroup == null) return;
            dialogGroup.interactable = !capturing;
            SetNavigation(!capturing);
        }

        private void RemoveDialog()
        {
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            overlay = null;
            dialog = null;
            dialogGroup = null;
        }

        public void CloseModal()
        {
            if (overlay == null) return;
            RemoveDialog();
            contentGroup.interactable = contentGroup.blocksRaycasts = true;
            SetNavigation(menuActive);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(menuActive ? (returnFocus != null ? returnFocus : menuDefault) : null);
            returnFocus = null;
        }

        private void AdvanceDialog(float height)
        {
            modalY += height;
            dialog.sizeDelta = new Vector2(dialog.sizeDelta.x, modalY + 24);
        }

        public void ModalText(string value, float height, float size = 0) => ModalLabel(value,height,size);

        public TextMeshProUGUI ModalLabel(string value, float height, float size = 0)
        {
            if (size <= 0) size = Body;
            var label=Label(dialog, TopCenter, 0, modalY, ModalWidth, height, value, size, Ink, TextAlignmentOptions.TopLeft);
            AdvanceDialog(height + SpMd);
            return label;
        }

        public void ModalColumns(string left, string right)
        {
            Label(dialog, TopCenter, -250, modalY, 465, 480, left, Body, Ink, TextAlignmentOptions.TopLeft);
            Label(dialog, TopCenter, 250, modalY, 465, 480, right, Body, Ink, TextAlignmentOptions.TopLeft);
            AdvanceDialog(492);
        }

        public void DifficultyOption(string title, string description, Action action, bool primary, bool warm = false)
        {
            const float cardHeight = 200f;
            Button button = AddButton(dialog, TopCenter, 0, modalY, ModalWidth, cardHeight, title, action, primary);
            RectTransform rect = (RectTransform)button.transform;
            DressMenuButton(button, ModalWidth, cardHeight, primary, warm ? Amber : Color.Lerp(Accent, Color.white, .55f));
            var name = button.GetComponentInChildren<TextMeshProUGUI>();
            Place(name.rectTransform, rect, TopLeft, 28, 16, ModalWidth - 56, 40);
            name.alignment = TextAlignmentOptions.Left;
            UseSize(name, Title);
            name.fontStyle = FontStyles.Bold;
            TextMeshProUGUI body = Label(rect, TopLeft, 28, 62, ModalWidth - 56, 122, description, Body, primary ? Night : Ink, TextAlignmentOptions.TopLeft);
            body.lineSpacing = 14;
            int order = menuCardIndex++;
            CanvasGroup group = button.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Vector2 home = rect.anchoredPosition;
            rect.anchoredPosition = home + new Vector2(0f, -18f);
            StartCoroutine(RevealCard(rect, group, home, order * .06f));
            if (primary) button.Select();
            AdvanceDialog(cardHeight + 12f);
        }

        private IEnumerator RevealCard(RectTransform rect, CanvasGroup group, Vector2 home, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            float start = Time.unscaledTime;
            const float duration = .28f;
            Vector2 from = home + new Vector2(0f, -18f);
            while (Time.unscaledTime - start < duration)
            {
                float progress = Motion.Ease((Time.unscaledTime - start) / duration);
                if (rect == null) yield break;
                rect.anchoredPosition = Vector2.Lerp(from, home, progress);
                group.alpha = progress;
                yield return null;
            }
            if (rect == null) yield break;
            rect.anchoredPosition = home;
            group.alpha = 1f;
        }

        public void ResultSummary(GameState state, bool newBest)
        {
            RectTransform summary = Panel(dialog, TopCenter, 0, modalY, ModalWidth, 164);
            summary.GetComponent<Image>().color = Surface;
            Label(summary, TopLeft, 24, 14, 300, 28, UiText.Get("hud.score"), Body, Dim, TextAlignmentOptions.Left);
            Label(summary, TopLeft, 24, 44, 300, 68, state.score.ToString(), Display, newBest ? Amber : Ink, TextAlignmentOptions.Left);
            if (newBest)
                Label(summary, TopRight, -24, 18, 190, 30, UiText.Get("hud.newBest"), Body, Amber, TextAlignmentOptions.Right);
            Label(summary, TopLeft, 24, 116, ModalWidth - 48, 32,
                UiText.Format("hud.result", state.map.name, state.steps), Body, Ink, TextAlignmentOptions.Left);
            AdvanceDialog(180);
            if (!string.IsNullOrWhiteSpace(state.cause)) ModalText(state.cause, 38);
        }

        public void ModalButton(string label, Action action, bool primary = false)
        {
            Button button = AddButton(dialog, TopCenter, 0, modalY, ModalWidth, 52, label, action, primary);
            if (primary || (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)) button.Select();
            AdvanceDialog(64);
        }

        // 一行并排的小按钮，点击时回报第几个。
        public void ModalChoices(string[] labels, Action<int> chosen)
        {
            float width = (ModalWidth - (labels.Length - 1) * 10) / labels.Length;
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                float x = -ModalWidth * .5f + width * .5f + i * (width + 10);
                AddButton(dialog, TopCenter, x, modalY, width, 56, labels[i], () => chosen(index), false);
            }
            AdvanceDialog(64);
        }

        public void ModalSlider(string label, float value, Action<float> changed)
        {
            TextMeshProUGUI caption = Label(dialog, TopLeft, 40, modalY, 210, 36, "", Body, Ink, TextAlignmentOptions.Left);
            void UpdateValue(float next)
            {
                caption.text = label + "   " + Mathf.RoundToInt(next * 100) + "%";
            }
            UpdateValue(value);
            void ChangeValue(float next) { UpdateValue(next); changed(next); }
            Slider prefabSlider = UiPrefabs.InstantiateSlider(dialog);
            if (prefabSlider != null)
            {
                Place(prefabSlider.GetComponent<RectTransform>(), dialog, TopCenter, 100, modalY - 4, ModalWidth - 200, 44);
                if (prefabSlider.fillRect != null) prefabSlider.fillRect.GetComponent<Image>().color = Accent;
                Transform background = prefabSlider.transform.Find("Background");
                if (background != null) background.GetComponent<Image>().color = Hollow;
                ConfigureSlider(prefabSlider, value, ChangeValue);
                AdvanceDialog(56);
                return;
            }
            var holder = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            RectTransform rect = Place(holder.GetComponent<RectTransform>(), dialog, TopCenter, 100, modalY - 4, ModalWidth - 200, 44);
            Image track = Box(rect, TopLeft, 0, 0, 0, 0, Hollow, true);
            Sprite trackSprite = UiSprites.Get("elements", "slider_track");
            if (trackSprite != null) { track.sprite = trackSprite; track.type = Image.Type.Sliced; }
            Bar(track.rectTransform, 0, 1);
            RectTransform fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(rect, false);
            Bar(fillArea, 0, 1);
            Image fill = Box(fillArea, TopLeft, 0, 0, 0, 0, Accent, true);
            fill.rectTransform.pivot = Vector2.one * .5f;
            fill.rectTransform.sizeDelta = Vector2.zero;
            RectTransform handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(rect, false);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(11, 0); handleArea.offsetMax = new Vector2(-11, 0);
            Image handle = Box(handleArea, TopLeft, 0, 0, 0, 0, Ink, true);
            Sprite thumb = UiSprites.Get("elements", "slider_thumb");
            if (thumb != null) { handle.sprite = thumb; handle.type = Image.Type.Simple; }
            handle.rectTransform.pivot = Vector2.one * .5f;
            handle.rectTransform.sizeDelta = new Vector2(22, 0);
            Slider slider = holder.GetComponent<Slider>();
            slider.targetGraphic = handle; slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            ConfigureSlider(slider, value, ChangeValue);
            AdvanceDialog(56);
        }

        private static void ConfigureSlider(Slider slider, float value, UnityEngine.Events.UnityAction<float> changed)
        {
            // 整行滑轨均可抓取；滑块保持圆形，独立于点击区域的高度。
            slider.gameObject.AddComponent<Image>().color = Color.clear;
            RectTransform rail = (RectTransform)slider.handleRect.parent;
            rail.anchorMin = new Vector2(0, .5f);
            rail.anchorMax = new Vector2(1, .5f);
            rail.sizeDelta = new Vector2(-24, 24);
            rail.anchoredPosition = Vector2.zero;
            slider.handleRect.sizeDelta = new Vector2(24, 0);
            slider.targetGraphic.color = Color.white;
            if (slider.targetGraphic is Image thumb) { thumb.sprite = Shapes.Disc; thumb.type = Image.Type.Simple; }
            slider.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            ColorBlock colors = slider.colors;
            colors.normalColor = Ink;
            colors.selectedColor = colors.pressedColor = Amber;
            colors.highlightedColor = Accent;
            slider.colors = colors;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(changed);
        }

        private Button AddButton(RectTransform parent, Vector2 anchor, float x, float y, float width, float height,
            string label, Action action, bool primary)
        {
            Button button = UiPrefabs.InstantiateButton(parent);
            TextMeshProUGUI text;
            if (button == null)
            {
                Image image = Box(parent, anchor, x, y, width, height, Color.white, true);
                button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                text = Label(image.rectTransform, TopLeft, 0, 0, 0, 0, label, Body, primary ? Night : Ink, TextAlignmentOptions.Center);
                Stretch(text.rectTransform);
            }
            else
            {
                Place(button.GetComponent<RectTransform>(), parent, anchor, x, y, width, height);
                button.GetComponent<Image>().color = Color.white;
                text = button.GetComponentInChildren<TextMeshProUGUI>();
                text.text = label;
                text.color = primary ? Night : Ink;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
                UseSize(text, Body);
            }
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            button.transition = Selectable.Transition.ColorTint;
            Color face = primary ? Accent : Surface;
            Tint(button, face);
            button.targetGraphic.CrossFadeColor(face, 0f, true, true);
            if (action != null) button.onClick.AddListener(() => action());
            Image focus = Box((RectTransform)button.transform, new Vector2(0, .5f), 8, 0, 3, 18, primary ? Night : Ink, false);
            focus.raycastTarget = false;
            button.gameObject.AddComponent<ButtonSpring>().SetFocusMark(focus);
            SnapText(button.GetComponent<RectTransform>());
            return button;
        }

        private static void Tint(Button button, Color color)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.selectedColor = Color.Lerp(color, Ink, .35f);
            colors.disabledColor = Surface;
            colors.highlightedColor = Color.Lerp(color, Color.white, .22f);
            colors.pressedColor = Color.Lerp(color, Color.black, .22f);
            colors.fadeDuration = .06f;
            button.colors = colors;
        }

        private Image Box(RectTransform parent, Vector2 anchor, float x, float y, float width, float height, Color color, bool rounded)
        {
            var box = new GameObject("Box", typeof(RectTransform), typeof(Image));
            Place(box.GetComponent<RectTransform>(), parent, anchor, x, y, width, height);
            Image image = box.GetComponent<Image>();
            image.color = color;
            if (rounded) { image.sprite = Shapes.Panel; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 2.4f; }
            return image;
        }

        private TextMeshProUGUI Label(RectTransform parent, Vector2 anchor, float x, float y, float width, float height,
            string value, float size, Color color, TextAlignmentOptions alignment)
        {
            TextMeshProUGUI text = UiPrefabs.InstantiateLabel(parent);
            if (text == null)
            {
                var label = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                text = label.GetComponent<TextMeshProUGUI>();
            }
            Place(text.rectTransform, parent, anchor, x, y, width, height);
            text.text = value;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.enableWordWrapping = true;
            UseSize(text, size);
            SnapText(text.rectTransform);
            return text;
        }

        // 轴心和锚点取同一个角：x 向右为正，y 是离上边（或下边）的距离。
        private static RectTransform Place(RectTransform rect, RectTransform parent, Vector2 anchor, float x, float y, float width, float height)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(x, anchor.y > .5f ? -y : y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = Vector2.one * .5f;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // 横向占满、竖向居中的一条细槽。
        private static void Bar(RectTransform rect, float left, float right)
        {
            rect.anchorMin = new Vector2(left, .5f); rect.anchorMax = new Vector2(right, .5f); rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(0, 10);
        }

        private void ApplyTheme()
        {
            UIThemeManager theme = UIThemeManager.Instance;
            if (theme == null || !theme.Ready) return;
            if (theme.TryGetColor("text_primary", out Color ink)) Ink = ink;
            if (theme.TryGetColor("text_secondary", out Color dim)) Dim = Color.Lerp(dim, Ink, .16f);
            if (theme.TryGetColor("primary", out Color accent)) Accent = accent;
            if (theme.TryGetColor("accent", out Color amber)) Amber = amber;
            if (theme.TryGetColor("danger", out Color danger)) Danger = danger;
            if (theme.TryGetColor("surface", out Color surface)) Surface = surface;
            if (theme.TryGetColor("background", out Color night)) Night = night;
            Hollow = Color.Lerp(Night, Surface, .4f);
            Floor = Color.Lerp(Surface, Accent, .15f);
            FloorDeep = Color.Lerp(Surface, Accent, .055f);
            Display = Read(theme.GetFontSize("display"), 52);
            Headline = Read(theme.GetFontSize("headline"), 42);
            Title = Read(theme.GetFontSize("title"), 34);
            Body = Read(theme.GetFontSize("body"), 24);
            Caption = Read(theme.GetFontSize("caption"), 22);
            SpXxs = Read(theme.GetSpacing("xxs"), 4);
            SpXs = Read(theme.GetSpacing("xs"), 8);
            SpSm = Read(theme.GetSpacing("sm"), 12);
            SpMd = Read(theme.GetSpacing("md"), 16);
            SpLg = Read(theme.GetSpacing("lg"), 24);
            SpXl = Read(theme.GetSpacing("xl"), 32);
            SpXxl = Read(theme.GetSpacing("xxl"), 48);
            Margin = SpXl;
            ChipGap = SpXs;
        }

        private static int Read(int value, int fallback) => value > 0 ? value : fallback;

        private void BuildArrowRow(RectTransform parent, Image[] plates, Image[] arrows, float arrowScale)
        {
            float arrow = ChipSize * arrowScale;
            for (int i = 0; i < plates.Length; i++)
            {
                plates[i] = Box(parent, TopCenter, 0, SpLg, ChipSize, ChipSize, Hollow, true);
                arrows[i] = Box(plates[i].rectTransform, TopCenter, 0, 0, arrow, arrow, Ink, false);
                arrows[i].sprite = Shapes.Arrow;
                arrows[i].rectTransform.pivot = Vector2.one * .5f;
                arrows[i].rectTransform.anchoredPosition = new Vector2(0, -ChipSize * .5f);
            }
        }

        private void PlaceArrowRow(Image[] plates, Image[] arrows, List<Direction> directions, int slots, bool armed, float top, int style)
        {
            int count = directions == null ? 0 : directions.Count;
            float total = slots * ChipSize + (slots - 1) * ChipGap;
            Color filled = style == 1 ? Color.Lerp(Night, Amber, .55f) : style == 2 ? Color.Lerp(Night, Accent, .62f) : Surface;
            Color head = style == 2 ? Accent : Amber;
            Color idle = style == 1 ? Color.Lerp(Night, Amber, .18f) : style == 2 ? Color.Lerp(Night, Accent, .24f) : Hollow;
            Color mark = style == 0 ? Ink : Color.white;
            for (int i = 0; i < plates.Length; i++)
            {
                plates[i].gameObject.SetActive(i < slots);
                if (i >= slots) continue;
                plates[i].rectTransform.anchoredPosition = new Vector2(-total * .5f + ChipSize * .5f + i * (ChipSize + ChipGap), top);
                bool hasArrow = i < count, pushes = hasArrow && armed && i == 0;
                plates[i].color = pushes ? head : hasArrow ? filled : idle;
                arrows[i].enabled = hasArrow;
                if (!hasArrow) continue;
                arrows[i].color = pushes ? Night : mark;
                arrows[i].rectTransform.localEulerAngles = new Vector3(0, 0, Turn(GameEngine.Opposite(directions[i])));
            }
        }

        private static float Turn(Direction direction)
        {
            switch (direction)
            {
                case Direction.Left: return 90;
                case Direction.Down: return 180;
                case Direction.Right: return -90;
                default: return 0;
            }
        }

        private void Update()
        {
            RefreshTextScale();
            if (noticeUntil > 0 && Time.unscaledTime >= noticeUntil) SetNotice("");
            if (menuStage == null || !menuMapReady) return;
            for (int i = 0; i < menuPulses.Count; i++)
            {
                Image pulse = menuPulses[i];
                if (pulse == null) continue;
                float wave = .55f + .45f * Mathf.Sin(Time.unscaledTime * 2.4f + menuPhases[i]);
                Color color = pulse.color;
                color.a = Mathf.Lerp(.28f, .42f, wave);
                pulse.color = color;
                pulse.rectTransform.localScale = Vector3.one;
            }
        }

        // 把文字的左上角吸到屏幕像素上，避免小字骑在两个像素中间发虚。
        private void SnapText(RectTransform rect)
        {
            if (rect == null || canvasRoot == null) return;
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            if (canvas == null) return;
            float scale = canvas.scaleFactor;
            if (scale < 0.5f) return;
            Vector2 position = rect.anchoredPosition;
            rect.anchoredPosition = new Vector2(
                Mathf.Round(position.x * scale) / scale,
                Mathf.Round(position.y * scale) / scale);
        }

        // 位图字号按屏幕像素取整，布局仍用界面字号。窗口缩放变了就重栅格化。
        private void UseSize(TextMeshProUGUI text, float logicalSize)
        {
            if (text == null) return;
            RefreshTextScale();
            ApplyBitmap(text, logicalSize);
        }

        private void ApplyBitmap(TextMeshProUGUI text, float logicalSize)
        {
            float scale = textScale < 0.5f ? 1f : textScale;
            int raster = Mathf.Max(8, Mathf.RoundToInt(logicalSize * scale));
            TMP_FontAsset asset = BitmapFont(raster);
            text.font = asset;
            text.fontSharedMaterial = asset.material;
            text.fontSize = logicalSize;
            text.extraPadding = true;
            text.enableAutoSizing = false;
            text.outlineWidth = 0f;
        }

        private void RefreshTextScale()
        {
            if (canvasRoot == null) return;
            Canvas canvas = canvasRoot.GetComponent<Canvas>();
            if (canvas == null) return;
            float scale = canvas.scaleFactor;
            if (scale < 0.5f) return;
            if (Mathf.Abs(scale - textScale) < 0.02f) return;
            textScale = scale;
            if (bitmapFonts.Count == 0) return;
            TextMeshProUGUI[] texts = GetComponentsInChildren<TextMeshProUGUI>(true);
            var sizes = new float[texts.Length];
            for (int i = 0; i < texts.Length; i++) sizes[i] = texts[i].fontSize;
            ClearBitmapFonts();
            for (int i = 0; i < texts.Length; i++)
                if (texts[i] != null) ApplyBitmap(texts[i], sizes[i]);
        }

        private TMP_FontAsset BitmapFont(int pointSize)
        {
            if (bitmapFonts.TryGetValue(pointSize, out TMP_FontAsset cached) && cached != null) return cached;
            int atlas = pointSize >= 48 ? 2048 : 1024;
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(sourceFont, pointSize, 4,
                UnityEngine.TextCore.LowLevel.GlyphRenderMode.SMOOTH_HINTED, atlas, atlas, AtlasPopulationMode.Dynamic, true);
            Shader bitmap = Resources.Load<Shader>("Shaders/UIText");
            if (bitmap == null) bitmap = Shader.Find("SanBuQi/UIText");
            Material face = asset.material;
            if (face != null && bitmap != null)
            {
                face.shader = bitmap;
                if (asset.atlasTexture != null) face.SetTexture("_MainTex", asset.atlasTexture);
            }
            if (asset.atlasTextures != null)
                foreach (Texture2D texture in asset.atlasTextures)
                    if (texture != null)
                    {
                        texture.filterMode = FilterMode.Bilinear;
                        texture.anisoLevel = 0;
                        texture.wrapMode = TextureWrapMode.Clamp;
                    }
            bitmapFonts[pointSize] = asset;
            return asset;
        }

        private void ClearBitmapFonts()
        {
            foreach (TMP_FontAsset asset in bitmapFonts.Values) ReleaseFontAsset(asset);
            bitmapFonts.Clear();
        }

        private static void ReleaseFontAsset(TMP_FontAsset asset)
        {
            if (asset == null) return;
            if (asset.atlasTextures != null)
                foreach (Texture2D atlas in asset.atlasTextures)
                    if (atlas != null) Destroy(atlas);
            if (asset.material != null) Destroy(asset.material);
            Destroy(asset);
        }

        private void OnDestroy()
        {
            ReleaseReplayPlates();
            ClearBitmapFonts();
        }
    }
}
