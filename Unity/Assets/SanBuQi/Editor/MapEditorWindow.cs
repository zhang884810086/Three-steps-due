using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using SanBuQi.Core;
using SanBuQi.Infrastructure;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SanBuQi.Editor
{
    public sealed class MapEditorWindow : EditorWindow
    {
        private MapDefinition map;
        private string[] files = Array.Empty<string>();
        private int selected;
        private bool wall = true;
        private string newId = "map-11";
        private string message = "";
        private bool dirty;
        [MenuItem("三步棋/地图编辑器")]
        public static void Open() => GetWindow<MapEditorWindow>("三步棋地图");
        private void OnEnable() { RefreshFiles(); LoadSelected(); }
        private void RefreshFiles() { files = Directory.GetFiles(ProjectTools.ContentRoot + "/Maps", "*.json"); Array.Sort(files, StringComparer.Ordinal); }
        private void LoadSelected()
        {
            if (files.Length == 0) return;
            selected = Mathf.Clamp(selected, 0, files.Length - 1);
            map = ContentLoader.Read<MapDefinition>(files[selected]); dirty = false;
        }
        private void OnGUI()
        {
            string[] labels = Array.ConvertAll(files, Path.GetFileNameWithoutExtension);
            int choice = EditorGUILayout.Popup("地图", selected, labels);
            if (choice != selected && DiscardAllowed()) { selected = choice; LoadSelected(); }
            if (map == null) return;
            EditorGUI.BeginChangeCheck();
            map.name = EditorGUILayout.TextField("名称", map.name);
            if (EditorGUI.EndChangeCheck()) dirty = true;
            EditorGUILayout.LabelField(map.id + " · v" + map.version + (dirty ? " · 未保存" : ""));
            wall = GUILayout.Toggle(wall, "绘制墙壁（关闭后绘制空地）");
            Rect area = GUILayoutUtility.GetRect(504, 504, GUILayout.ExpandWidth(false));
            for (int y = 0; y < map.Height; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    Rect tile = new Rect(area.x + x * 24, area.y + y * 24, 23, 23);
                    char cell = map.rows[y][x];
                    EditorGUI.DrawRect(tile, cell == 'S' ? Color.cyan : cell == '#' ? Color.gray : new Color(.1f, .17f, .19f));
                    Event input = Event.current;
                    if ((input.type == EventType.MouseDown || input.type == EventType.MouseDrag) && input.button == 0 && tile.Contains(input.mousePosition) && cell != 'S')
                    {
                        char[] row = map.rows[y].ToCharArray(); row[x] = wall ? '#' : '.'; map.rows[y] = new string(row);
                        dirty = true; input.Use(); Repaint();
                    }
                }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("校验并保存")) Attempt(Save);
            if (GUILayout.Button("指定此图试玩")) Attempt(() => {
                Save(); ProjectTools.PrepareContent();
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                SessionState.SetString("SanBuQi.DeveloperMap", Path.GetFullPath(files[selected]));
                EditorSceneManager.OpenScene("Assets/SanBuQi/Scenes/Boot.unity"); EditorApplication.isPlaying = true;
            });
            if (GUILayout.Button("切换正式池启用")) Attempt(ToggleEnabled);
            GUILayout.EndHorizontal();
            newId = EditorGUILayout.TextField("新地图 ID", newId);
            if (GUILayout.Button("新建空白地图")) Attempt(() => {
                if (!DiscardAllowed()) return;
                if (!System.Text.RegularExpressions.Regex.IsMatch(newId, "^[a-z0-9-]+$")) throw new ArgumentException("ID 只接受小写字母、数字和连字符。");
                string path = ProjectTools.ContentRoot + "/Maps/" + newId + ".json";
                if (File.Exists(path)) throw new IOException("该地图已存在。");
                var rows = new string[21]; for (int y = 0; y < 21; y++) rows[y] = new string('.', 21);
                rows[10] = "..........S..........";
                map = new MapDefinition { id = newId, name = "新地图", rows = rows };
                File.WriteAllText(path, JsonConvert.SerializeObject(map, Formatting.Indented));
                RefreshFiles(); selected = Array.FindIndex(files, file => Path.GetFileNameWithoutExtension(file) == newId); LoadSelected();
                message = "已创建，校验通过后可加入正式地图池。";
            });
            EditorGUILayout.HelpBox(message.Length == 0 ? "起点固定在 (11,11)。关闭编辑器前请保存修改。" : message, MessageType.Info);
        }
        private void Save()
        {
            Rules rules = ContentLoader.Read<Rules>(ProjectTools.ContentRoot + "/rules.json");
            MapValidator.Validate(map, rules.lightCount, true);
            if (dirty) map.version++;
            File.WriteAllText(files[selected], JsonConvert.SerializeObject(map, Formatting.Indented));
            dirty = false; AssetDatabase.Refresh(); message = "校验通过，已保存。";
        }
        private void ToggleEnabled()
        {
            Save();
            string path = ProjectTools.ContentRoot + "/catalog.json";
            CatalogData catalog = ContentLoader.Read<CatalogData>(path);
            var ids = new List<string>(catalog.enabledMapIds);
            if (ids.Contains(map.id)) { if (ids.Count == 1) throw new InvalidOperationException("至少保留一张正式地图。"); ids.Remove(map.id); }
            else ids.Add(map.id);
            catalog.enabledMapIds = ids.ToArray();
            File.WriteAllText(path, JsonConvert.SerializeObject(catalog, Formatting.Indented));
            ProjectTools.PrepareContent(); message = ids.Contains(map.id) ? "已加入随机地图池。" : "已从随机地图池停用。";
        }
        private bool DiscardAllowed() => !dirty || EditorUtility.DisplayDialog("未保存的修改", "放弃当前地图的未保存修改？", "放弃", "返回");
        private void Attempt(Action action) { try { action(); } catch (Exception error) { message = error.Message; } }
    }
}
