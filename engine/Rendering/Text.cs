using Engine.TextureProcessing;

using OpenTK.Mathematics;

namespace Engine.Rendering;

/// <summary>
///     Text at the position of a <see cref="UiTransform" />. Its size depends on the font.
/// </summary>
/// <param name="Value">May contain line breaks.</param>
public record struct Text(
    string Value,
    Font Font,
    Color4 Color,
    Pivot Pivot,
    TextAlignment Alignment = TextAlignment.Start);