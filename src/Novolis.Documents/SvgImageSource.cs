using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>SVG image bytes.</summary>
public sealed record SvgImageSource(byte[] Data) : ImageSource
{
    /// <summary>Copies the supplied bytes.</summary>
    public SvgImageSource(byte[] data, bool copy = true)
        : this(copy ? data.ToArray() : data)
    {
        ArgumentNullException.ThrowIfNull(data);
    }
}
