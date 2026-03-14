using System.Text;
using DeterministicContextBudgeting.Domain;

namespace DeterministicContextBudgeting.Prompting;

public static class PromptComposer
{
    public static string Compose(
        string systemInstructions,
        string userTask,
        IReadOnlyCollection<PackedContextBlock> includedBlocks)
    {
        if (string.IsNullOrWhiteSpace(systemInstructions))
        {
            throw new ArgumentException("System instructions are required.", nameof(systemInstructions));
        }

        if (string.IsNullOrWhiteSpace(userTask))
        {
            throw new ArgumentException("User task is required.", nameof(userTask));
        }

        ArgumentNullException.ThrowIfNull(includedBlocks);

        var builder = new StringBuilder();
        builder.AppendLine("System Instructions:");
        builder.AppendLine(systemInstructions.Trim());
        builder.AppendLine();
        builder.AppendLine("User Task:");
        builder.AppendLine(userTask.Trim());
        builder.AppendLine();
        builder.AppendLine("Context Blocks:");

        foreach (var packed in includedBlocks)
        {
            var block = packed.Block;
            builder.AppendLine($"### Block {block.BlockId}");
            builder.AppendLine($"Source: {block.Source}");
            builder.AppendLine($"Priority: {block.Priority}");
            builder.AppendLine($"ObservedAtUtc: {block.ObservedAtUtc:O}");
            builder.AppendLine($"Required: {block.IsRequired}");
            builder.AppendLine($"EstimatedTokens: {packed.TokenCount}");
            builder.AppendLine("Content:");
            builder.AppendLine(block.Content);
            builder.AppendLine();
        }

        return builder.ToString().TrimEnd();
    }
}
