namespace DeterministicContextBudgeting.Budgeting;

public interface ITokenEstimator
{
    int EstimateTokens(string text);
}
