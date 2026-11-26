using System;
using System.Collections.Generic;
using SanBuQi.Core;

namespace SanBuQi.Application
{
    public sealed class MapCatalog
    {
        private readonly List<MapDefinition> maps = new List<MapDefinition>();
        public int Count => maps.Count;
        public MapCatalog(IEnumerable<MapDefinition> enabledMaps, Rules rules)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (MapDefinition map in enabledMaps)
            {
                MapValidator.Validate(map, rules.lightCount, true);
                if (!ids.Add(map.id)) throw new ArgumentException("地图 ID 重复。");
                maps.Add(map.Copy());
            }
            if (maps.Count == 0) throw new ArgumentException("正式地图池为空。");
            maps.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        }

        public MapDefinition Select(ref Pcg32 random) => maps[random.NextInt(maps.Count)].Copy();

        /// <summary>
        /// 获取指定难度的地图池
        /// </summary>
        public List<MapDefinition> GetMapsForDifficulty(string difficulty)
        {
            var filtered = new List<MapDefinition>();
            foreach (MapDefinition map in maps)
            {
                string mapDiff = string.IsNullOrEmpty(map.difficulty) ? "standard" : map.difficulty;
                if (mapDiff == difficulty)
                {
                    filtered.Add(map.Copy());
                }
            }
            if (filtered.Count == 0) throw new ArgumentException("没有这个难度的地图。");
            return filtered;
        }

        /// <summary>
        /// 从指定难度的地图池中随机选择
        /// </summary>
        public MapDefinition SelectForDifficulty(ref Pcg32 random, string difficulty)
        {
            var pool = GetMapsForDifficulty(difficulty);
            return pool[random.NextInt(pool.Count)].Copy();
        }
    }
}
