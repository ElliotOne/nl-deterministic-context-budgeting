using DeterministicContextBudgeting.Budgeting;
using DeterministicContextBudgeting.Domain;

namespace DeterministicContextBudgeting.Tests;

public sealed class ContextBudgeterTests
{
    [Fact]
    public void Pack_ProducesStableSelection_WhenInputOrderChanges()
    {
        var timestamp = new DateTimeOffset(2026, 3, 13, 10, 0, 0, TimeSpan.Zero);
        var blocks = new[]
        {
            NewBlock("C", "TOKEN=50", priority: 80, timestamp.AddMinutes(2), isRequired: false),
            NewBlock("A", "TOKEN=25", priority: 95, timestamp, isRequired: true),
            NewBlock("B", "TOKEN=40", priority: 80, timestamp.AddMinutes(1), isRequired: false),
            NewBlock("D", "TOKEN=20", priority: 85, timestamp.AddMinutes(3), isRequired: true)
        };

        var request1 = new PromptBudgetRequest(200, 50, 40, blocks);
        var request2 = new PromptBudgetRequest(200, 50, 40, blocks.Reverse().ToArray());

        var budgeter = new ContextBudgeter(new MarkerTokenEstimator());

        var result1 = budgeter.Pack(request1);
        var result2 = budgeter.Pack(request2);

        Assert.Equal(new[] { "A", "D", "C" }, result1.IncludedBlocks.Select(static b => b.Block.BlockId).ToArray());
        Assert.Equal(result1.IncludedBlocks.Select(static b => b.Block.BlockId), result2.IncludedBlocks.Select(static b => b.Block.BlockId));
        Assert.Contains(result1.ExcludedBlocks, static b => b.Block.BlockId == "B" && b.Reason == ExclusionReason.ExceedsRemainingBudget);
    }

    [Fact]
    public void Pack_FlagsRequiredOverflow_WhenRequiredBlockDoesNotFit()
    {
        var timestamp = new DateTimeOffset(2026, 3, 13, 10, 0, 0, TimeSpan.Zero);
        var blocks = new[]
        {
            NewBlock("REQ-LARGE", "TOKEN=70", priority: 100, timestamp, isRequired: true),
            NewBlock("OPT-SMALL", "TOKEN=20", priority: 50, timestamp.AddMinutes(1), isRequired: false)
        };

        var request = new PromptBudgetRequest(150, 50, 40, blocks);
        var budgeter = new ContextBudgeter(new MarkerTokenEstimator());

        var result = budgeter.Pack(request);

        Assert.False(result.CanProceed);
        Assert.True(result.HasRequiredOverflow);
        Assert.Contains(
            result.ExcludedBlocks,
            static block => block.Block.BlockId == "REQ-LARGE" && block.Reason == ExclusionReason.RequiredBlockTooLargeForBudget);
        Assert.Contains(result.IncludedBlocks, static block => block.Block.BlockId == "OPT-SMALL");
    }

    [Fact]
    public void Pack_RespectsReservedAndFixedBudgets()
    {
        var timestamp = new DateTimeOffset(2026, 3, 13, 10, 0, 0, TimeSpan.Zero);
        var blocks = new[]
        {
            NewBlock("A", "TOKEN=240", priority: 90, timestamp.AddMinutes(3), isRequired: false),
            NewBlock("B", "TOKEN=180", priority: 80, timestamp.AddMinutes(2), isRequired: false),
            NewBlock("C", "TOKEN=150", priority: 70, timestamp.AddMinutes(1), isRequired: false)
        };

        var request = new PromptBudgetRequest(1000, 300, 200, blocks);
        var budgeter = new ContextBudgeter(new MarkerTokenEstimator());

        var result = budgeter.Pack(request);

        Assert.Equal(500, result.AvailableContextTokens);
        Assert.Equal(420, result.UsedContextTokens);
        Assert.Equal(80, result.RemainingContextTokens);
        Assert.Equal(new[] { "A", "B" }, result.IncludedBlocks.Select(static b => b.Block.BlockId).ToArray());
        Assert.Contains(result.ExcludedBlocks, static block => block.Block.BlockId == "C");
    }

    [Fact]
    public void Pack_UsesBlockIdAsFinalTieBreaker()
    {
        var timestamp = new DateTimeOffset(2026, 3, 13, 10, 0, 0, TimeSpan.Zero);
        var blocks = new[]
        {
            NewBlock("Z", "TOKEN=40", priority: 80, timestamp, isRequired: false),
            NewBlock("A", "TOKEN=40", priority: 80, timestamp, isRequired: false)
        };

        var request = new PromptBudgetRequest(200, 100, 60, blocks);
        var budgeter = new ContextBudgeter(new MarkerTokenEstimator());

        var result = budgeter.Pack(request);

        Assert.Single(result.IncludedBlocks);
        Assert.Equal("A", result.IncludedBlocks[0].Block.BlockId);
    }

    private static ContextBlock NewBlock(
        string blockId,
        string tokenMarker,
        int priority,
        DateTimeOffset observedAtUtc,
        bool isRequired) =>
        new(
            blockId,
            source: "test-source",
            content: $"{tokenMarker} sample payload for {blockId}",
            priority,
            observedAtUtc,
            isRequired);

    private sealed class MarkerTokenEstimator : ITokenEstimator
    {
        public int EstimateTokens(string text)
        {
            const string marker = "TOKEN=";
            var markerIndex = text.IndexOf(marker, StringComparison.Ordinal);
            if (markerIndex < 0)
            {
                return 1;
            }

            markerIndex += marker.Length;
            var endIndex = markerIndex;

            while (endIndex < text.Length && char.IsDigit(text[endIndex]))
            {
                endIndex++;
            }

            var tokenText = text[markerIndex..endIndex];
            return int.TryParse(tokenText, out var tokens) ? tokens : 1;
        }
    }
}
