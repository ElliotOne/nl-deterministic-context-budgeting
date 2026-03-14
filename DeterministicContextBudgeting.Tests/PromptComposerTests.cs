using DeterministicContextBudgeting.Domain;
using DeterministicContextBudgeting.Prompting;

namespace DeterministicContextBudgeting.Tests;

public sealed class PromptComposerTests
{
    [Fact]
    public void Compose_PreservesIncludedBlockOrder()
    {
        var first = new PackedContextBlock(
            new ContextBlock(
                blockId: "BLOCK-1",
                source: "src-a",
                content: "First block content",
                priority: 90,
                observedAtUtc: new DateTimeOffset(2026, 3, 13, 10, 0, 0, TimeSpan.Zero),
                isRequired: true),
            tokenCount: 20);

        var second = new PackedContextBlock(
            new ContextBlock(
                blockId: "BLOCK-2",
                source: "src-b",
                content: "Second block content",
                priority: 70,
                observedAtUtc: new DateTimeOffset(2026, 3, 13, 10, 1, 0, TimeSpan.Zero)),
            tokenCount: 30);

        var prompt = PromptComposer.Compose(
            systemInstructions: "System instruction",
            userTask: "User task",
            includedBlocks: new[] { first, second });

        var firstIndex = prompt.IndexOf("### Block BLOCK-1", StringComparison.Ordinal);
        var secondIndex = prompt.IndexOf("### Block BLOCK-2", StringComparison.Ordinal);

        Assert.True(firstIndex >= 0);
        Assert.True(secondIndex >= 0);
        Assert.True(firstIndex < secondIndex);
    }
}
