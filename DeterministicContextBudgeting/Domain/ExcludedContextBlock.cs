namespace DeterministicContextBudgeting.Domain;

public enum ExclusionReason
{
    ExceedsRemainingBudget = 1,
    RequiredBlockTooLargeForBudget = 2
}

public sealed class ExcludedContextBlock
{
    public ExcludedContextBlock(ContextBlock block, int tokenCount, ExclusionReason reason)
    {
        Block = block ?? throw new ArgumentNullException(nameof(block));
        TokenCount = tokenCount > 0
            ? tokenCount
            : throw new ArgumentOutOfRangeException(nameof(tokenCount), "TokenCount must be greater than zero.");
        Reason = reason;
    }

    public ContextBlock Block { get; }

    public int TokenCount { get; }

    public ExclusionReason Reason { get; }
}
