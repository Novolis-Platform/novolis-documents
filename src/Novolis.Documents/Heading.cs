using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Hierarchical heading content.</summary>
/// <param name="Value">Heading text.</param>
/// <param name="Level">Heading level used for type size and outline nesting.</param>
/// <param name="Style">Optional text style.</param>
/// <param name="InOutline">When false, the heading still prints but is omitted from the PDF outline.</param>
public sealed record Heading(string Value, int Level = 1, ContentStyle? Style = null, bool InOutline = true) : IContent;
