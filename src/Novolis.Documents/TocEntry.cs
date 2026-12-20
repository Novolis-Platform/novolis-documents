namespace Novolis.Documents;

/// <summary>One contents line.</summary>
/// <param name="Title">Heading title.</param>
/// <param name="PageNumber">1-based page number within the finished plan (0 until layout fills).</param>
/// <param name="Level">Heading level used to nest outline bookmarks. Level 1 is a root entry.</param>
public sealed record TocEntry(string Title, int PageNumber = 0, int Level = 1);
