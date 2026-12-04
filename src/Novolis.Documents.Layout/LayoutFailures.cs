namespace Novolis.Documents.Layout;

/// <summary>One or more layout failures collected while paginating a document.</summary>
public sealed class LayoutFailures : Exception
{
    /// <summary>Creates an aggregate from collected failures.</summary>
    public LayoutFailures(IReadOnlyList<LayoutFailure> failures)
        : base(BuildMessage(failures))
    {
        ArgumentNullException.ThrowIfNull(failures);
        if (failures.Count == 0)
            throw new ArgumentException("At least one layout failure is required.", nameof(failures));
        Failures = failures;
    }

    /// <summary>Collected failures in encounter order.</summary>
    public IReadOnlyList<LayoutFailure> Failures { get; }

    static string BuildMessage(IReadOnlyList<LayoutFailure> failures) =>
        failures.Count == 1
            ? failures[0].Message
            : $"{failures.Count} layout failures:\n" + string.Join("\n", failures.Select(static f => f.Message));
}
