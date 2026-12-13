namespace Novolis.Documents;

/// <summary>Fenced <c>text</c> and <c>plaintext</c> carry prose, not source.</summary>
public static class DocumentProse
{
    /// <summary>True when the fence info string names an in-universe document.</summary>
    public static bool IsFence(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
            return false;

        var token = language.Trim();
        var split = token.IndexOfAny([' ', '\t']);
        if (split >= 0)
            token = token[..split];

        return token.Equals("text", StringComparison.OrdinalIgnoreCase)
            || token.Equals("plaintext", StringComparison.OrdinalIgnoreCase);
    }
}
