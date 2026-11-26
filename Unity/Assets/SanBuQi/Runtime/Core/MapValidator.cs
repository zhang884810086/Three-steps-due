using System;
using System.Collections.Generic;

namespace SanBuQi.Core
{
    public static class MapValidator
    {
        public static void Validate(MapDefinition map, int lightCount, bool official = false)
        {
            if (map == null || string.IsNullOrWhiteSpace(map.id) || string.IsNullOrWhiteSpace(map.name) ||
                map.version < 1 || map.rows == null || map.rows.Length < 1 || map.rows.Length > 64 ||
                string.IsNullOrEmpty(map.rows[0]) || map.rows[0].Length > 64)
                throw new ArgumentException("地图标识或尺寸无效。");
            int width = map.Width;
            int open = 0;
            int starts = 0;
            int longest = 0;
            for (int y = 0; y < map.Height; y++)
            {
                string row = map.rows[y];
                if (row == null || row.Length != width) throw new ArgumentException("地图行宽不一致。");
                int run = 0;
                for (int x = 0; x < width; x++)
                {
                    char cell = row[x];
                    if (cell != '#' && cell != '.' && cell != 'S' && cell != '~' && cell != 'o' && cell != 'x')
                        throw new ArgumentException("地图字符无效。");
                    if (cell == 'S')
                    {
                        starts++;
                        if (map.start != new Cell(x + 1, y + 1)) throw new ArgumentException("地图起点不一致。");
                    }
                    if (cell != '#') open++;
                    run = cell == '#' ? 0 : run + 1;
                    longest = Math.Max(longest, run);
                }
            }
            if (starts != 1 || !map.IsOpen(map.start) || open <= lightCount)
                throw new ArgumentException("地图起点或光点容量无效。");
            var seen = new HashSet<Cell>();
            var stack = new Stack<Cell>();
            stack.Push(map.start);
            while (stack.Count > 0)
            {
                Cell cell = stack.Pop();
                if (!map.IsOpen(cell) || !seen.Add(cell)) continue;
                for (int d = 0; d < 4; d++) stack.Push(GameEngine.Offset(cell, (Direction)d));
            }
            if (seen.Count != open) throw new ArgumentException("地图空地不连通。");
            for (int x = 1; x <= width; x++)
            {
                int run = 0;
                for (int y = 1; y <= map.Height; y++)
                {
                    run = map.IsOpen(new Cell(x, y)) ? run + 1 : 0;
                    longest = Math.Max(longest, run);
                }
            }
            if (official && (width != 21 || map.Height != 21 || map.start != new Cell(11, 11) || longest < 7))
                throw new ArgumentException("正式地图应为 21×21，起点 (11,11)，并有至少七格直线。");
        }
    }
}
