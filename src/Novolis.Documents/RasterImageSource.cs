using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Raster image bytes.</summary>
public sealed record RasterImageSource(byte[] Data) : ImageSource
{
    /// <summary>Copies the supplied bytes.</summary>
    public RasterImageSource(byte[] data, bool copy = true)
        : this(copy ? data.ToArray() : data)
    {
        ArgumentNullException.ThrowIfNull(data);
    }
}
