using Novolis.Documents;

namespace Novolis.Documents.Layout;

/// <summary>Structured diagnostic raised by section pagination.</summary>
public sealed class LayoutFailure : Exception
{
    /// <summary>Creates a diagnostic.</summary>
    public LayoutFailure(
        LayoutFailureKind kind,
        string message,
        Type? sectionType = null,
        float availableWidthPt = 0f,
        float availableHeightPt = 0f,
        float measuredHeightPt = 0f,
        int? rowIndex = null,
        ContentOrigin? origin = null,
        float? pageBodyHeightPt = null,
        float? remainingHeightPt = null)
        : base(FormatMessage(
            message,
            origin,
            measuredHeightPt,
            pageBodyHeightPt ?? availableHeightPt,
            remainingHeightPt))
    {
        Kind = kind;
        Code = ToCode(kind);
        SectionType = sectionType;
        AvailableWidthPt = availableWidthPt;
        AvailableHeightPt = availableHeightPt;
        MeasuredHeightPt = measuredHeightPt;
        RowIndex = rowIndex;
        Origin = origin;
        PageBodyHeightPt = pageBodyHeightPt ?? availableHeightPt;
        RemainingHeightPt = remainingHeightPt;
    }

    /// <summary>Failure category.</summary>
    public LayoutFailureKind Kind { get; }

    /// <summary>Stable kebab-case diagnostic code.</summary>
    public string Code { get; }

    /// <summary>Section type being laid out.</summary>
    public Type? SectionType { get; }

    /// <summary>Width available at the failure point.</summary>
    public float AvailableWidthPt { get; }

    /// <summary>Height available at the failure point.</summary>
    public float AvailableHeightPt { get; }

    /// <summary>Full usable page body height in points.</summary>
    public float PageBodyHeightPt { get; }

    /// <summary>Space remaining on the current page when known.</summary>
    public float? RemainingHeightPt { get; }

    /// <summary>Measured height of the failing item.</summary>
    public float MeasuredHeightPt { get; }

    /// <summary>Table row index when the failure concerns a row.</summary>
    public int? RowIndex { get; }

    /// <summary>Optional source provenance.</summary>
    public ContentOrigin? Origin { get; }

    /// <summary>Maps <paramref name="kind"/> to a stable diagnostic code.</summary>
    public static string ToCode(LayoutFailureKind kind) => kind switch
    {
        LayoutFailureKind.SectionTooLarge => "section-too-large",
        LayoutFailureKind.TableRowTooLarge => "table-row-too-large",
        LayoutFailureKind.NoUsablePageArea => "no-usable-page-area",
        LayoutFailureKind.InvalidColumnConfiguration => "invalid-column-configuration",
        LayoutFailureKind.UnsatisfiableKeepTogether => "unsatisfiable-keep-together",
        LayoutFailureKind.UnsupportedContent => "unsupported-content",
        _ => kind.ToString().ToLowerInvariant(),
    };

    static string FormatMessage(
        string message,
        ContentOrigin? origin,
        float measuredHeightPt,
        float pageBodyHeightPt,
        float? remainingHeightPt)
    {
        var parts = new List<string> { message };
        if (origin is not null)
        {
            if (!string.IsNullOrWhiteSpace(origin.Path))
                parts.Add($"path={origin.Path}");
            if (origin.StartLine is int start)
            {
                parts.Add(origin.EndLine is int end && end != start
                    ? $"lines={start}-{end}"
                    : $"line={start}");
            }
            else if (origin.BlockIndex is int index)
                parts.Add($"block-index={index}");
            if (!string.IsNullOrWhiteSpace(origin.NearestHeading))
                parts.Add($"heading={origin.NearestHeading}");
            if (!string.IsNullOrWhiteSpace(origin.BlockKind))
                parts.Add($"block={origin.BlockKind}");
        }

        if (measuredHeightPt > 0f || pageBodyHeightPt > 0f || remainingHeightPt is > 0f)
        {
            parts.Add($"measured={measuredHeightPt:0.##}pt");
            parts.Add($"page-body={pageBodyHeightPt:0.##}pt");
            if (remainingHeightPt is float remaining)
                parts.Add($"remaining={remaining:0.##}pt");
        }

        return string.Join("; ", parts);
    }
}
