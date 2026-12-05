using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Positioned semantic fragment on a page.</summary>
public sealed record PlacedFragment(
    SectionFragment Fragment,
    float YInContentPt,
    float HeightPt)
{
    /// <summary>Source section.</summary>
    public ISection Section => Fragment.Source;
}
