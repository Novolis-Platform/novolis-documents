using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Key/value content for compact summaries.</summary>
public sealed record KeyValue(string Key, IContent Value) : IContent
{
    /// <summary>Creates a textual key/value pair.</summary>
    public KeyValue(string key, string value)
        : this(key, new Text(value))
    {
    }

    /// <summary>Creates a numeric key/value pair.</summary>
    public KeyValue(string key, Number value)
        : this(key, (IContent)value)
    {
    }
}
