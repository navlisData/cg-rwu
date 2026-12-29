using System.Text;

using OpenTK.Mathematics;

using StbTrueTypeSharp;

using static StbTrueTypeSharp.StbTrueType;

namespace Engine.TextureProcessing.Text;

public sealed class StaticTextTextureFactory
{
    private readonly stbtt_fontinfo font;
    private readonly int lineHeight;
    private readonly int padding;
    private readonly float scale;

    /// <summary>
    ///     Initializes a factory that can rasterize static text into OpenGL textures.
    /// </summary>
    /// <param name="fontPath">The filesystem path to the TrueType font file.</param>
    /// <param name="fontSize">The font size (em) in pixels.</param>
    /// <param name="padding">Extra padding around the rendered glyph bounds.</param>
    public unsafe StaticTextTextureFactory(string fontPath, float fontSize, int padding = 2)
    {
        this.font = CreateFont(File.ReadAllBytes(fontPath), 0) ??
                    throw new InvalidDataException($"'{fontPath}' is not a valid TrueType font.");
        this.padding = padding;
        this.scale = stbtt_ScaleForMappingEmToPixels(this.font, fontSize);

        int ascent, descent, lineGap;
        stbtt_GetFontVMetrics(this.font, &ascent, &descent, &lineGap);
        this.lineHeight = (int)MathF.Round((ascent - descent + lineGap) * this.scale);
    }

    /// <summary>
    ///     Rasterizes the given text into a texture that tightly fits the visible glyphs.
    /// </summary>
    /// <param name="text">The text to render, may contain line breaks.</param>
    /// <param name="color">The text color.</param>
    /// <param name="textAlignment">The alignment of the lines relative to the longest one.</param>
    /// <returns>A texture containing the rasterized text.</returns>
    public Texture2D CreateTexture(string text, Color4 color, TextAlignment textAlignment = TextAlignment.Start)
    {
        ArgumentNullException.ThrowIfNull(text);

        List<Glyph> glyphs = this.LayOut(text, textAlignment);
        Box2i bounds = glyphs.Count == 0 ? default : glyphs[0].Bounds;
        foreach (Glyph glyph in glyphs)
        {
            bounds = new Box2i(Vector2i.ComponentMin(bounds.Min, glyph.Bounds.Min),
                Vector2i.ComponentMax(bounds.Max, glyph.Bounds.Max));
        }

        int width = Math.Max(1, bounds.Size.X + (this.padding * 2));
        int height = Math.Max(1, bounds.Size.Y + (this.padding * 2));
        byte[] coverage = new byte[width * height];

        foreach (Glyph glyph in glyphs)
        {
            this.Rasterize(glyph, coverage, width, glyph.Bounds.Min - bounds.Min + new Vector2i(this.padding));
        }

        return new Texture2D(Colorize(coverage, width, height, color), width, height);
    }

    /// <summary>
    ///     Places all visible glyphs, with Y pointing down and the baseline of the first line at 0.
    /// </summary>
    private unsafe List<Glyph> LayOut(string text, TextAlignment textAlignment)
    {
        string[] lines = text.Split('\n');
        float maxWidth = lines.Max(this.MeasureWidth);
        List<Glyph> glyphs = [];

        for (int line = 0; line < lines.Length; line++)
        {
            float remainingWidth = maxWidth - this.MeasureWidth(lines[line]);
            float x = textAlignment switch
            {
                TextAlignment.Center => remainingWidth / 2f,
                TextAlignment.End => remainingWidth,
                _ => 0f
            };
            int baseline = line * this.lineHeight;
            int previous = 0;

            foreach (Rune rune in lines[line].EnumerateRunes())
            {
                x += this.Kerning(previous, rune.Value);

                int pixelX = (int)MathF.Floor(x);
                float shiftX = x - pixelX;

                int x0, y0, x1, y1;
                stbtt_GetCodepointBitmapBoxSubpixel(this.font, rune.Value, this.scale, this.scale, shiftX, 0f,
                    &x0, &y0, &x1, &y1);

                // Whitespace has no bitmap.
                if (x1 > x0 && y1 > y0)
                {
                    glyphs.Add(new Glyph(rune.Value, shiftX,
                        new Box2i(pixelX + x0, baseline + y0, pixelX + x1, baseline + y1)));
                }

                x += this.Advance(rune.Value);
                previous = rune.Value;
            }
        }

        return glyphs;
    }

    private float MeasureWidth(string line)
    {
        float width = 0f;
        int previous = 0;

        foreach (Rune rune in line.EnumerateRunes())
        {
            width += this.Kerning(previous, rune.Value) + this.Advance(rune.Value);
            previous = rune.Value;
        }

        return width;
    }

    private unsafe float Advance(int codepoint)
    {
        int advance, leftSideBearing;
        stbtt_GetCodepointHMetrics(this.font, codepoint, &advance, &leftSideBearing);
        return advance * this.scale;
    }

    private float Kerning(int previous, int codepoint)
    {
        return previous == 0 ? 0f : stbtt_GetCodepointKernAdvance(this.font, previous, codepoint) * this.scale;
    }

    private unsafe void Rasterize(in Glyph glyph, byte[] target, int targetWidth, Vector2i position)
    {
        Vector2i size = glyph.Bounds.Size;
        byte[] bitmap = new byte[size.X * size.Y];
        fixed (byte* output = bitmap)
        {
            stbtt_MakeCodepointBitmapSubpixel(this.font, output, size.X, size.Y, size.X, this.scale, this.scale,
                glyph.ShiftX, 0f, glyph.Codepoint);
        }

        for (int y = 0; y < size.Y; y++)
        {
            for (int x = 0; x < size.X; x++)
            {
                // The boxes of neighboring glyphs can overlap.
                ref byte pixel = ref target[((position.Y + y) * targetWidth) + position.X + x];
                pixel = Math.Max(pixel, bitmap[(y * size.X) + x]);
            }
        }
    }

    /// <summary>
    ///     Converts coverage to RGBA pixels, flipped vertically as OpenGL expects the bottom row first.
    /// </summary>
    private static byte[] Colorize(byte[] coverage, int width, int height, Color4 color)
    {
        byte[] pixels = new byte[coverage.Length * 4];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int target = (((height - 1 - y) * width) + x) * 4;
                pixels[target] = (byte)(color.R * 255f);
                pixels[target + 1] = (byte)(color.G * 255f);
                pixels[target + 2] = (byte)(color.B * 255f);
                pixels[target + 3] = (byte)(color.A * coverage[(y * width) + x]);
            }
        }

        return pixels;
    }

    private readonly record struct Glyph(int Codepoint, float ShiftX, Box2i Bounds);
}