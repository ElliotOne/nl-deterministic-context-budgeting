namespace DeterministicContextBudgeting.Domain;

public sealed class ContextBudgetingResult
{
    public ContextBudgetingResult(
        int modelContextWindowTokens,
        int reservedOutputTokens,
        int fixedPromptTokens,
        int availableContextTokens,
        int usedContextTokens,
        int remainingContextTokens,
        IReadOnlyList<PackedContextBlock> includedBlocks,
        IReadOnlyList<ExcludedContextBlock> excludedBlocks)
    {
        if (modelContextWindowTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(modelContextWindowTokens));
        }

        if (reservedOutputTokens < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(reservedOutputTokens));
        }

        if (fixedPromptTokens < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fixedPromptTokens));
        }

        if (availableContextTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(availableContextTokens));
        }

        if (usedContextTokens < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(usedContextTokens));
        }

        if (usedContextTokens > availableContextTokens)
        {
            throw new ArgumentOutOfRangeException(nameof(usedContextTokens), "Used context tokens cannot exceed available tokens.");
        }

        if (remainingContextTokens < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(remainingContextTokens));
        }

        if (remainingContextTokens > availableContextTokens)
        {
            throw new ArgumentOutOfRangeException(nameof(remainingContextTokens), "Remaining context tokens cannot exceed available tokens.");
        }

        if (usedContextTokens + remainingContextTokens != availableContextTokens)
        {
            throw new InvalidOperationException("Used and remaining tokens must equal available context tokens.");
        }

        ArgumentNullException.ThrowIfNull(includedBlocks);
        ArgumentNullException.ThrowIfNull(excludedBlocks);

        ModelContextWindowTokens = modelContextWindowTokens;
        ReservedOutputTokens = reservedOutputTokens;
        FixedPromptTokens = fixedPromptTokens;
        AvailableContextTokens = availableContextTokens;
        UsedContextTokens = usedContextTokens;
        RemainingContextTokens = remainingContextTokens;
        IncludedBlocks = includedBlocks;
        ExcludedBlocks = excludedBlocks;
    }

    public int ModelContextWindowTokens { get; }

    public int ReservedOutputTokens { get; }

    public int FixedPromptTokens { get; }

    public int AvailableContextTokens { get; }

    public int UsedContextTokens { get; }

    public int RemainingContextTokens { get; }

    public IReadOnlyList<PackedContextBlock> IncludedBlocks { get; }

    public IReadOnlyList<ExcludedContextBlock> ExcludedBlocks { get; }

    public bool HasRequiredOverflow => ExcludedBlocks.Any(
        static block => block.Reason == ExclusionReason.RequiredBlockTooLargeForBudget);

    public bool CanProceed => !HasRequiredOverflow;
}
