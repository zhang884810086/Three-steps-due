using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace SanBuQi.Presentation
{
    // 按 ui-sprites-mapping.json 把图集切成九宫格。图是白的，颜色由界面着色。
    public static class UiSprites
    {
        private sealed class Entry { public string atlas; public int[] rect; }
        private sealed class FileMap { public Dictionary<string, Dictionary<string, Entry>> sprites; }

        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        private static bool loaded;
        private static bool enabled = true;

        public static void SetEnabled(bool value) { enabled = value; }

        public static Sprite Get(string group, string name)
        {
            if (!enabled) return null;
            Load();
            string key = group + "." + name;
            return cache.TryGetValue(key, out Sprite sprite) && sprite != null ? sprite : null;
        }

        public static void Load()
        {
            if (loaded)
            {
                foreach (Sprite sprite in cache.Values)
                    if (sprite == null) { loaded = false; cache.Clear(); textures.Clear(); break; }
                if (loaded) return;
            }
            loaded = true;
            try
            {
                string path = Path.Combine(UnityEngine.Application.streamingAssetsPath, "Config", "ui-sprites-mapping.json");
                if (!File.Exists(path)) return;
                FileMap map = JsonConvert.DeserializeObject<FileMap>(File.ReadAllText(path));
                if (map == null || map.sprites == null) return;
                foreach (var group in map.sprites)
                    foreach (var item in group.Value)
                    {
                        Sprite sprite = Cut(group.Key, item.Key, item.Value);
                        if (sprite != null) cache[group.Key + "." + item.Key] = sprite;
                    }
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("界面图集没有载入，继续用代码图形。" + error.Message);
            }
        }

        private static Sprite Cut(string group, string name, Entry entry)
        {
            if (entry == null || entry.rect == null || entry.rect.Length < 4 || string.IsNullOrEmpty(entry.atlas)) return null;
            Texture2D texture = Texture(entry.atlas);
            if (texture == null) return null;
            int x = entry.rect[0], y = entry.rect[1], w = entry.rect[2], h = entry.rect[3];
            int unityY = texture.height - y - h;
            if (w <= 0 || h <= 0 || x < 0 || unityY < 0 || x + w > texture.width || unityY + h > texture.height) return null;
            Sprite sprite = Sprite.Create(texture, new Rect(x, unityY, w, h), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, Border(group, name));
            sprite.name = group + "." + name;
            return sprite;
        }

        private static Texture2D Texture(string file)
        {
            if (textures.TryGetValue(file, out Texture2D cached) && cached != null) return cached;
            Texture2D texture = Resources.Load<Texture2D>("UI/Sprites/" + Path.GetFileNameWithoutExtension(file));
            if (texture != null) textures[file] = texture;
            return texture;
        }

        // 切边要盖住圆角，拉伸时弯角才不会被拉开。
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
    }
}
