using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using TMPro;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

namespace SanBuQi.Editor
{
    public static class UiPrefabBuilder
    {
        private const string SpriteFolder = "Assets/SanBuQi/Art/Resources/UI/Sprites/";
        private const string PrefabFolder = "Assets/SanBuQi/Art/Resources/UI/Prefabs";
        private const string MapPath = "Assets/SanBuQi/StreamingAssets/Config/ui-sprites-mapping.json";

        private sealed class Entry { public string atlas; public int[] rect; }
        private sealed class FileMap { public Dictionary<string, Dictionary<string, Entry>> sprites; }

        [MenuItem("三步棋/生成界面预制体")]
        public static void Build()
        {
            SliceAtlases();
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);
            Directory.CreateDirectory(PrefabFolder);
            Save(MakeButton(), "Button.prefab");
            Save(MakePanel(), "Panel.prefab");
            Save(MakeSlider(), "Slider.prefab");
            Save(MakeLabel(), "Label.prefab");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("界面预制体已写入 " + PrefabFolder);
        }

        private static void SliceAtlases()
        {
            FileMap map = JsonConvert.DeserializeObject<FileMap>(File.ReadAllText(MapPath));
            var factories = new SpriteDataProviderFactories();
            factories.Init();
            var grouped = new Dictionary<string, List<SpriteRect>>();
            foreach (var group in map.sprites)
                foreach (var item in group.Value)
                {
                    string atlas = item.Value.atlas;
                    if (!grouped.ContainsKey(atlas)) grouped[atlas] = new List<SpriteRect>();
                    string assetPath = SpriteFolder + atlas;
                    Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                    if (texture == null) throw new FileNotFoundException("找不到界面图集 " + assetPath);
                    int[] rect = item.Value.rect;
                    int unityY = texture.height - rect[1] - rect[3];
                    var meta = new SpriteRect
                    {
                        name = group.Key + "_" + item.Key,
                        rect = new Rect(rect[0], unityY, rect[2], rect[3]),
                        alignment = SpriteAlignment.Center,
                        pivot = Vector2.one * .5f,
                        border = Border(group.Key, item.Key)
                    };
                    grouped[atlas].Add(meta);
                }
            foreach (var pair in grouped)
            {
                string assetPath = SpriteFolder + pair.Key;
                var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.isReadable = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.spritePixelsPerUnit = 100;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteMode = (int)SpriteImportMode.Multiple;
                settings.readable = true;
                settings.alphaIsTransparency = true;
                importer.SetTextureSettings(settings);
                var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
                provider.InitSpriteEditorDataProvider();
                // 同名切片沿用原 ID，重新生成图集时保留预制体上的引用。
                var ids = new Dictionary<string, GUID>();
                foreach (SpriteRect old in provider.GetSpriteRects()) ids[old.name] = old.spriteID;
                var names = new List<SpriteNameFileIdPair>();
                foreach (SpriteRect sprite in pair.Value)
                {
                    sprite.spriteID = ids.TryGetValue(sprite.name, out GUID id) ? id : GUID.Generate();
                    names.Add(new SpriteNameFileIdPair(sprite.name, sprite.spriteID));
                }
                provider.SetSpriteRects(pair.Value.ToArray());
                provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(names);
                provider.Apply();
                importer.SaveAndReimport();
            }
        }

        // 与 UiSprites 的九宫格切边一致。
        private static Vector4 Border(string group, string name)
        {
            if (group == "buttons") return new Vector4(12, 12, 12, 12);
            if (group == "panels")
            {
                if (name == "large") return new Vector4(32, 32, 32, 32);
                if (name == "medium") return new Vector4(20, 20, 20, 20);
                return new Vector4(14, 14, 14, 14);
            }
            if (name == "slider_track") return new Vector4(2, 2, 2, 2);
            if (name == "progress_bar") return new Vector4(8, 8, 8, 8);
            return Vector4.zero;
        }

        private static Sprite SpriteOf(string name, string atlas)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(SpriteFolder + atlas))
                if (asset is Sprite sprite && sprite.name == name) return sprite;
            throw new FileNotFoundException("图集里没有 " + name);
        }

        private static GameObject MakeButton()
        {
            var root = new GameObject("Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            var image = root.GetComponent<Image>();
            image.sprite = SpriteOf("buttons_normal", "buttons.png");
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            var button = root.GetComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = button.spriteState;
            state.highlightedSprite = SpriteOf("buttons_hover", "buttons.png");
            state.pressedSprite = SpriteOf("buttons_pressed", "buttons.png");
            state.disabledSprite = SpriteOf("buttons_disabled", "buttons.png");
            button.spriteState = state;
            AddText(root.transform, "按钮", 22, true);
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 44);
            return root;
        }

        private static GameObject MakePanel()
        {
            var root = new GameObject("Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(VerticalLayoutGroup));
            var image = root.GetComponent<Image>();
            image.sprite = SpriteOf("panels_large", "panels.png");
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            var layout = root.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 10;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(680, 400);
            return root;
        }

        private static GameObject MakeSlider()
        {
            var root = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300, 32);
            Image track = Bar(root.transform, "Background", SpriteOf("elements_slider_track", "elements.png"), Image.Type.Sliced);
            StretchBar(track.rectTransform, 4);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(root.transform, false);
            StretchBar(fillArea, 4);
            Image fill = Bar(fillArea, "Fill", SpriteOf("elements_progress_bar", "elements.png"), Image.Type.Sliced);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(root.transform, false);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(12, 0);
            handleArea.offsetMax = new Vector2(-12, 0);
            Image handle = Bar(handleArea, "Handle", SpriteOf("elements_slider_thumb", "elements.png"), Image.Type.Simple);
            handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(0, .5f);
            handle.rectTransform.sizeDelta = new Vector2(24, 24);
            var slider = root.GetComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0;
            slider.maxValue = 1;
            return root;
        }

        private static GameObject MakeLabel()
        {
            var root = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var text = root.GetComponent<TextMeshProUGUI>();
            text.text = "文字";
            text.fontSize = 16;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(200, 40);
            return root;
        }

        private static TextMeshProUGUI AddText(Transform parent, string value, float size, bool stretch)
        {
            var child = new GameObject("Text", typeof(RectTransform));
            child.transform.SetParent(parent, false);
            if (stretch)
            {
                var rect = child.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
            var text = child.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.raycastTarget = false;
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            return text;
        }

        private static Image Bar(Transform parent, string name, Sprite sprite, Image.Type type)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.type = type;
            image.color = Color.white;
            return image;
        }

        private static void StretchBar(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0, .5f);
            rect.anchorMax = new Vector2(1, .5f);
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0, height);
        }

        private static void Save(GameObject go, string file)
        {
            PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/" + file);
            Object.DestroyImmediate(go);
        }
    }
}
