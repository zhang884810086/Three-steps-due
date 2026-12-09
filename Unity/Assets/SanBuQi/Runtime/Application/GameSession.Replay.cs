using System.Collections.Generic;
using SanBuQi.Core;

namespace SanBuQi.Application
{
    public enum ReplayOrigin { Library, Leaderboard, Result }

    public sealed partial class GameSession
    {
        private readonly List<(int Step, GameState Before)> damageSteps = new List<(int, GameState)>();
        private GameState scanState;
        private int scanIndex;
        private bool legacyLightSpawn;

        public ReplayOrigin ReplaySource { get; private set; }
        public bool ReplayInvalid { get; private set; }
        public bool IndexingDamage => scanState != null;
        public int? SelectedDamageStep { get; private set; }
        public int ReplayCursor => replayIndex;
        // 早期回放还没有光点停留步数。先验证使用哪套刷新规则，再开始播放。
        private bool MayUseLegacyLightSpawn => replay.initial.rules.lightStay == 0 &&
            replay.initial.lights.Count > 0 && replay.initial.lightAge.Count == 0;
        public bool CanOperateReplay => IsReplay && !ReplayInvalid && !(IndexingDamage && MayUseLegacyLightSpawn) &&
            (Mode == SessionMode.Replay || Mode == SessionMode.ReplayFinished);

        public bool StartDeathReview()
        {
            if (Mode != SessionMode.Finished || IsReplay || run?.current?.dead != true) return false;
            BeginReplay(run.Copy(), ReplayOrigin.Result);
            replayPlaying = false;
            return true;
        }

        public void ReturnToResult()
        {
            if (!IsReplay || ReplaySource != ReplayOrigin.Result) return;
            ClearReplay();
            state = run.current.Copy();
            presenting = false;
            replayPlaying = false;
            Notice = "";
            Mode = SessionMode.Finished;
        }

        private void ClearReplay()
        {
            replay = null;
            damageSteps.Clear();
            scanState = null;
            scanIndex = 0;
            legacyLightSpawn = false;
            ReplayInvalid = false;
            SelectedDamageStep = null;
            ReplaySource = ReplayOrigin.Library;
        }

        public void IndexReplayDamage()
        {
            if (!IndexingDamage || Mode == SessionMode.Paused) return;
            for (int i = 0; i < 64 && scanIndex < ReplayLength; i++)
            {
                StepResult result = PlayReplayCommand(scanState, scanIndex);
                if (!result.Accepted)
                {
                    RetryLegacyReplayOrFail("回放记录有误，无法继续播放。");
                    return;
                }
                scanIndex++;
                foreach (GameEvent entry in result.Events)
                {
                    if (entry.Kind != EventKind.Damaged) continue;
                    damageSteps.Add((scanIndex, scanState));
                    break;
                }
                scanState = result.State;
            }
            if (scanIndex != ReplayLength) return;
            if (StateAudit.Fingerprint(scanState) != replay.finalHash)
                RetryLegacyReplayOrFail("回放记录与对局结果不一致，无法继续播放。");
            else scanState = null;
        }

        private StepResult PlayReplayCommand(GameState frame, int index) => legacyLightSpawn
            ? GameEngine.StepLegacyReplay(frame, replay.commands[index])
            : GameEngine.Step(frame, replay.commands[index]);

        private void RetryLegacyReplayOrFail(string message)
        {
            if (legacyLightSpawn || !MayUseLegacyLightSpawn)
            {
                FailReplay(message);
                return;
            }
            legacyLightSpawn = true;
            scanState = replay.initial.Copy();
            scanIndex = 0;
            damageSteps.Clear();
        }

        private void FailReplay(string message)
        {
            Notice = message;
            ReplayInvalid = true;
            replayPlaying = false;
            scanState = null;
            damageSteps.Clear();
            SelectedDamageStep = null;
            Mode = SessionMode.ReplayFinished;
        }

        private int DamageIndex(bool forward)
        {
            if (!CanOperateReplay || IndexingDamage) return -1;
            int anchor = SelectedDamageStep ?? replayIndex;
            if (forward) return damageSteps.FindIndex(point => point.Step > anchor);
            int upper = SelectedDamageStep.HasValue ? anchor - 1 : anchor;
            return damageSteps.FindLastIndex(point => point.Step <= upper);
        }

        public bool CanJumpToDamage(bool forward) => DamageIndex(forward) >= 0;

        public bool JumpToDamage(bool forward)
        {
            int index = DamageIndex(forward);
            if (presenting || index < 0) return false;
            SeekDamage(index);
            return true;
        }

        public bool SeekDeathStep()
        {
            if (!CanOperateReplay || ReplaySource != ReplayOrigin.Result || IndexingDamage ||
                damageSteps.Count == 0 || damageSteps[damageSteps.Count - 1].Step != ReplayLength) return false;
            SeekDamage(damageSteps.Count - 1);
            return true;
        }

        private void SeekDamage(int index)
        {
            var point = damageSteps[index];
            state = point.Before.Copy();
            replayIndex = point.Step - 1;
            SelectedDamageStep = point.Step;
            replayPlaying = false;
            Mode = SessionMode.Replay;
        }

        public void RestartCurrentReplay()
        {
            if (!CanOperateReplay || presenting) return;
            state = replay.initial.Copy();
            replayIndex = 0;
            SelectedDamageStep = null;
            replayPlaying = true;
            Mode = SessionMode.Replay;
        }
    }
}
