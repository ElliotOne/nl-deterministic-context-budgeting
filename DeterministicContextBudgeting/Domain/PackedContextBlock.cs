namespace DeterministicContextBudgeting.Domain;

public sealed class PackedContextBlock
{
    public PackedContextBlock(ContextBlock block, int tokenCount)
    {
        Block = block ?? throw new ArgumentNullException(nameof(block));
        TokenCount = tokenCount > 0
            ? tokenCount
            : throw new ArgumentOutOfRangeException(nameof(tokenCount), "TokenCount must be greater than zero.");
    }

    public ContextBlock Block { get; }

    public int TokenCount { get; }
}
