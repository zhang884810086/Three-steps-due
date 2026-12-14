using System;
using System.IO;
using Newtonsoft.Json;
using SanBuQi.Bootstrap;
using SanBuQi.Infrastructure;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SanBuQi.Editor
{
    public static class ProjectTools
    {
        public const string ContentRoot = "Assets/SanBuQi/Content";
        private const string SceneRoot = "Assets/SanBuQi/Scenes/";

        [MenuItem("三步棋/初始化工程")]
        public static void Setup()
        {
            Directory.CreateDirectory(SceneRoot);
            string package = "Library/PackageCache/com.unity.textmeshpro@3.0.7/Package Resources/TMP Essential Resources.unitypackage";
            if (!Directory.Exists("Assets/TextMesh Pro/Resources") && File.Exists(package)) AssetDatabase.ImportPackage(package, false);
            foreach (string sceneName in new[] { "Boot", "Frontend", "Game", "Replay", "Ranks" })
            {
                string path = SceneRoot + sceneName + ".unity";
                if (File.Exists(path)) continue;
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (sceneName == "Boot") new GameObject("AppBootstrap", typeof(AppBootstrap));
                EditorSceneManager.SaveScene(scene, path);
            }
            EditorBuildSettings.scenes = System.Array.ConvertAll(ReadBuildProfile().Scenes,
                path => new EditorBuildSettingsScene(path, true));
            PlayerSettings.companyName = "SanBuQi";
            PlayerSettings.productName = "三步棋";
            PlayerSettings.bundleVersion = ReadBundleVersion();
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.sanbuqi.game");
            PlayerSettings.defaultScreenWidth = 1440; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            BuildProfile profile = ReadBuildProfile();
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, profile.Backend);
            PlayerSettings.stripEngineCode = profile.StripEngineCode;
            var playerSettings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            SerializedProperty input = playerSettings.FindProperty("activeInputHandler");
            if (input != null) { input.intValue = 1; playerSettings.ApplyModifiedPropertiesWithoutUndo(); }
            PrepareContent();
            if (!File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset") ||
                !File.Exists("Assets/SanBuQi/Art/Resources/Fonts/NotoSansCJKsc-Regular.otf"))
                throw new BuildFailedException("界面必需资源缺失，请恢复工程中的 TMP 资源和中文字体。");
            File.WriteAllText("Assets/StreamingAssets/platform.json", "{\"steam\":false,\"appId\":0}");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(SceneRoot + "Boot.unity");
            Debug.Log("三步棋工程初始化完成。");
        }

        [MenuItem("三步棋/校验并同步内容")]
        public static void PrepareContent()
        {
            ContentLoader.Load(ContentRoot, out _);
            string destination = "Assets/StreamingAssets/Content";
            Directory.CreateDirectory(destination + "/Maps");
            File.Copy(ContentRoot + "/rules.json", destination + "/rules.json", true);
            File.Copy(ContentRoot + "/catalog.json", destination + "/catalog.json", true);
            var catalog = ContentLoader.Read<CatalogData>(ContentRoot + "/catalog.json");
            foreach (string id in catalog.enabledMapIds)
                File.Copy(ContentRoot + "/Maps/" + id + ".json", destination + "/Maps/" + id + ".json", true);
            string uiSource = "Assets/SanBuQi/StreamingAssets/Config";
            string uiDestination = "Assets/StreamingAssets/Config";
            if (Directory.Exists(uiSource))
            {
                Directory.CreateDirectory(uiDestination);
                foreach (string file in Directory.GetFiles(uiSource, "*.json"))
                    File.Copy(file, Path.Combine(uiDestination, Path.GetFileName(file)), true);
            }
            AssetDatabase.Refresh();
        }

        [MenuItem("三步棋/构建 Windows 本地版")]
        public static void BuildLocal() => Build(false, 0);

        public static void BuildSteam()
        {
            if (!uint.TryParse(Environment.GetEnvironmentVariable("SANBUQI_STEAM_APP_ID"), out uint appId) || appId == 0)
                throw new BuildFailedException("设置 SANBUQI_STEAM_APP_ID 后才能生成 Steam 构建。");
            Build(true, appId);
        }

        private static void Build(bool steam, uint appId)
        {
            Setup();
            string platformPath = "Assets/StreamingAssets/platform.json";
            string old = File.ReadAllText(platformPath);
            try
            {
                File.WriteAllText(platformPath, JsonConvert.SerializeObject(new { steam, appId }));
                AssetDatabase.Refresh();
                string output = Path.GetFullPath("../Builds/" + (steam ? "Steam" : "Windows") + "/SanBuQi.exe");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                BuildReport result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = ReadBuildProfile().Scenes,
                    target = BuildTarget.StandaloneWindows64, locationPathName = output, options = BuildOptions.None
                });
                if (result.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Windows 构建失败。");
                Debug.Log("构建成功 " + output);
            }
            finally { File.WriteAllText(platformPath, old); AssetDatabase.Refresh(); }
        }

        private static string RepositoryFile(string name)
        {
            string path = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "..", name));
            if (!File.Exists(path)) throw new BuildFailedException("找不到 " + path);
            return path;
        }

        private static string ReadBundleVersion() => BundleVersion.FromJson(File.ReadAllText(RepositoryFile("version.json")));

        private static BuildProfile ReadBuildProfile()
        {
            BuildConfigFile config;
            try { config = JsonConvert.DeserializeObject<BuildConfigFile>(File.ReadAllText(RepositoryFile("build-config.json"))); }
            catch (JsonException) { throw new BuildFailedException("build-config.json 无法解析。"); }
            if (config == null || config.common == null || config.common.scenesToBuild == null || config.common.scenesToBuild.Length == 0)
                throw new BuildFailedException("build-config.json 缺少场景列表。");
            ScriptingImplementation backend;
            if (config.common.scriptingBackend == "Mono2x") backend = ScriptingImplementation.Mono2x;
            else if (config.common.scriptingBackend == "IL2CPP") backend = ScriptingImplementation.IL2CPP;
            else throw new BuildFailedException("scriptingBackend 只能是 Mono2x 或 IL2CPP。");
            return new BuildProfile { Scenes = config.common.scenesToBuild, Backend = backend, StripEngineCode = config.common.stripEngineCode };
        }

        private sealed class BuildConfigFile { public BuildConfigCommon common; }
        private sealed class BuildConfigCommon
        {
            public string[] scenesToBuild;
            public string scriptingBackend;
            public bool stripEngineCode;
        }
        private sealed class BuildProfile
        {
            public string[] Scenes;
            public ScriptingImplementation Backend;
            public bool StripEngineCode;
        }
    }

    public sealed class ContentBuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(BuildReport report) => ProjectTools.PrepareContent();
    }
}
