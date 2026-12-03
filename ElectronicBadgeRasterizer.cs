using System;
using System.Collections.Generic;

namespace Lewd_Meme_Seedbed_Expansion
{
    public readonly struct BadgeRgba32
    {
        public readonly byte R;
        public readonly byte G;
        public readonly byte B;
        public readonly byte A;

        public BadgeRgba32(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }
    }

    public sealed class BadgeBitmap
    {
        public readonly int Width;
        public readonly int Height;
        public readonly int Scale;
        public readonly int TextLeft;
        public readonly int TextTop;
        public readonly int TextWidth;
        public readonly int TextHeight;
        // Row-major top-to-bottom pixels (y = 0 is top edge).
        public readonly BadgeRgba32[] PixelsTopDown;

        public BadgeBitmap(
            int width,
            int height,
            int scale,
            int textLeft,
            int textTop,
            int textWidth,
            int textHeight,
            BadgeRgba32[] pixelsTopDown)
        {
            Width = width;
            Height = height;
            Scale = scale;
            TextLeft = textLeft;
            TextTop = textTop;
            TextWidth = textWidth;
            TextHeight = textHeight;
            PixelsTopDown = pixelsTopDown;
        }

        public float CanvasWidth => Width / (float)Scale;
        public float CanvasHeight => Height / (float)Scale;

        public BadgeRgba32 GetPixelTopDown(int x, int yTop)
        {
            return PixelsTopDown[yTop * Width + x];
        }
    }

    // Pure C# pixel-art badge rasterizer (zero Unity dependency so centering & geometry are unit-testable).
    // Renders the chamfered cyber-cyan pill + crisp glyph pixels into one unified bitmap so Image-based
    // vertex animations (such as Workshop 3845689275 ImmersiveItemUI IconPose) move box and text as one unit.
    public static class ElectronicBadgeRasterizer
    {
        public const int TexelsPerUnit = 2;
        public const int FrameTexels = 4; // 2 texels dark rim + 2 texels cyan border = 2 Canvas units per side
        public const int MinPadXTexels = 5;
        public const int MinPadYTexels = 3;
        public const int MinBadgeHeightTexels = 26; // 13 Canvas units at 2x scale
        public const int CjkGlyphGapTexels = 4;
        public const int LatinGlyphGapTexels = 2;

        public static readonly BadgeRgba32 ClearColor = new BadgeRgba32(0, 0, 0, 0);
        public static readonly BadgeRgba32 RimColor = new BadgeRgba32(10, 14, 24, 240);
        public static readonly BadgeRgba32 BorderColor = new BadgeRgba32(72, 224, 245, 255);
        public static readonly BadgeRgba32 FillColor = new BadgeRgba32(20, 27, 44, 240);
        public static readonly BadgeRgba32 TextColor = new BadgeRgba32(240, 253, 255, 255);

        sealed class Glyph
        {
            public readonly int Width;
            public readonly int Height;
            public readonly bool IsCjk;
            public readonly string[] Rows;

            public Glyph(string[] rows, bool isCjk)
            {
                Rows = rows;
                Height = rows.Length;
                Width = rows.Length > 0 ? rows[0].Length : 0;
                IsCjk = isCjk;
            }
        }

        static readonly Dictionary<char, Glyph> Glyphs = BuildGlyphTable();

        static readonly Glyph FallbackGlyph = new Glyph(new[]
        {
            "######",
            "######",
            "##..##",
            "....##",
            "..###.",
            "..###.",
            "......",
            "......",
            "..##..",
            "..##.."
        }, false);

        static readonly Glyph SpaceGlyph = new Glyph(new[]
        {
            "...",
            "...",
            "...",
            "...",
            "...",
            "...",
            "...",
            "...",
            "...",
            "..."
        }, false);

        public static void MeasureBadgeCanvasSize(string label, out float canvasWidth, out float canvasHeight)
        {
            List<Glyph> sequence = ResolveGlyphs(label);
            MeasureTextBox(sequence, out int textW, out int textH);
            ComputeTextureDimensions(textW, textH, out int texW, out int texH);
            canvasWidth = texW / (float)TexelsPerUnit;
            canvasHeight = texH / (float)TexelsPerUnit;
        }

