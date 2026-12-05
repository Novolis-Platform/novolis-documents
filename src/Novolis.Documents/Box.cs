using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Simple bordered content container.</summary>
public sealed class Box : ISection, IContainer
{
    /// <summary>Creates a boxed section.</summary>
    public Box(IEnumerable<IContent> contents, SectionLayout? layout = null)
    {
        ArgumentNullException.ThrowIfNull(contents);
        Contents = contents.ToArray();
        Layout = layout ?? SectionLayout.Default;
    }

    /// <inheritdoc />
    public IReadOnlyList<IContent> Contents { get; }

    /// <summary>Pagination policy.</summary>
    public SectionLayout Layout { get; }

    /// <summary>Optional source provenance.</summary>
    public ContentOrigin? Origin { get; init; }

    /// <summary>Box fill.</summary>
    public DocumentColor? Background { get; init; } = DocumentColor.LightGray;

    /// <summary>Box border.</summary>
    public DocumentColor BorderColor { get; init; } = DocumentColor.Gray;
}
