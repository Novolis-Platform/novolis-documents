using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Semantic table styling and pagination options.</summary>
public sealed record TableOptions
{
    /// <summary>Whether a header row is painted.</summary>
    public bool ShowHeader { get; init; } = true;

    /// <summary>Whether a header is repeated on continuation fragments.</summary>
    public bool RepeatHeader { get; init; } = true;

    /// <summary>Header background fill.</summary>
    public bool HeaderBackground { get; init; } = true;

    /// <summary>Cell padding in points.</summary>
    public float CellPaddingPt { get; init; } = 4f;

    /// <summary>Rule style.</summary>
    public TableRuleStyle RuleStyle { get; init; } = TableRuleStyle.Horizontal;

    /// <summary>Header row.</summary>
    public TableRow? Header { get; init; }

    /// <summary>Optional final summary row.</summary>
    public TableRow? Footer { get; init; }
}
