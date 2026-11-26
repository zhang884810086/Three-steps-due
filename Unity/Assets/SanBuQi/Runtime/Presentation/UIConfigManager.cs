using UnityEngine;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace SanBuQi.Presentation
{
/// <summary>
/// UI 配置加载和管理系统
/// 支持运行时配置更新和主题切换
/// </summary>
public class UIConfigManager : MonoBehaviour
{
    public static UIConfigManager Instance { get; private set; }

    [System.Serializable]
    public class ButtonComponentConfig
    {
        public int height = 44;
        public int padding = 16;
        public int corner_radius = 8;
        public int font_size = 14;
        public Dictionary<string, ButtonStateConfig> states;
    }

    [System.Serializable]
    public class ButtonStateConfig
    {
        public string background;
        public string text;
    }

    [System.Serializable]
    public class PanelComponentConfig
    {
        public int corner_radius = 12;
        public int border_width = 1;
        public int padding = 16;
        public Dictionary<string, float> shadow;
        public string background;
    }

    [System.Serializable]
    public class UIConfig
    {
        public string version;
        public Dictionary<string, object> components;
    }

    private UIConfig currentConfig;
    private string configPath;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadConfig("default");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 加载UI配置
    /// </summary>
    public void LoadConfig(string configName)
    {
        configPath = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Config", $"ui-config-{configName}.json");

        if (!File.Exists(configPath))
        {
            Debug.LogWarning($"Config file not found: {configPath}, using defaults");
            return;
        }

        string json = File.ReadAllText(configPath);
        currentConfig = JsonConvert.DeserializeObject<UIConfig>(json);
        Debug.Log($"UI Config loaded: {configName}");
    }

    /// <summary>
    /// 获取按钮配置
    /// </summary>
    public ButtonComponentConfig GetButtonConfig()
    {
        if (currentConfig?.components != null &&
            currentConfig.components.TryGetValue("button", out var buttonObj))
        {
            var json = JsonConvert.SerializeObject(buttonObj);
            return JsonConvert.DeserializeObject<ButtonComponentConfig>(json);
        }
        return new ButtonComponentConfig();
    }

    /// <summary>
    /// 获取面板配置
    /// </summary>
    public PanelComponentConfig GetPanelConfig()
    {
        if (currentConfig?.components != null &&
            currentConfig.components.TryGetValue("panel", out var panelObj))
        {
            var json = JsonConvert.SerializeObject(panelObj);
            return JsonConvert.DeserializeObject<PanelComponentConfig>(json);
        }
        return new PanelComponentConfig();
    }

    /// <summary>
    /// 获取任意配置值
    /// </summary>
    public T GetComponentConfig<T>(string componentName) where T : new()
    {
        if (currentConfig?.components != null &&
            currentConfig.components.TryGetValue(componentName, out var obj))
        {
            var json = JsonConvert.SerializeObject(obj);
            return JsonConvert.DeserializeObject<T>(json);
        }
        return new T();
    }
}
}
