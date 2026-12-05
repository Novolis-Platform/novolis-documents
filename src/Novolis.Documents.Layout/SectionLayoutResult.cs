using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Explicit result of attempting to lay out a section.</summary>
public abstract record SectionLayoutResult
{
    /// <summary>The complete section fragment fits.</summary>
    public sealed record Fits(SectionFragment Fragment) : SectionLayoutResult;

    /// <summary>A head fits and the returned tail continues later.</summary>
    public sealed record Split(SectionFragment Head, ISection Tail) : SectionLayoutResult;

    /// <summary>The section should be retried on a new page.</summary>
    public sealed record NeedsNewPage : SectionLayoutResult;

    /// <summary>The section cannot be represented in the available geometry.</summary>
    public sealed record Impossible(LayoutFailure Failure) : SectionLayoutResult;
}
