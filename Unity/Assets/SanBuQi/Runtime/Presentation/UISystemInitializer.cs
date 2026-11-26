using UnityEngine;

namespace SanBuQi.Presentation
{
/// <summary>
/// 把主题、配置和组件工厂挂进场景。游戏启动时由 GamePresenter 读取主题，这个组件留给编辑器场景手动挂载。
/// </summary>
public class UISystemInitializer : MonoBehaviour
{
    private static bool initialized = false;

    void Awake()
    {
        if (initialized) return;
        initialized = true;

        // 按顺序初始化UI系统
        InitializeUISystem();
    }

    private void InitializeUISystem()
    {
        // 1. 创建或获取 UIThemeManager
        var themeManager = FindObjectOfType<UIThemeManager>();
        if (themeManager == null)
        {
            var themeGO = new GameObject("UIThemeManager");
            themeManager = themeGO.AddComponent<UIThemeManager>();
            DontDestroyOnLoad(themeGO);
        }

        // 2. 创建或获取 UIConfigManager
        var configManager = FindObjectOfType<UIConfigManager>();
        if (configManager == null)
        {
            var configGO = new GameObject("UIConfigManager");
            configManager = configGO.AddComponent<UIConfigManager>();
            DontDestroyOnLoad(configGO);
        }

        // 3. 创建或获取 UIComponentFactory
        var factory = FindObjectOfType<UIComponentFactory>();
        if (factory == null)
        {
            var factoryGO = new GameObject("UIComponentFactory");
            var canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                factoryGO.transform.SetParent(canvas.transform);
            }
            factory = factoryGO.AddComponent<UIComponentFactory>();
            DontDestroyOnLoad(factoryGO);
        }

        // 4. 初始化精灵系统
        Shapes.SetUseSprites(true);

        Debug.Log("UI System initialized successfully");
    }

    /// <summary>
    /// 切换UI主题
    /// </summary>
    public static void SwitchTheme(string themeName)
    {
        var themeManager = UIThemeManager.Instance;
        if (themeManager != null)
        {
            themeManager.LoadTheme(themeName);
        }
    }

    /// <summary>
    /// 切换UI配置
    /// </summary>
    public static void SwitchConfig(string configName)
    {
        var configManager = UIConfigManager.Instance;
        if (configManager != null)
        {
            configManager.LoadConfig(configName);
        }
    }

    /// <summary>
    /// 切换精灵渲染模式
    /// </summary>
    public static void SetSpriteMode(bool enabled)
    {
        Shapes.SetUseSprites(enabled);
    }
}
}
