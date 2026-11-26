using System;
using System.IO;
using SanBuQi.Application;

namespace SanBuQi.Infrastructure
{
    public sealed class FileRepository : IGameRepository
    {
        private readonly AtomicJsonStore store;
        public string Notice => store.Notice;
        public bool HasRun => store.Exists("run.json");
        public bool HasReplay => store.Exists("replay.json");
        public FileRepository(string accountDirectory) { store = new AtomicJsonStore(accountDirectory); }
        public void SaveRun(RunRecord record) => store.Save("run.json", record, r => r.Validate());
        public RunRecord LoadRun() => store.Load<RunRecord>("run.json", r => r.Validate());
        public void SaveReplay(RunRecord record) => store.Save("replay.json", record, r => r.Validate());
        public RunRecord LoadReplay() => store.Load<RunRecord>("replay.json", r => r.Validate());
        public PlayerProfile LoadProfile() => store.Exists("profile.json") ? store.Load<PlayerProfile>("profile.json", ValidateProfile) : new PlayerProfile();
        public void SaveProfile(PlayerProfile profile) => store.Save("profile.json", profile, ValidateProfile);
        private static void ValidateProfile(PlayerProfile profile)
        {
            if (profile.formatVersion != 1 || profile.scores == null || profile.scores.Count > 100)
                throw new InvalidDataException("成绩格式无效。");
            foreach (ScoreEntry score in profile.scores)
                if (score == null || string.IsNullOrEmpty(score.runId) || score.score < 0 || score.steps < 0)
                    throw new InvalidDataException("成绩数据无效。");
        }
    }

    public sealed class SettingsRepository
    {
        private readonly AtomicJsonStore store;
        public SettingsRepository(string directory) { store = new AtomicJsonStore(directory); }
        public PlayerSettings Load() => store.Exists("settings.json") ? store.Load<PlayerSettings>("settings.json", Validate) : new PlayerSettings();
        public void Save(PlayerSettings settings) => store.Save("settings.json", settings, Validate);
        private static void Validate(PlayerSettings settings)
        {
            if (string.IsNullOrEmpty(settings.uiTheme)) settings.uiTheme = "modern-flat";
            if (settings.formatVersion != 1 || settings.bindings == null || settings.bindings.Length != 5 ||
                float.IsNaN(settings.volume) || settings.volume < 0 || settings.volume > 1 ||
                float.IsNaN(settings.feedback) || settings.feedback < 0 || settings.feedback > 1 ||
                (settings.uiTheme != "modern-flat" && settings.uiTheme != "warm"))
                throw new InvalidDataException("设置格式无效。");
            foreach (string binding in settings.bindings)
                if (string.IsNullOrEmpty(binding) || !binding.StartsWith("<Keyboard>/", StringComparison.Ordinal))
                    throw new InvalidDataException("按键配置无效。");
        }
    }
}
