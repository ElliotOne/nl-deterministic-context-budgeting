namespace DeterministicContextBudgeting.Domain;

public sealed class ContextBlock
{
    public ContextBlock(
        string blockId,
        string source,
        string content,
        int priority,
        DateTimeOffset observedAtUtc,
        bool isRequired = false)
    {
        if (string.IsNullOrWhiteSpace(blockId))
        {
            throw new ArgumentException("BlockId is required.", nameof(blockId));
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("Source is required.", nameof(source));
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("Content is required.", nameof(content));
        }

        if (priority is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(priority), "Priority must be in range 0..100.");
        }

        BlockId = blockId.Trim();
        Source = source.Trim();
        Content = content.Trim();
        Priority = priority;
        ObservedAtUtc = observedAtUtc;
        IsRequired = isRequired;
    }

    public string BlockId { get; }

    public string Source { get; }

    public string Content { get; }

    public int Priority { get; }

    public DateTimeOffset ObservedAtUtc { get; }

    public bool IsRequired { get; }
}
