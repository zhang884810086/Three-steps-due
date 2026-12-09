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
    }
}
