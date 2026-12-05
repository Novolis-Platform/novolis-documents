using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Rule content, usually used for scene breaks.</summary>
public sealed record Rule(DocumentColor Color, float StrokeWidthPt = 0.6f) : IContent
{
    /// <summary>Creates a neutral rule.</summary>
    public Rule()
        : this(DocumentColor.Gray)
    {
    }
}
