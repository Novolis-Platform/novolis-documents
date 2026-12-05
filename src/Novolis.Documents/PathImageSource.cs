using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>File-backed image source.</summary>
public sealed record PathImageSource(string Path) : ImageSource
{
    /// <summary>Validates the path.</summary>
    public PathImageSource(string path, bool validate = true)
        : this(path)
    {
        if (validate)
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
    }
}
