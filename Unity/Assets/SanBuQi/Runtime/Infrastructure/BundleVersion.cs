using System;
using System.IO;
using Newtonsoft.Json;

namespace SanBuQi.Infrastructure
{
    // 播放器版本只从仓库根目录的 version.json 取 major.minor.patch。label 为 release 或空时不附加。
    public static class BundleVersion
    {
        public static string Read(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                throw new FormatException("找不到 version.json。");
            return FromJson(File.ReadAllText(path));
        }

        public static string FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("version.json 是空的。");
            VersionStamp version;
            try { version = JsonConvert.DeserializeObject<VersionStamp>(json); }
            catch (JsonException error) { throw new FormatException("version.json 无法解析。", error); }
            if (version == null || version.major < 0 || version.minor < 0 || version.patch < 0)
                throw new FormatException("version.json 的版本号无效。");
            string core = version.major + "." + version.minor + "." + version.patch;
            if (string.IsNullOrWhiteSpace(version.label) || version.label == "release") return core;
            return core + "-" + version.label.Trim();
        }

        private sealed class VersionStamp
        {
            public int major { get; set; } = -1;
            public int minor { get; set; } = -1;
            public int patch { get; set; } = -1;
            public string label { get; set; }
        }
    }
}
