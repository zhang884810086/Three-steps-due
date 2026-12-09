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
    }
}
