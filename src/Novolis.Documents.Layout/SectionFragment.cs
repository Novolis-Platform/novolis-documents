using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Renderer-independent semantic fragment produced by section layout.</summary>
public abstract record SectionFragment(ISection Source, float HeightPt);
