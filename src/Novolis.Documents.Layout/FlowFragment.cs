using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Fragment of a normal vertical section.</summary>
public sealed record FlowFragment(
    ISection Source,
    IReadOnlyList<IContent> Contents,
    float HeightPt) : SectionFragment(Source, HeightPt);
