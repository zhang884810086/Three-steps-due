using System.Collections;
using System.IO;
using System.Text;
using NUnit.Framework;
using SanBuQi.Core;
using SanBuQi.Presentation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace SanBuQi.Tests
{
    public sealed class PerformanceBudgetTests
    {
        [UnityTest]
        public IEnumerator InterfaceStaysWithinPerformanceBudget()
        {
            var camera = new GameObject("TestCamera", typeof(Camera));
            camera.tag = "MainCamera";
            var themeObject = new GameObject("UITheme");
            themeObject.AddComponent<UIThemeManager>().LoadTheme("modern-flat");

            var host = new GameObject("Host");
            var hud = host.AddComponent<GameHud>();
            Shapes.SetUseSprites(true);

            long before = System.GC.GetTotalMemory(true);
            float started = Time.realtimeSinceStartup;
            hud.Initialize();
            hud.Menu(1200, () => { }, null, null, "", null, () => { }, () => { }, () => { });
            var rows = new string[21];
            for (int y = 0; y < 21; y++) rows[y] = new string('.', 21);
            rows[10] = "..........S..........";
            GameState state = GameEngine.CreateGame(new MapDefinition { id = "test", name = "测试", rows = rows }, new Rules(), 1);
            var board = new GameObject("Board").AddComponent<BoardView>();
            board.Initialize(state);
            float loadSeconds = Time.realtimeSinceStartup - started;
            long managedBytes = System.GC.GetTotalMemory(false) - before;

            yield return null;
            ProfilerRecorder batches = Start("Batches Count");
            if (!batches.Valid)
            {
                batches.Dispose();
                batches = Start("Draw Calls Count");
            }
            yield return null;
            long batchCount = batches.Valid ? batches.LastValue : -1;
            batches.Dispose();

            float slowest = 0f;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
                slowest = Mathf.Max(slowest, Time.unscaledDeltaTime);
            }

            string report = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", "TestResults", "ui-performance.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(report));
            var text = new StringBuilder();
            text.AppendLine("界面加载 " + loadSeconds.ToString("0.000") + " 秒");
            text.AppendLine("界面与棋盘托管内存 " + (managedBytes / (1024f * 1024f)).ToString("0.00") + " MB");
            text.AppendLine("渲染批次 " + batchCount);
            text.AppendLine("30 帧里最慢一帧 " + (slowest * 1000f).ToString("0.0") + " 毫秒");
            text.AppendLine("批处理模式 " + UnityEngine.Application.isBatchMode);
            File.WriteAllText(report, text.ToString());

            Object.Destroy(hud.gameObject);
            Object.Destroy(board.gameObject);
            Object.Destroy(themeObject);
            Object.Destroy(camera);
            yield return null;

            Assert.Less(loadSeconds, 1f, "界面加载超过 1 秒");
            Assert.Less(managedBytes, 100L * 1024L * 1024L, "界面与棋盘托管内存超过 100MB");
            if (batchCount >= 0) Assert.Less(batchCount, 50, "渲染批次达到 50");
            if (!UnityEngine.Application.isBatchMode) Assert.Less(slowest, 1f / 55f, "没能稳住 60 帧");
            LogAssert.NoUnexpectedReceived();
        }

        private static ProfilerRecorder Start(string name)
        {
            return ProfilerRecorder.StartNew(ProfilerCategory.Render, name);
        }
    }
}
