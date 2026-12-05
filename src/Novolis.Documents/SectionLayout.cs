using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Common section-level pagination policy.</summary>
public sealed record SectionLayout
{
    /// <summary>When true, move the complete section when it fits on an empty page.</summary>
    public bool KeepTogether { get; init; }

    /// <summary>When true, reserve room for the next section's minimum fragment.</summary>
    public bool KeepWithNext { get; init; }

    /// <summary>Space before the section in points.</summary>
    public float SpaceBefore { get; init; }

    /// <summary>Space after the section in points.</summary>
    public float SpaceAfter { get; init; }

    /// <summary>Default section policy.</summary>
    public static SectionLayout Default { get; } = new();
}
