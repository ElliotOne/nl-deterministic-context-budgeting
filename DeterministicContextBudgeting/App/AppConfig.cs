using System.Globalization;
using Microsoft.Extensions.Configuration;

namespace DeterministicContextBudgeting.App;

public sealed class AppConfig
{
    public int ModelContextWindowTokens { get; init; } = 850;
    public int ReservedOutputTokens { get; init; } = 300;
    public int FixedPromptTokens { get; init; } = 220;

    public string Provider { get; init; } = "lmstudio";
    public string BaseUrl { get; init; } = "http://localhost:1234/v1";
    public string ApiKey { get; init; } = "not-needed";
    public string ModelId { get; init; } = "deepseek/deepseek-r1-0528-qwen3-8b";
    public float Temperature { get; init; } = 0.0f;
    public bool EnableModelCall { get; init; } = true;

    public static AppConfig Load(IConfiguration configuration)
    {
        var section = configuration.GetSection("App");

        return new AppConfig
        {
            ModelContextWindowTokens = ParseInt(section["ModelContextWindowTokens"], 850),
            ReservedOutputTokens = ParseInt(section["ReservedOutputTokens"], 300),
            FixedPromptTokens = ParseInt(section["FixedPromptTokens"], 220),
            Provider = section["Provider"] ?? "lmstudio",
            BaseUrl = section["BaseUrl"] ?? "http://localhost:1234/v1",
            ApiKey = section["ApiKey"] ?? "not-needed",
            ModelId = section["ModelId"] ?? "deepseek/deepseek-r1-0528-qwen3-8b",
            Temperature = ParseFloat(section["Temperature"], 0.0f),
            EnableModelCall = ParseBool(section["EnableModelCall"], true)
        };
    }

    public void Validate()
    {
        if (ModelContextWindowTokens <= 0)
        {
            throw new InvalidOperationException("App:ModelContextWindowTokens must be greater than zero.");
        }

        if (ReservedOutputTokens < 0)
        {
            throw new InvalidOperationException("App:ReservedOutputTokens must be zero or greater.");
        }

        if (FixedPromptTokens < 0)
        {
            throw new InvalidOperationException("App:FixedPromptTokens must be zero or greater.");
        }

        if (ModelContextWindowTokens - ReservedOutputTokens - FixedPromptTokens <= 0)
        {
            throw new InvalidOperationException(
                "Invalid token budget. App:ModelContextWindowTokens must be greater than App:ReservedOutputTokens + App:FixedPromptTokens.");
        }

        if (string.IsNullOrWhiteSpace(Provider))
        {
            throw new InvalidOperationException("App:Provider is required.");
        }

        if (Temperature is < 0.0f or > 2.0f)
        {
            throw new InvalidOperationException("App:Temperature must be in range 0.0..2.0.");
        }

        if (!EnableModelCall)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(BaseUrl) || !Uri.TryCreate(BaseUrl, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException("App:BaseUrl must be a valid absolute URI when model call is enabled.");
        }

        if (string.IsNullOrWhiteSpace(ModelId))
        {
            throw new InvalidOperationException("App:ModelId is required when model call is enabled.");
        }

        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            throw new InvalidOperationException("App:ApiKey is required when model call is enabled.");
        }
    }

    private static int ParseInt(string? value, int fallback) =>
        int.TryParse(value, out var parsed) ? parsed : fallback;

    private static float ParseFloat(string? value, float fallback) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback;

    private static bool ParseBool(string? value, bool fallback) =>
        bool.TryParse(value, out var parsed) ? parsed : fallback;
}
