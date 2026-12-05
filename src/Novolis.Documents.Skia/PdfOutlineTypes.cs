namespace Novolis.Documents.Skia;

internal readonly record struct PdfPageRef(int ObjectNumber, float Height);

internal readonly record struct PdfStructure(
    int Size,
    int Root,
    int Info,
    int StartXref,
    string CatalogDictionary,
    List<PdfPageRef> Pages);

internal sealed record OutlineNode
{
    public required string Title { get; init; }
    public required int PageIndex { get; init; }
    public int ParentIndex { get; init; } = -1;
    public int PrevIndex { get; init; } = -1;
    public int NextIndex { get; init; } = -1;
    public int FirstChildIndex { get; init; } = -1;
    public int LastChildIndex { get; init; } = -1;
    public int ChildCount { get; init; }
}