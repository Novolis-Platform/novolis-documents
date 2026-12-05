using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Monospace-oriented code content retained for document consumers.</summary>
public sealed record Code(string Source, string? Language = null) : IContent
{
    /// <summary>Optional source provenance.</summary>
    public ContentOrigin? Origin { get; init; }
}
