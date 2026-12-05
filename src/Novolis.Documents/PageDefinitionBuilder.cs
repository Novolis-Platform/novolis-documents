namespace Novolis.Documents;

/// <summary>Builds a page definition from sections.</summary>
public sealed class PageDefinitionBuilder
{
    readonly List<ISection> _sections = [];

    /// <summary>Adds a vertical section.</summary>
    public PageDefinitionBuilder Section(Action<SectionBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new SectionBuilder();
        configure(builder);
        _sections.Add(builder.Build());
        return this;
    }

    /// <summary>Adds a pre-built section.</summary>
    public PageDefinitionBuilder Add(ISection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        _sections.Add(section);
        return this;
    }

    /// <summary>Adds a columns section.</summary>
    public PageDefinitionBuilder Columns(Action<ColumnsSectionBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new ColumnsSectionBuilder();
        configure(builder);
        _sections.Add(builder.Build());
        return this;
    }

    /// <summary>Adds a table section.</summary>
    public PageDefinitionBuilder Table(Action<SemanticTableBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new SemanticTableBuilder();
        configure(builder);
        _sections.Add(builder.Build());
        return this;
    }

    internal PageDefinition Build() => new(_sections);
}
