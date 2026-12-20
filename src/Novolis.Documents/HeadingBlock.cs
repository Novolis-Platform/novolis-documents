namespace Novolis.Documents;

/// <summary>Heading levels 1–6. Level 1 forces a page break when prior content exists.</summary>
public sealed class HeadingBlock : IBlock
{
    /// <summary>1 = top-level section, 2–6 = nested headings.</summary>
    public required int Level { get; init; }

    /// <summary>Heading text.</summary>
    public required string Text { get; init; }

    /// <summary>Optional source provenance.</summary>
    public ContentOrigin? Origin { get; init; }

    /// <summary>When false, the heading still prints but is omitted from the PDF outline.</summary>
    public bool InOutline { get; init; } = true;
}
