using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Fragment of a boxed content section.</summary>
public sealed record BoxFragment(
    ISection Source,
    float HeightPt) : SectionFragment(Source, HeightPt);
