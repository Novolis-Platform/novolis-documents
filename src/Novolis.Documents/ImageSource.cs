using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Image source independent of a renderer.</summary>
public abstract record ImageSource
{
    /// <summary>Creates a file-backed image source.</summary>
    public static ImageSource FromPath(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        return new PathImageSource(path);
    }

    /// <summary>Creates a byte-backed image source.</summary>
    public static ImageSource FromBytes(byte[] data, bool svg = false)
    {
        ArgumentNullException.ThrowIfNull(data);
        return svg ? new SvgImageSource(data) : new RasterImageSource(data);
    }
}
