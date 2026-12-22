using System;
using System.Collections;
using SanBuQi.Application;
using SanBuQi.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SanBuQi.Presentation
{
    public sealed partial class GamePresenter
    {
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
            hud.OpenModal(UiText.Get("menu.difficulty"), true);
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
                hud.ModalButton("查看本周榜", ViewWeeklyResult, true);
                if (session.Weekly != null) hud.ModalButton("再挑战一次", StartWeekly);
            } else hud.ModalButton(UiText.Get("game.again"), () => ChooseDifficulty(EndMenu), true);
            hud.ModalButton(UiText.Get("replay.deathReview"), StartDeathReview);
            hud.ModalButton(UiText.Get("replay.save"), SaveReplay);
            hud.ModalButton(UiText.Get("menu.main"), ToMenu);
        }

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
            // 两个难度返回同一账号余额，只展示最近一次确认的账本。
            WeeklyBoard latest = null;
            if (session.Weekly != null)
                foreach (string mode in new[] { "hard", "extreme" })
                    foreach (bool previous in new[] { false, true })
                    {
                        var cached = session.Weekly.Cached(mode, previous);
                        if (cached != null && (latest == null || cached.fetched > latest.fetched)) latest = cached;
                    }
            hud.OpenAppearance(settings.pieceAppearance, SelectPiece, CloseAppearance, latest);
        }

        private void CloseAppearance()
        {
            if (hud.CloseInspection()) return;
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
            for (int i = 0; i < names.Length; i++) names[i] += "\n" + input.BindingName(i);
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
    }
}
