namespace Novolis.Documents;

/// <summary>Optional source provenance for a semantic section or content node.</summary>
/// <param name="Path">Source file path when known.</param>
/// <param name="StartLine">1-based inclusive start line when known.</param>
/// <param name="EndLine">1-based inclusive end line when known.</param>
/// <param name="NearestHeading">Nearest preceding heading text when known.</param>
/// <param name="BlockKind">Stable block kind (code-fence, callout, table-row, image, …).</param>
/// <param name="BlockIndex">0-based block index in the source document when known.</param>
public sealed record ContentOrigin(
    string? Path = null,
    int? StartLine = null,
    int? EndLine = null,
    string? NearestHeading = null,
    string? BlockKind = null,
    int? BlockIndex = null);