        public static BadgeBitmap Render(string label)
        {
            List<Glyph> sequence = ResolveGlyphs(label);
            MeasureTextBox(sequence, out int textW, out int textH);
            ComputeTextureDimensions(textW, textH, out int texW, out int texH);

            BadgeRgba32[] pixels = new BadgeRgba32[texW * texH];

            int blockW = texW / TexelsPerUnit;
            int blockH = texH / TexelsPerUnit;

            for (int y = 0; y < texH; y++)
            {
                int by = y / TexelsPerUnit;
                for (int x = 0; x < texW; x++)
                {
                    int bx = x / TexelsPerUnit;
                    bool cornerOuter = (bx == 0 || bx == blockW - 1) && (by == 0 || by == blockH - 1);
                    bool edgeOuter = bx == 0 || bx == blockW - 1 || by == 0 || by == blockH - 1;
                    bool edgeInner = bx == 1 || bx == blockW - 2 || by == 1 || by == blockH - 2;

                    BadgeRgba32 c;
                    if (cornerOuter)
                    {
                        c = ClearColor;
                    }
                    else if (edgeOuter)
                    {
                        c = RimColor;
                    }
                    else if (edgeInner)
                    {
                        c = BorderColor;
                    }
                    else
                    {
                        c = FillColor;
                    }

                    pixels[y * texW + x] = c;
                }
            }

            int startX = (texW - textW) / 2;
            int startY = (texH - textH) / 2;

            int cursorX = startX;
            for (int i = 0; i < sequence.Count; i++)
            {
                Glyph g = sequence[i];
                int glyphY = startY + (textH - g.Height) / 2;
                for (int row = 0; row < g.Height; row++)
                {
                    string line = g.Rows[row];
                    int py = glyphY + row;
                    if (py < 0 || py >= texH)
                    {
                        continue;
                    }

                    for (int col = 0; col < g.Width; col++)
                    {
                        if (line[col] != '#')
                        {
                            continue;
                        }

                        int px = cursorX + col;
                        if (px >= 0 && px < texW)
                        {
                            pixels[py * texW + px] = TextColor;
                        }
                    }
                }

                cursorX += g.Width;
                if (i + 1 < sequence.Count)
                {
                    cursorX += GapBetween(g, sequence[i + 1]);
                }
            }

            return new BadgeBitmap(texW, texH, TexelsPerUnit, startX, startY, textW, textH, pixels);
        }

        static void ComputeTextureDimensions(int textW, int textH, out int texW, out int texH)
        {
            int rawW = textW + (FrameTexels + MinPadXTexels) * 2;
            int rawH = textH + (FrameTexels + MinPadYTexels) * 2;
            texW = RoundUpEven(Math.Max(24, rawW));
            texH = RoundUpEven(Math.Max(MinBadgeHeightTexels, rawH));
        }

        static int RoundUpEven(int value)
        {
            return (value & 1) == 0 ? value : value + 1;
        }

        static int GapBetween(Glyph left, Glyph right)
        {
            return left.IsCjk && right.IsCjk ? CjkGlyphGapTexels : LatinGlyphGapTexels;
        }

        static void MeasureTextBox(List<Glyph> sequence, out int width, out int height)
        {
            width = 0;
            height = 0;
            for (int i = 0; i < sequence.Count; i++)
            {
                Glyph g = sequence[i];
                width += g.Width;
                if (i + 1 < sequence.Count)
                {
                    width += GapBetween(g, sequence[i + 1]);
                }

                if (g.Height > height)
                {
                    height = g.Height;
                }
            }

            if (width <= 0)
            {
                width = 6;
            }

            if (height <= 0)
            {
                height = 10;
            }
        }

        static List<Glyph> ResolveGlyphs(string label)
        {
            string effective = string.IsNullOrWhiteSpace(label) ? "电子" : label.Trim();
            List<Glyph> list = new List<Glyph>(effective.Length);
            for (int i = 0; i < effective.Length; i++)
            {
                char raw = effective[i];
                if (raw == ' ')
                {
                    list.Add(SpaceGlyph);
                    continue;
                }

                char key = raw >= 'a' && raw <= 'z' ? (char)(raw - 'a' + 'A') : raw;
                if (Glyphs.TryGetValue(key, out Glyph glyph))
                {
                    list.Add(glyph);
                }
                else
                {
                    list.Add(FallbackGlyph);
                }
            }

            return list;
        }

