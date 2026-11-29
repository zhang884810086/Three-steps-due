using System;
using System.Collections.Generic;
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
        private const int ReplayCapacity = 30;
        public void SaveReplay(RunRecord record)
        {
            record.Validate();
            ReplayLibrary library = LoadLibrary();
            library.items.RemoveAll(item => item != null && item.runId == record.runId);
            library.items.Insert(0, record.Copy());
            // 列表从新到旧。超过 30 局时丢掉末尾，也就是最旧的一局。
            if (library.items.Count > ReplayCapacity) library.items.RemoveRange(ReplayCapacity, library.items.Count - ReplayCapacity);
            store.Save("replays.json", library, ValidateLibrary);
            store.Save("replay.json", record, item => item.Validate());
        }
        public void DeleteReplay(int index)
        {
            ReplayLibrary library = LoadLibrary();
            if (index < 0 || index >= library.items.Count) return;
            library.items.RemoveAt(index);
            store.Save("replays.json", library, ValidateLibrary);
            if (library.items.Count == 0) store.Delete("replay.json");
            else store.Save("replay.json", library.items[0], item => item.Validate());
        }
        private ReplayLibrary LoadLibrary()
        {
            ReplayLibrary library = store.Exists("replays.json")
                ? store.Load<ReplayLibrary>("replays.json", ValidateLibrary)
                : new ReplayLibrary();
            if (library.items == null) library.items = new List<RunRecord>();
            if (library.items.Count == 0 && store.Exists("replay.json")) library.items.Add(LoadReplay());
            return library;
        }
        public RunRecord LoadReplay() => store.Load<RunRecord>("replay.json", item => item.Validate());
        public IReadOnlyList<RunRecord> LoadReplays() => LoadLibrary().items;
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
        private static void ValidateLibrary(ReplayLibrary library)
        {
            if (library == null || library.formatVersion != 1 || library.items == null || library.items.Count > ReplayCapacity)
                throw new InvalidDataException("回放列表无效。");
            foreach (RunRecord item in library.items)
            {
                if (item == null) throw new InvalidDataException("回放列表无效。");
                item.Validate();
            }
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
