using System;
using System.IO;
using SanBuQi.Application;
using SanBuQi.Core;
using SanBuQi.Infrastructure;
using SanBuQi.Platform;
using SanBuQi.Presentation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace SanBuQi.Bootstrap
{
    public sealed class AppBootstrap : MonoBehaviour
    {
        [Serializable]
        private sealed class PlatformConfig { public bool steam; public uint appId; public string weeklyUrl; }
        private static AppBootstrap instance;
        private IPlatformServices platform;
        private GameSession session;
        private PlayerSettings settings;
        private SettingsRepository settingsStore;
        private string startupNotice = "";

        private void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this; DontDestroyOnLoad(gameObject);
            UnityEngine.Application.targetFrameRate = 60;
            try
            {
                string root = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Content");
                MapCatalog catalog = ContentLoader.Load(root, out Rules rules);
                string configFile = Path.Combine(UnityEngine.Application.streamingAssetsPath, "platform.json");
                PlatformConfig config = File.Exists(configFile) ? ContentLoader.Read<PlatformConfig>(configFile) : new PlatformConfig();
                platform = config.steam ? (IPlatformServices)new SteamPlatform(config.appId) : new LocalPlatform();
                string data = UnityEngine.Application.persistentDataPath;
                // 本机排行榜试玩使用独立的进度与设置，避免覆盖正常游玩的未完成对局。
#if SBQ_RANK_PREVIEW
                data = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "PreviewData"));
#else
                if (!config.steam && Environment.GetEnvironmentVariable("SBQ_WEEKLY_PREVIEW") == "1")
                    data = Path.Combine(data, "WeeklyPreview");
#endif
                var repository = new FileRepository(Path.Combine(data, "Accounts", platform.AccountId));
                settingsStore = new SettingsRepository(Path.Combine(data, "Device"));
                try { settings = settingsStore.Load(); }
                catch (Exception error) when (error is IOException || error is InvalidDataException || error is ArgumentException)
                { settings = new PlayerSettings(); startupNotice = error.Message; }
                byte[] seedBytes = new byte[8];
                using (var random = System.Security.Cryptography.RandomNumberGenerator.Create()) random.GetBytes(seedBytes);
                session = new GameSession(catalog, rules, repository, BitConverter.ToUInt64(seedBytes, 0), platform);
#if SBQ_RANK_PREVIEW
                session.Weekly = WeeklyServer.Preview(catalog, Path.Combine(data, "Weekly"));
                _ = session.Weekly.Flush();
#else
                string endpoint=Environment.GetEnvironmentVariable("SBQ_WEEKLY_URL") ?? config.weeklyUrl;
                if(!string.IsNullOrWhiteSpace(endpoint)) {
                    string folder=Path.Combine(data,"Accounts",platform.AccountId,"Weekly");
                    if(platform is SteamPlatform steam)
                        session.Weekly=new WeeklyClient(endpoint,folder,steam.WeeklyTicket,()=>steam.DisplayName);
                    else if(new Uri(endpoint).IsLoopback) {
                        Directory.CreateDirectory(folder);
                        string idFile=Path.Combine(folder,"test-account");
                        if(!File.Exists(idFile)) File.WriteAllText(idFile,"local-"+Guid.NewGuid().ToString("N"));
                        session.Weekly=new WeeklyClient(endpoint,folder,()=>System.Threading.Tasks.Task.FromResult(File.ReadAllText(idFile)),()=>Environment.UserName);
                    }
                    if(session.Weekly!=null) _=session.Weekly.Flush();
                }
#endif
                Screen.fullScreen = settings.fullscreen;
                SceneManager.sceneLoaded += OnSceneLoaded;
#if UNITY_EDITOR
                string developerMap = UnityEditor.SessionState.GetString("SanBuQi.DeveloperMap", "");
                UnityEditor.SessionState.EraseString("SanBuQi.DeveloperMap");
                if (developerMap.Length > 0)
                {
                    session.StartDeveloperGame(ContentLoader.Read<MapDefinition>(developerMap), 42);
                    SceneManager.LoadScene("Game");
                    return;
                }
#endif
#if SBQ_RANK_PREVIEW && !SBQ_MENU_PREVIEW
                SceneManager.LoadScene("Ranks");
#else
                SceneManager.LoadScene("Frontend");
#endif
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EnsureCameraAndInput();
                var hud = new GameObject("StartupError").AddComponent<GameHud>();
                hud.Initialize();
                hud.OpenModal("无法启动游戏");
                hud.ModalText(error.Message, 300);
                hud.ModalButton("退出", () => UnityEngine.Application.Quit(), true);
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureCameraAndInput();
            var presenter = new GameObject("GamePresenter").AddComponent<GamePresenter>();
            presenter.Initialize(session, settings, () => settingsStore.Save(settings), name => SceneManager.LoadScene(name));
            if (startupNotice.Length > 0) Debug.LogWarning(startupNotice);
        }

        private static void EnsureCameraAndInput()
        {
            if (Camera.main == null)
            {
                var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener)); camera.tag = "MainCamera";
                Camera component = camera.GetComponent<Camera>(); component.clearFlags = CameraClearFlags.SolidColor;
                component.backgroundColor = new Color(.027f, .05f, .067f); component.orthographic = true;
            }
            EventSystem system = EventSystem.current;
            if (system == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                system = events.GetComponent<EventSystem>();
            }
            // 场景切换时先释放方向键，由菜单或弹窗按需开启导航。
            system.sendNavigationEvents = false;
            var module = system.GetComponent<InputSystemUIInputModule>();
            if (module != null) GameInput.ConfigurePointerUi(module);
        }

        private void Update()
        {
            platform?.Tick();
            if (platform != null && platform.OverlayActive) session?.Pause();
        }
        private void OnApplicationFocus(bool focus) { if (!focus) session?.Pause(); }
        private void OnApplicationPause(bool paused) { if (paused) session?.Pause(); }
        private void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded; platform?.Dispose(); instance = null;
        }
    }
}
