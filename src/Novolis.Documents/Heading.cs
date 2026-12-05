using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Hierarchical heading content.</summary>
public sealed record Heading(string Value, int Level = 1, ContentStyle? Style = null) : IContent;
