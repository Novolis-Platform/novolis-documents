using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Requested image size in points.</summary>
public sealed record ImageSizing(float WidthPt, float HeightPt)
{
    /// <summary>Validates positive dimensions.</summary>
    public ImageSizing(float widthPt, float heightPt, bool validate = true)
        : this(widthPt, heightPt)
    {
        if (validate)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(widthPt);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(heightPt);
        }
    }
}
