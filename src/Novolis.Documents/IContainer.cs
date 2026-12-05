using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Owns nested content in a local vertical flow.</summary>
public interface IContainer : IContent
{
    /// <summary>Nested content in reading order.</summary>
    IReadOnlyList<IContent> Contents { get; }
}
