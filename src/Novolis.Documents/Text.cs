using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Text content that remains semantic until layout and rendering.</summary>
public sealed record Text(string Value, ContentStyle? Style = null) : IContent
{
    /// <summary>Creates text while accepting null as an empty value.</summary>
    public static Text Empty { get; } = new(string.Empty);
}
