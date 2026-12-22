using System;
using System.Collections.Generic;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    public sealed partial class GameHud
    {
        private TextMeshProUGUI scoreDelta;
        private int lastScore;
        private float deltaTime;
        private Image legendPush, legendExtra;
        private TextMeshProUGUI pushCaption;

        private void AnimateScore()
        {
            if (scoreDelta == null || !scoreDelta.enabled) return;
            float progress = Mathf.Clamp01((Time.unscaledTime - deltaTime) / .88f);
            scoreDelta.rectTransform.anchoredPosition = new Vector2(-24, -197 + 20 * Motion.Ease(progress));
            scoreDelta.alpha = 1 - Motion.Ease((progress - .48f) / .52f);
            if (progress >= 1) scoreDelta.enabled = false;
        }

        public void Game(GameState state, bool replay, Action pause, Action settle, Action saveReplay, Action speed, Action stepBack, Action stepForward, Action leave, string leaveLabel = null, Action previousDamage = null, Action nextDamage = null)
        {
            this.replay = replay;
            BuildGameFrame(state);

            RectTransform stats = Panel(root, TopLeft, Margin, 48, SideWidth, 370);
            Label(stats, TopLeft, SpLg, 21, Column, 30, UiText.Get("hud.room"), Caption, Dim, TextAlignmentOptions.Left);
            mapName = Label(stats, TopLeft, SpLg, 52, Column, 40, "", Title, Ink, TextAlignmentOptions.Left);
            roomDetails = Label(stats, TopLeft, SpLg, 94, Column, 30, "", 20, Accent, TextAlignmentOptions.Left);
            Divider(stats, SpLg, 138, Column);
            Label(stats, TopLeft, SpLg, 150, Column, 30, UiText.Get("hud.score"), Caption, Dim, TextAlignmentOptions.Left);
            scoreText = Label(stats, TopLeft, SpLg, 180, Column, 62, "0", Display, Gold, TextAlignmentOptions.Left);
            lastScore = state.score;
            scoreDelta = Label(stats, TopRight, -24, 197, 80, 32, "", Body, Accent, TextAlignmentOptions.Right);
            scoreDelta.enabled = false;
            Art(stats, TopLeft, SpLg, 251, 22, 22, MoonArt.Symbol(Glyph.Cup), Gold);
            bestText = Label(stats, TopLeft, SpLg + 32, 246, Column - 22, 30, "", 19, Dim, TextAlignmentOptions.Left);
            Divider(stats, SpLg, 286, Column);
            comboText = Label(stats, TopLeft, SpLg, 295, Column, 30, "", Caption, Ink, TextAlignmentOptions.Left);
            comboDots = new Image[Mathf.Min(state.rules.bonusEvery, 10)];
            for (int i = 0; i < comboDots.Length; i++)
                comboDots[i] = Box(stats, TopLeft, SpLg + i * Column / comboDots.Length, 335, Column / comboDots.Length - 5, 7, Surface, true);

            RectTransform vitals = Panel(root, TopLeft, Margin, 432, SideWidth, 196);
            Label(vitals, TopLeft, SpLg, 16, Column, 30, UiText.Get("hud.health"), Caption, Dim, TextAlignmentOptions.Left);
            hearts = new Image[Mathf.Min(state.rules.initialHealth, 10)];
            Sprite heart = MoonArt.Symbol(Glyph.Heart) ?? UiSprites.Get("icons", "heart");
            for (int i = 0; i < hearts.Length; i++)
            {
                float stride = Mathf.Min(39, Column / hearts.Length);
                hearts[i] = Icon(vitals, TopLeft, SpLg + i * stride, 56, stride - 4, stride - 4, heart ?? Shapes.Disc, Accent);
            }
            Divider(vitals, SpLg, 99, Column);
            Label(vitals, TopLeft, SpLg, 116, 112, 30, UiText.Get("hud.hunger"), 20, Dim, TextAlignmentOptions.Left);
            hungerText = Label(vitals, TopRight, -SpLg, 116, 110, 30, "", 20, Ink, TextAlignmentOptions.Right);
            Box(vitals, TopLeft, SpLg, 156, Column, 8, Surface, true);
            hungerFill = Box(vitals, TopLeft, SpLg, 156, Column, 8, Accent, true);

            RectTransform actions = Panel(root, TopRight, -Margin, 464, SideWidth, 388);
            Button pauseButton = AddButton(actions, TopLeft, SpLg, SpLg, Column, 48, UiText.Get(replay ? "replay.pause" : "game.pause"), pause, false);
            if (!replay) Art((RectTransform)pauseButton.transform, TopLeft, 18, 13, 22, 22, MoonArt.Symbol(Glyph.Pause), Gold);
            if (replay)
            {
                replayPlayButton = pauseButton;
                pauseLabel = pauseButton.GetComponentInChildren<TextMeshProUGUI>();
            }
            Divider(actions, SpLg, 92, Column);
            if (replay)
            {
                Button speedButton = AddButton(actions, TopLeft, SpLg, 105, Column, 44, "", speed, false);
                speedLabel = speedButton.GetComponentInChildren<TextMeshProUGUI>();
                replayProgress = Label(actions, TopLeft, SpLg, 155, Column, 34, "", 19, Ink, TextAlignmentOptions.TopLeft);
                Button Half(int col, int y, string key, Action action)
                {
                    var button = AddButton(actions, TopLeft, 14 + col * 124, y, 116, 44, UiText.Get(key), action, false);
                    UseSize(button.GetComponentInChildren<TextMeshProUGUI>(), 18);
                    return button;
                }
                replayBackButton = Half(0, 190, "replay.back", stepBack);
                replayForwardButton = Half(1, 190, "replay.forward", stepForward);
                previousDamageButton = Half(0, 242, "replay.previousDamage", previousDamage);
                nextDamageButton = Half(1, 242, "replay.nextDamage", nextDamage);
                replayDamageStatus = Label(actions, TopLeft, SpLg, 289, Column, 32, "", 19, Accent, TextAlignmentOptions.Left);
                if (leave != null)
                    AddButton(actions, TopLeft, SpLg, 326, Column, 44, string.IsNullOrEmpty(leaveLabel) ? UiText.Get("replay.leave") : leaveLabel, leave, false);
            }
            else
            {
                BuildSettleButton(actions, 124, settle);
                settleHint = Label(actions, TopLeft, SpLg, 194, Column, 78, "", 19, Dim, TextAlignmentOptions.TopLeft);
                Divider(actions, SpLg, 290, Column);
                var save = AddButton(actions, TopLeft, SpLg, 314, Column, 48, UiText.Get("replay.save"), saveReplay, false);
                Art((RectTransform)save.transform, TopLeft, 18, 13, 22, 22, MoonArt.Symbol(Glyph.Save), Gold);
                keysHint = Label(root, BottomCenter, 0, 10, 800, 32, "", 20, Dim, TextAlignmentOptions.Center);
            }
            BuildLegend();
            SetControls("空格");
            noticePlate.transform.SetAsLastSibling();
            flash.transform.SetAsLastSibling();
        }

        private void BuildLegend()
        {
            RectTransform legend = Panel(root, TopLeft, Margin, 642, SideWidth, 210);
            Label(legend, TopLeft, SpLg, 17, Column, 28, UiText.Get("menu.board"), Caption, Dim, TextAlignmentOptions.Left);
            Divider(legend, SpLg, 63, Column);
            void Key(int i, Sprite icon, Color color, string caption)
            {
                var symbol = Art(legend, TopLeft, SpLg, 75 + i * 43, 26, 26, icon, color);
                var text = Label(legend, TopLeft, SpLg + 42, 72 + i * 43, Column - 42, 30, caption, 20, Ink, TextAlignmentOptions.Left);
                if (i == 2)
                {
                    legendPush = symbol;
                    Motion.CenterPivot(symbol.rectTransform);
                    pushCaption = text;
                    legendExtra = Art(legend, TopRight, -SpLg, 75 + i * 43, 26, 26, Shapes.Arrow, Accent);
                    Motion.CenterPivot(legendExtra.rectTransform);
                    legendExtra.enabled = false;
                }
            }
            Key(0, Shapes.Disc, LightTint, "光点    +1 分");
            Key(1, Shapes.Frame, Accent, "转向标记");
            Key(2, Shapes.Arrow, Amber, "下次推力方向");
        }

        private void BuildGameFrame(GameState state)
        {
            bool dual = state.rules.dualRow > 0;
            boardArea = new GameObject("BoardArea", typeof(RectTransform)).GetComponent<RectTransform>();
            boardArea.SetParent(root, false);
            Stretch(boardArea);
            SetNavigation(false);
            boardArea.offsetMin = new Vector2(Margin + SideWidth + 8, 54);
            boardArea.offsetMax = new Vector2(-(Margin + SideWidth + 8), -96);

            chips = new Image[Mathf.Min(state.rules.maximumLimit, 12)];
            chipArrows = new Image[chips.Length];
            queueLabel = Label(root, TopCenter, 0, 14, 170, 46, "", 20, Ink, TextAlignmentOptions.Left);
            BuildArrowRow(root, chips, chipArrows, dual ? .66f : .62f);
            if (dual)
            {
                secondLabel = Label(root, TopCenter, 0, 14, 170, 46, "", 20, Accent, TextAlignmentOptions.Left);
                secondChips = new Image[chips.Length];
                secondArrows = new Image[chips.Length];
                BuildArrowRow(root, secondChips, secondArrows, .74f);
            }
            status = Label(root, TopCenter, 0, 62, 800, 30, "", 20, Dim, TextAlignmentOptions.Center);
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
            PlaceArrowRow(chips, chipArrows, state.queue, slots, armed, secondLive ? -200 : 0, reserveDual ? 1 : 0);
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
                    PlaceArrowRow(secondChips, secondArrows, state.secondQueue, slots, secondArmed, 200, 2);
                }
            }
            if (state.dead)
            {
                status.text = UiText.Get("game.ended");
                status.color = Dim;
            }
            else if (state.queue.Count == 0)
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

            if (legendPush != null)
            {
                bool twice = armed && secondLive && state.secondQueue?.Count == state.limit;
                legendPush.sprite = armed ? Shapes.Arrow : Shapes.Ring;
                legendPush.color = armed ? Amber : Dim;
                legendPush.rectTransform.localRotation = Quaternion.Euler(0, 0, armed ? Turn(GameEngine.Opposite(state.queue[0])) : 0);
                legendExtra.enabled = twice;
                if (twice) legendExtra.rectTransform.localRotation = Quaternion.Euler(0, 0, Turn(GameEngine.Opposite(state.secondQueue[0])));
                pushCaption.color = armed ? Ink : Dim;
                pushCaption.text = state.dead ? "对局结束" : twice ? "先后推两次" : armed ? "下次推力方向" : $"还差 {state.limit - state.queue.Count} 个方向";
            }
            if (settleButton == null) return;
            bool can = GameEngine.CanSettle(state);
            settleButton.interactable = can;
            Tint(settleButton, can ? Amber : Surface);
            settleLabel.color = can ? Night : Dim;
            if (settleHint != null)
            {
                int cost = state.rules.settleCost;
                settleHint.text = can ? UiText.Format("hud.canSettle", cost)
                    : state.dead || state.queue.Count == 0 ? GameEngine.Rejection(state, GameCommand.Settle)
                    : state.score < cost ? $"清空消耗 {cost} 分\n还差 {cost - state.score} 分"
                    : $"回到转向标记格\n消耗 {cost} 分即可清空";
                settleHint.color = can ? Amber : Dim;
            }
        }

        private void UpdateGameStats(GameState state, int best)
        {
            int difference = state.score - lastScore;
            lastScore = state.score;
            if (!replay && difference != 0)
            {
                deltaTime = Time.unscaledTime;
                scoreDelta.text = difference > 0 ? "+" + difference : difference.ToString();
                scoreDelta.color = difference > 0 ? Accent : Gold;
                scoreDelta.enabled = true;
                AnimateScore();
            }
            mapName.text = state.map.name;
            string mode = state.rules.initialHealth == 1 ? "menu.extreme"
                : state.map.difficulty == "hard" ? "menu.hard" : "menu.easy";
            roomDetails.text = UiText.Format("hud.roomDetails", UiText.Get(mode), state.steps);
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].color = i >= state.health ? Color.Lerp(Surface, Dim, .32f) : state.health == 1 ? Danger : Accent;
            int left = state.rules.hungerSteps - state.hunger;
            hungerText.text = UiText.Format("hud.hungerLeft", left);
            hungerFill.rectTransform.sizeDelta = new Vector2(Column * left / state.rules.hungerSteps, SpXs);
            float remaining = left / (float)state.rules.hungerSteps;
            hungerFill.color = remaining <= .2f ? Danger : remaining <= .4f ? Amber : Accent;
            hungerText.color = remaining <= .4f ? hungerFill.color : Ink;
            comboText.text = UiText.Format("hud.combo", state.combo);
            for (int i = 0; i < comboDots.Length; i++)
                comboDots[i].color = i < state.combo % state.rules.bonusEvery ? Amber : Color.Lerp(Surface, Dim, .28f);
            bestText.text = UiText.Format("hud.best", Mathf.Max(best, replay ? 0 : state.score));
        }

        public void SetControls(string settleKey)
        {
            if (settleLabel != null)
            {
                settleLabel.text = UiText.Format("game.settle", settleKey);
                UseSize(settleLabel, settleKey.Length > 7 ? 16 : 21);
            }
            if (keysHint != null) keysHint.text = UiText.Format("hud.keys", settleKey);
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

        private void BuildArrowRow(RectTransform parent, Image[] plates, Image[] arrows, float arrowScale)
        {
            float arrow = ChipSize * arrowScale;
            for (int i = 0; i < plates.Length; i++)
            {
                plates[i] = Box(parent, TopCenter, 0, SpLg, ChipSize, ChipSize, Hollow, true);
                Trim(plates[i].rectTransform, new Color(.65f, .84f, .82f, .25f));
                arrows[i] = Box(plates[i].rectTransform, TopCenter, 0, 0, arrow, arrow, Ink, false);
                arrows[i].sprite = Shapes.Arrow;
                arrows[i].rectTransform.pivot = Vector2.one * .5f;
                arrows[i].rectTransform.anchoredPosition = new Vector2(0, -ChipSize * .5f);
            }
        }

        private void PlaceArrowRow(Image[] plates, Image[] arrows, List<Direction> directions, int slots, bool armed, float center, int style)
        {
            int count = directions == null ? 0 : directions.Count;
            float total = slots * ChipSize + (slots - 1) * ChipGap;
            var caption = style == 2 ? secondLabel : queueLabel;
            float start = center - (total + 172) * .5f;
            caption.rectTransform.anchoredPosition = new Vector2(start + 85, -14);
            Color filled = style == 1 ? Color.Lerp(Night, Amber, .55f) : style == 2 ? Color.Lerp(Night, Accent, .62f) : Surface;
            Color head = style == 2 ? Accent : Amber;
            Color idle = style == 1 ? Color.Lerp(Night, Amber, .18f) : style == 2 ? Color.Lerp(Night, Accent, .24f) : Hollow;
            Color mark = style == 0 ? Ink : Color.white;
            for (int i = 0; i < plates.Length; i++)
            {
                plates[i].gameObject.SetActive(i < slots);
                if (i >= slots) continue;
                plates[i].rectTransform.anchoredPosition = new Vector2(start + 172 + ChipSize * .5f + i * (ChipSize + ChipGap), -14);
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
    }
}
