using System.Collections.Generic;
using UnityEngine;

namespace SanBuQi.Presentation
{
    // 每张地图的房间颜色。人和光不在这里，十张图仍是同一局游戏。
    public readonly struct RoomColors
    {
        public readonly Color Floor;
        public readonly Color FloorDeep;
        public readonly Color Wall;

        public RoomColors(Color floor, Color floorDeep, Color wall)
        {
            Floor = floor;
            FloorDeep = floorDeep;
            Wall = wall;
        }
    }

    public static class MapLook
    {
        private static readonly RoomColors Fallback = Room(
            .34f, .50f, .54f,
            .30f, .45f, .49f,
            .11f, .16f, .18f);

        private static readonly Dictionary<string, RoomColors> rooms = new Dictionary<string, RoomColors>
        {
            ["map-01"] = Fallback,
            ["map-02"] = Room(.30f, .48f, .36f, .27f, .44f, .33f, .10f, .16f, .12f),
            ["map-03"] = Room(.34f, .42f, .62f, .30f, .38f, .56f, .10f, .12f, .20f),
            ["map-04"] = Room(.18f, .42f, .46f, .15f, .37f, .41f, .06f, .13f, .15f),
            ["map-05"] = Room(.52f, .46f, .34f, .47f, .41f, .30f, .16f, .13f, .09f),
            ["map-06"] = Room(.46f, .56f, .60f, .41f, .51f, .55f, .13f, .17f, .19f),
            ["map-07"] = Room(.40f, .50f, .54f, .36f, .45f, .49f, .09f, .13f, .15f),
            ["map-08"] = Room(.42f, .50f, .36f, .38f, .45f, .32f, .12f, .15f, .10f),
            ["map-09"] = Room(.40f, .42f, .60f, .36f, .38f, .54f, .12f, .12f, .18f),
            ["map-10"] = Room(.40f, .48f, .50f, .36f, .43f, .45f, .11f, .14f, .15f),
            ["hard-maze"] = Room(.50f, .62f, .70f, .40f, .52f, .60f, .07f, .10f, .14f),
            ["hard-segmented"] = Room(.66f, .54f, .40f, .56f, .44f, .32f, .16f, .10f, .07f),
            ["hard-spiral"] = Room(.46f, .66f, .54f, .36f, .56f, .44f, .07f, .14f, .11f)
        };

        public static RoomColors For(string id) =>
            id != null && rooms.TryGetValue(id, out RoomColors colors) ? colors : Fallback;

        private static RoomColors Room(float ar, float ag, float ab, float br, float bg, float bb, float wr, float wg, float wb)
            => new RoomColors(new Color(ar, ag, ab), new Color(br, bg, bb), new Color(wr, wg, wb));
    }
}
