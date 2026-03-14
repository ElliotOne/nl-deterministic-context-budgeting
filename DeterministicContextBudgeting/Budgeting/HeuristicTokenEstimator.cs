namespace DeterministicContextBudgeting.Budgeting;

public sealed class HeuristicTokenEstimator : ITokenEstimator
{
    public int EstimateTokens(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        var normalized = text.Trim();
        var characterEstimate = (int)Math.Ceiling(normalized.Length / 4.0d);
        var wordEstimate = (int)Math.Ceiling(CountWords(normalized) * 1.2d);
        var newlinePenalty = CountNewlines(normalized);

        return Math.Max(1, Math.Max(characterEstimate, wordEstimate) + newlinePenalty);
    }

    private static int CountWords(string text)
    {
        var words = 0;
        var insideWord = false;

        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                insideWord = false;
                continue;
            }

            if (insideWord)
            {
                continue;
            }

            words++;
            insideWord = true;
        }

        return words;
    }

    private static int CountNewlines(string text)
    {
        var count = 0;
        foreach (var ch in text)
        {
            if (ch == '\n')
            {
                count++;
            }
        }

        return count;
    }
}
