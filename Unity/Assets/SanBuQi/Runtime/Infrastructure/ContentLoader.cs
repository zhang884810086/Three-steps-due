using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using SanBuQi.Application;
using SanBuQi.Core;

namespace SanBuQi.Infrastructure
{
    [Serializable]
    public sealed class CatalogData
    {
        public int formatVersion = 1;
        public string[] enabledMapIds;
    }

    public static class ContentLoader
    {
        public static T Read<T>(string path)
        {
            try
            {
                T value = JsonConvert.DeserializeObject<T>(File.ReadAllText(path));
                if (value == null) throw new InvalidDataException("内容文件为空。");
                return value;
            }
            catch (JsonException error) { throw new InvalidDataException("内容 JSON 无效。", error); }
        }

        public static MapCatalog Load(string root, out Rules rules)
        {
            rules = Read<Rules>(Path.Combine(root, "rules.json"));
            rules.Validate();
            CatalogData catalog = ReadCatalog(root);
            return new MapCatalog(ReadMaps(root, catalog.enabledMapIds), rules);
        }

        private static CatalogData ReadCatalog(string root)
        {
            var catalog = Read<CatalogData>(Path.Combine(root, "catalog.json"));
            if (catalog.formatVersion != 1 || catalog.enabledMapIds == null)
                throw new InvalidDataException("地图池格式无效。");
            return catalog;
        }

        private static List<MapDefinition> ReadMaps(string root, string[] ids)
        {
            var maps = new List<MapDefinition>();
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id) || !System.Text.RegularExpressions.Regex.IsMatch(id, "^[a-z0-9-]+$"))
                    throw new InvalidDataException("地图 ID 格式无效。");
                var map = Read<MapDefinition>(Path.Combine(root, "Maps", id + ".json"));
                if (map.id != id) throw new InvalidDataException("地图 ID 与文件名不一致。");
                maps.Add(map);
            }
            return maps;
        }
    }
}
