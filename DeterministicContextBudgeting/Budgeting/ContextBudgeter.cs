using DeterministicContextBudgeting.Domain;

namespace DeterministicContextBudgeting.Budgeting;

public sealed class ContextBudgeter
{
    private readonly ITokenEstimator _tokenEstimator;

    public ContextBudgeter(ITokenEstimator tokenEstimator)
    {
        _tokenEstimator = tokenEstimator ?? throw new ArgumentNullException(nameof(tokenEstimator));
    }

    public ContextBudgetingResult Pack(PromptBudgetRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var included = new List<PackedContextBlock>();
        var excluded = new List<ExcludedContextBlock>();
        var remainingContextTokens = request.AvailableContextTokens;

        var orderedCandidates = request.Candidates
            .OrderByDescending(static block => block.IsRequired)
            .ThenByDescending(static block => block.Priority)
            .ThenByDescending(static block => block.ObservedAtUtc)
            .ThenBy(static block => block.BlockId, StringComparer.Ordinal);

        foreach (var block in orderedCandidates)
        {
            var tokenCount = EstimateBlockTokens(block);
            if (tokenCount <= remainingContextTokens)
            {
                included.Add(new PackedContextBlock(block, tokenCount));
                remainingContextTokens -= tokenCount;
                continue;
            }

            var reason = block.IsRequired
                ? ExclusionReason.RequiredBlockTooLargeForBudget
                : ExclusionReason.ExceedsRemainingBudget;

            excluded.Add(new ExcludedContextBlock(block, tokenCount, reason));
        }

        var usedContextTokens = request.AvailableContextTokens - remainingContextTokens;

        return new ContextBudgetingResult(
            request.ModelContextWindowTokens,
            request.ReservedOutputTokens,
            request.FixedPromptTokens,
            request.AvailableContextTokens,
            usedContextTokens,
            remainingContextTokens,
            included,
            excluded);
    }

    private int EstimateBlockTokens(ContextBlock block)
    {
        var payload = $"""
id: {block.BlockId}
source: {block.Source}
priority: {block.Priority}
observed: {block.ObservedAtUtc:O}
required: {block.IsRequired}
content:
{block.Content}
""";

        return Math.Max(1, _tokenEstimator.EstimateTokens(payload));
    }
}
