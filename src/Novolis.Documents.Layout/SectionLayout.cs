using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Typed layout failure categories.</summary>
public enum LayoutFailureKind
{
    /// <summary>A section cannot fit the usable page area.</summary>
    SectionTooLarge,

    /// <summary>A table row cannot fit an empty page.</summary>
    TableRowTooLarge,

    /// <summary>The page has no usable content area.</summary>
    NoUsablePageArea,

    /// <summary>A width configuration cannot be resolved.</summary>
    InvalidColumnConfiguration,

    /// <summary>A keep-together request cannot be satisfied.</summary>
    UnsatisfiableKeepTogether,

    /// <summary>The content type has no layout implementation.</summary>
    UnsupportedContent,
}
