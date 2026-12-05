using System.Collections.ObjectModel;

namespace Novolis.Documents;

/// <summary>Vertical space content.</summary>
public sealed record Spacer(float HeightPt) : IContent
{
    /// <summary>Validates a non-negative height.</summary>
    public Spacer(float heightPt, bool validate = true)
        : this(heightPt)
    {
        if (validate)
            ArgumentOutOfRangeException.ThrowIfNegative(heightPt);
    }
}
