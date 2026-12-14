using SanBuQi.Application;
using UnityEngine;

namespace SanBuQi.Presentation
{
    internal static class PieceLooks
    {
        internal static readonly Color DefaultColor = new Color(.65f, .95f, .88f);

        private static readonly Sprite[] textures = new Sprite[4];

        internal static (Sprite Sprite, Color Tint, bool Textured) Resolve(PieceAppearance appearance)
        {
            string name = appearance switch
            {
                PieceAppearance.Jade => "Jade",
                PieceAppearance.Chalcedony => "Chalcedony",
                PieceAppearance.Amethyst => "Amethyst",
                _ => null
            };
            if (name == null)
            {
                var jade = MoonArt.Picture("Jade.png");
                return jade != null ? (jade, Color.white, true) : (Shapes.Disc, DefaultColor, false);
            }

            int index = (int)appearance;
            Sprite sprite = textures[index];
            if (sprite == null)
            {
                Sprite[] sprites = Resources.LoadAll<Sprite>("Pieces/" + name);
                if (sprites.Length == 1) textures[index] = sprite = sprites[0];
            }
            return sprite != null ? (sprite, Color.white, true) : (Shapes.Disc, DefaultColor, false);
        }
    }
}