        static Dictionary<char, Glyph> BuildGlyphTable()
        {
            Glyph dian = new Glyph(new[]
            {
                "....#......",
                "....#......",
                "#########..",
                "#...#...#..",
                "#...#...#..",
                "#########..",
                "#...#...#..",
                "#...#...#..",
                "#########..",
                "....#.....#",
                "....#.....#",
                ".....#####."
            }, true);

            Glyph zi = new Glyph(new[]
            {
                ".########..",
                "........#..",
                ".......#...",
                ".....##....",
                ".....#.....",
                "###########",
                ".....#.....",
                ".....#.....",
                ".....#.....",
                ".....#.....",
                "..#..#.....",
                "...##......"
            }, true);

            Dictionary<char, Glyph> map = new Dictionary<char, Glyph>
            {
                ['电'] = dian,
                ['電'] = dian,
                ['子'] = zi,
                ['A'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "##..##",
                    "######",
                    "######",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##"),
                ['B'] = Latin(
                    "#####.",
                    "######",
                    "##..##",
                    "##..##",
                    "#####.",
                    "#####.",
                    "##..##",
                    "##..##",
                    "######",
                    "#####."),
                ['C'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "##....",
                    "##....",
                    "##....",
                    "##....",
                    "##..##",
                    "######",
                    ".####."),
                ['D'] = Latin(
                    "#####.",
                    "######",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "######",
                    "#####."),
                ['E'] = Latin(
                    "######",
                    "######",
                    "##....",
                    "##....",
                    "#####.",
                    "#####.",
                    "##....",
                    "##....",
                    "######",
                    "######"),
                ['F'] = Latin(
                    "######",
                    "######",
                    "##....",
                    "##....",
                    "#####.",
                    "#####.",
                    "##....",
                    "##....",
                    "##....",
                    "##...."),
                ['G'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "##....",
                    "##.###",
                    "##.###",
                    "##..##",
                    "##..##",
                    "######",
                    ".####."),
                ['H'] = Latin(
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "######",
                    "######",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##"),
                ['I'] = Latin(
                    "######",
                    "######",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "######",
                    "######"),
                ['J'] = Latin(
                    "######",
                    "######",
                    "...##.",
                    "...##.",
                    "...##.",
                    "...##.",
                    "##.##.",
                    "##.##.",
                    "#####.",
                    ".###.."),
                ['K'] = Latin(
                    "##..##",
                    "##..##",
                    "##.##.",
                    "####..",
                    "###...",
                    "###...",
                    "####..",
                    "##.##.",
                    "##..##",
                    "##..##"),
                ['L'] = Latin(
                    "##....",
                    "##....",
                    "##....",
                    "##....",
                    "##....",
                    "##....",
                    "##....",
                    "##....",
                    "######",
                    "######"),
                ['M'] = Latin(
                    "##..##",
                    "######",
                    "######",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##"),
                ['N'] = Latin(
                    "##..##",
                    "###.##",
                    "######",
                    "######",
                    "##.###",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##"),
                ['O'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "######",
                    ".####."),
                ['P'] = Latin(
                    "#####.",
                    "######",
                    "##..##",
                    "##..##",
                    "######",
                    "#####.",
                    "##....",
                    "##....",
                    "##....",
                    "##...."),
                ['Q'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##.###",
                    "##.##.",
                    "#####.",
                    ".###.#"),
                ['R'] = Latin(
                    "#####.",
                    "######",
                    "##..##",
                    "##..##",
                    "######",
                    "#####.",
                    "##.##.",
                    "##..##",
                    "##..##",
                    "##..##"),
                ['S'] = Latin(
                    ".#####",
                    "######",
                    "##....",
                    "##....",
                    ".####.",
                    "..####",
                    "....##",
                    "....##",
                    "######",
                    "#####."),
                ['T'] = Latin(
                    "######",
                    "######",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##.."),
                ['U'] = Latin(
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "######",
                    ".####."),
                ['V'] = Latin(
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    ".####.",
                    "..##..",
                    "..##.."),
                ['W'] = Latin(
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "######",
                    "######",
                    "##..##"),
                ['X'] = Latin(
                    "##..##",
                    "##..##",
                    ".####.",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    ".####.",
                    "##..##",
                    "##..##"),
                ['Y'] = Latin(
                    "##..##",
                    "##..##",
                    "##..##",
                    ".####.",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##.."),
                ['Z'] = Latin(
                    "######",
                    "######",
                    "....##",
                    "...##.",
                    "..##..",
                    ".##...",
                    "##....",
                    "##....",
                    "######",
                    "######"),
                ['0'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "##.###",
                    "######",
                    "###.##",
                    "##..##",
                    "##..##",
                    "######",
                    ".####."),
                ['1'] = Latin(
                    "..##..",
                    ".###..",
                    "####..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "######",
                    "######"),
                ['2'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "....##",
                    "..###.",
                    ".###..",
                    "##....",
                    "##....",
                    "######",
                    "######"),
                ['3'] = Latin(
                    "#####.",
                    "######",
                    "....##",
                    "....##",
                    "..###.",
                    "..###.",
                    "....##",
                    "....##",
                    "######",
                    "#####."),
                ['4'] = Latin(
                    "##..##",
                    "##..##",
                    "##..##",
                    "##..##",
                    "######",
                    "######",
                    "....##",
                    "....##",
                    "....##",
                    "....##"),
                ['5'] = Latin(
                    "######",
                    "######",
                    "##....",
                    "##....",
                    "#####.",
                    "######",
                    "....##",
                    "....##",
                    "######",
                    "#####."),
                ['6'] = Latin(
                    ".####.",
                    "######",
                    "##....",
                    "##....",
                    "#####.",
                    "######",
                    "##..##",
                    "##..##",
                    "######",
                    ".####."),
                ['7'] = Latin(
                    "######",
                    "######",
                    "....##",
                    "...##.",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##..",
                    "..##.."),
                ['8'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "##..##",
                    ".####.",
                    ".####.",
                    "##..##",
                    "##..##",
                    "######",
                    ".####."),
                ['9'] = Latin(
                    ".####.",
                    "######",
                    "##..##",
                    "##..##",
                    "######",
                    ".#####",
                    "....##",
                    "....##",
                    "######",
                    ".####."),
                ['-'] = Latin(
                    "......",
                    "......",
                    "......",
                    "......",
                    "######",
                    "######",
                    "......",
                    "......",
                    "......",
                    "......"),
                ['.'] = Latin(
                    "...",
                    "...",
                    "...",
                    "...",
                    "...",
                    "...",
                    "...",
                    "...",
                    "##.",
                    "##.")
            };

            return map;
        }

        static Glyph Latin(params string[] rows)
        {
            return new Glyph(rows, false);
        }
    }
}
