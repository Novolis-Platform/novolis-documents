using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Document-wide style defaults.</summary>
public sealed record DocumentTheme
{
    /// <summary>Typography defaults.</summary>
    public Typography Typography { get; init; } = new();

    /// <summary>Body ink.</summary>
    public DocumentColor TextColor { get; init; } = DocumentColor.Black;

    /// <summary>Table header fill.</summary>
    public DocumentColor TableHeaderBackground { get; init; } = DocumentColor.LightGray;

    /// <summary>Table rule ink.</summary>
    public DocumentColor TableRuleColor { get; init; } = DocumentColor.Gray;

    /// <summary>Default theme.</summary>
    public static DocumentTheme Default { get; } = new();
}
