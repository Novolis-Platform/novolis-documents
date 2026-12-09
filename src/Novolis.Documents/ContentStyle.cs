using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Optional presentation details for text content.</summary>
public sealed record ContentStyle
{
    /// <summary>Optional font family hint.</summary>
    public string? FontFamily { get; init; }

    /// <summary>Optional font size in points.</summary>
    public float? FontSizePt { get; init; }

    /// <summary>Optional line-height multiplier. Unset text uses the document body leading.</summary>
    public float? LineHeight { get; init; }

    /// <summary>Whether the text uses a bold face.</summary>
    public bool Bold { get; init; }

    /// <summary>Text ink.</summary>
    public DocumentColor Color { get; init; } = DocumentColor.Black;
}
