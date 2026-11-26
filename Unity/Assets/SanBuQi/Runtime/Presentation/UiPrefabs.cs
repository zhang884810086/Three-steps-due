using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SanBuQi.Presentation
{
    // 界面预制体在 Resources/UI/Prefabs。没有生成时返回空，调用处改用代码搭建。
    public static class UiPrefabs
    {
        private static bool enabled = true;

        public static void SetEnabled(bool value) { enabled = value; }

        public static Button InstantiateButton(Transform parent) => Instantiate<Button>("UI/Prefabs/Button", parent);
        public static Image InstantiatePanel(Transform parent) => Instantiate<Image>("UI/Prefabs/Panel", parent);
        public static Slider InstantiateSlider(Transform parent) => Instantiate<Slider>("UI/Prefabs/Slider", parent);
        public static TextMeshProUGUI InstantiateLabel(Transform parent) => Instantiate<TextMeshProUGUI>("UI/Prefabs/Label", parent);

        private static T Instantiate<T>(string path, Transform parent) where T : Component
        {
            if (!enabled) return null;
            GameObject prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return null;
            GameObject copy = Object.Instantiate(prefab, parent, false);
            copy.name = prefab.name;
            return copy.GetComponent<T>();
        }
    }
}
