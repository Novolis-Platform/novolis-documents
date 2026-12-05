using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>A table column.</summary>
public sealed record TableColumn(
    ColumnWidth Width,
    HorizontalAlignment Alignment = HorizontalAlignment.Left);
