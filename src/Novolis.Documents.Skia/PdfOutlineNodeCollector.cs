using Novolis.Documents.Layout;

namespace Novolis.Documents.Skia;

internal static class PdfOutlineNodeCollector
{
    internal static void Collect(
        IReadOnlyList<PdfOutlineEntry> entries,
        int parentIndex,
        List<OutlineNode> nodes)
    {
        var siblingIndexes = new List<int>();
        foreach (var entry in entries)
            AddEntry(entry, parentIndex, nodes, siblingIndexes);

        OutlineNodeLinker.LinkSiblings(nodes, siblingIndexes);
        OutlineNodeLinker.UpdateParent(nodes, parentIndex, siblingIndexes);
    }

    static void AddEntry(
        PdfOutlineEntry entry,
        int parentIndex,
        List<OutlineNode> nodes,
        List<int> siblingIndexes)
    {
        if (string.IsNullOrWhiteSpace(entry.Title) || entry.PageNumber < 1)
            return;
        var index = nodes.Count;
        siblingIndexes.Add(index);
        nodes.Add(new OutlineNode
        {
            Title = entry.Title.Trim(),
            PageIndex = entry.PageNumber - 1,
            ParentIndex = parentIndex,
        });
        var children = entry.Children;
        if (children is { Count: > 0 })
            Collect(children, index, nodes);
    }

}

internal static class OutlineNodeLinker
{
    internal static void LinkSiblings(List<OutlineNode> nodes, List<int> siblingIndexes)
    {
        for (var i = 0; i < siblingIndexes.Count; i++)
            nodes[siblingIndexes[i]] = WithSiblingLinks(nodes[siblingIndexes[i]], siblingIndexes, i);
    }

    static OutlineNode WithSiblingLinks(OutlineNode node, List<int> siblingIndexes, int i) =>
        node with
        {
            PrevIndex = i > 0 ? siblingIndexes[i - 1] : -1,
            NextIndex = i + 1 < siblingIndexes.Count ? siblingIndexes[i + 1] : -1,
        };

    internal static void UpdateParent(List<OutlineNode> nodes, int parentIndex, List<int> siblingIndexes)
    {
        if (parentIndex < 0 || siblingIndexes.Count == 0)
            return;
        nodes[parentIndex] = nodes[parentIndex] with
        {
            FirstChildIndex = siblingIndexes[0],
            LastChildIndex = siblingIndexes[^1],
            ChildCount = siblingIndexes.Count,
        };
    }
}