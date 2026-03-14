namespace DeterministicContextBudgeting.Domain;

public sealed class PromptBudgetRequest
{
    public PromptBudgetRequest(
        int modelContextWindowTokens,
        int reservedOutputTokens,
        int fixedPromptTokens,
        IReadOnlyCollection<ContextBlock> candidates)
    {
        if (modelContextWindowTokens <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(modelContextWindowTokens),
                "ModelContextWindowTokens must be greater than zero.");
        }

        if (reservedOutputTokens < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(reservedOutputTokens),
                "ReservedOutputTokens must be zero or greater.");
        }

        if (fixedPromptTokens < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(fixedPromptTokens),
                "FixedPromptTokens must be zero or greater.");
        }

        ArgumentNullException.ThrowIfNull(candidates);

        ModelContextWindowTokens = modelContextWindowTokens;
        ReservedOutputTokens = reservedOutputTokens;
        FixedPromptTokens = fixedPromptTokens;
        Candidates = candidates.ToArray();

        if (Candidates.Any(static block => block is null))
        {
            throw new InvalidOperationException("Candidate blocks cannot contain null entries.");
        }

        if (AvailableContextTokens <= 0)
        {
            throw new InvalidOperationException(
                "No context budget available. ReservedOutputTokens + FixedPromptTokens must be less than ModelContextWindowTokens.");
        }
    }

    public int ModelContextWindowTokens { get; }

    public int ReservedOutputTokens { get; }

    public int FixedPromptTokens { get; }

    public IReadOnlyCollection<ContextBlock> Candidates { get; }

    public int AvailableContextTokens => ModelContextWindowTokens - ReservedOutputTokens - FixedPromptTokens;
}
