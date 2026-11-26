using SanBuQi.Core;
using UnityEngine;

namespace SanBuQi.Presentation
{
    // 棋盘不再逐像素画成大图。只上传每格一个点，画面由着色器按屏幕分辨率画。
    public static class BoardSurface
    {
        public const float Lip = .78f;

        public static Sprite Build(MapDefinition map, out Texture2D cells)
        {
            int width = map.Width, height = map.Height;
            cells = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.Cells",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            WriteCells(cells, map);

            float unitsW = width + 2f + Lip * 2f;
            float unitsH = height + 2f + Lip * 2f;
            const int quadW = 4;
            int quadH = Mathf.Max(1, Mathf.RoundToInt(quadW * unitsH / unitsW));
            var plate = new Texture2D(quadW, quadH, TextureFormat.RGBA32, false)
            {
                name = "SanBuQi.BoardQuad",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var blank = new Color32[quadW * quadH];
            for (int i = 0; i < blank.Length; i++) blank[i] = new Color32(255, 255, 255, 255);
            plate.SetPixels32(blank);
            plate.Apply(false, true);
            Sprite sprite = Sprite.Create(plate, new Rect(0, 0, quadW, quadH), Vector2.one * .5f, quadW / unitsW, 0, SpriteMeshType.FullRect);
            sprite.name = "SanBuQi.Board";
            return sprite;
        }

        public static void WriteCells(Texture2D cells, MapDefinition map)
        {
            int width = map.Width, height = map.Height;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    char kind = map.rows[y][x];
                    byte value = (byte)(kind == '#' ? 0 : kind == '~' ? 2 : kind == 'o' ? 3 : kind == 'x' ? 4 : 1);
                    pixels[y * width + x] = new Color32(value, 0, 0, 255);
                }
            cells.SetPixels32(pixels);
            cells.Apply(false, false);
        }

        public static Material CreateMaterial(MapDefinition map, RoomColors look, Texture2D cells)
        {
            Shader shader = Resources.Load<Shader>("Shaders/BoardIntro");
            if (shader == null) return null;
            float unitsW = map.Width + 2f + Lip * 2f;
            float unitsH = map.Height + 2f + Lip * 2f;
            var material = new Material(shader) { name = "SanBuQi.Board" };
            material.SetTexture("_Cells", cells);
            material.SetVector("_MapSize", new Vector4(map.Width, map.Height, 0f, 0f));
            material.SetVector("_Units", new Vector4(unitsW, unitsH, 0f, 0f));
            material.SetVector("_Center", new Vector4((map.Width + 1) * .5f, (map.Height + 1) * .5f, 0f, 0f));
            material.SetColor("_Floor", look.Floor);
            material.SetColor("_FloorDeep", look.FloorDeep);
            material.SetColor("_Wall", look.Wall);
            material.SetFloat("_Lip", Lip);
            material.SetFloat("_Progress", 1f);
            material.SetFloat("_Mode", 0f);
            material.SetFloat("_HintDir", 0f);
            material.SetFloat("_HintShow", 0f);
            material.SetFloat("_HintAlpha", 0f);
            return material;
        }
    }
}
