using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Image content with renderer-neutral source and fixed dimensions.</summary>
public sealed record Image(ImageSource Source, ImageSizing Sizing) : IContent
{
    /// <summary>Creates a file-backed image.</summary>
    public Image(string path, float widthPt, float heightPt)
        : this(ImageSource.FromPath(path), new ImageSizing(widthPt, heightPt))
    {
    }

    /// <summary>Creates a byte-backed image.</summary>
    public Image(byte[] data, float widthPt, float heightPt, bool svg = false)
        : this(ImageSource.FromBytes(data, svg), new ImageSizing(widthPt, heightPt))
    {
    }
}
