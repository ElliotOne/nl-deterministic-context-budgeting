using DeterministicContextBudgeting.App;
using DeterministicContextBudgeting.Budgeting;
using DeterministicContextBudgeting.Domain;
using DeterministicContextBudgeting.Prompting;
using Microsoft.Extensions.Configuration;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables(prefix: "DCB_")
    .Build();

var config = AppConfig.Load(configuration);
config.Validate();

var scenario = EcommerceSupportScenario.Create();
var budgetRequest = new PromptBudgetRequest(
    config.ModelContextWindowTokens,
    config.ReservedOutputTokens,
    config.FixedPromptTokens,
    scenario.ContextBlocks);

var budgeter = new ContextBudgeter(new HeuristicTokenEstimator());
var result = budgeter.Pack(budgetRequest);

PrintSummary(result, config, scenario.ScenarioName);

if (!result.CanProceed)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine("Budgeting failed: one or more required business context blocks do not fit.");
    Console.Error.WriteLine("Increase App:ModelContextWindowTokens, reduce App:ReservedOutputTokens, or shorten required blocks.");
    return;
}

var prompt = PromptComposer.Compose(
    systemInstructions: scenario.SystemInstructions,
    userTask: scenario.UserTask,
    includedBlocks: result.IncludedBlocks);

Console.WriteLine();
Console.WriteLine("Prompt Preview (first 1200 chars)");
Console.WriteLine("--------------------------------");
Console.WriteLine(prompt.Length <= 1200 ? prompt : $"{prompt[..1200]}...");

if (!config.EnableModelCall)
{
    Console.WriteLine();
    Console.WriteLine("Model invocation disabled (`App:EnableModelCall=false`).");
    Console.WriteLine("Set `App:EnableModelCall` in appsettings.json or `DCB_App__EnableModelCall=true`.");
    return;
}

var kernel = Kernel.CreateBuilder()
    .AddOpenAIChatCompletion(
        modelId: config.ModelId,
        apiKey: config.ApiKey,
        endpoint: new Uri(config.BaseUrl))
    .Build();

var settings = new OpenAIPromptExecutionSettings
{
    Temperature = config.Temperature
};

try
{
    var response = await kernel.InvokePromptAsync(prompt, new KernelArguments(settings));
    var cleanedResponse = StripThinkBlocks(response.ToString());
    Console.WriteLine();
    Console.WriteLine("Model Response");
    Console.WriteLine("--------------");
    Console.WriteLine(cleanedResponse);
}
catch (Exception ex)
{
    Console.Error.WriteLine();
    Console.Error.WriteLine($"Model invocation failed: {ex.Message}");
    Console.Error.WriteLine("Check that your local model host is running and the selected model is loaded.");
    Console.Error.WriteLine($"Current endpoint: {config.BaseUrl}");
    Console.Error.WriteLine($"Current model: {config.ModelId}");
}

static void PrintSummary(
    ContextBudgetingResult result,
    AppConfig config,
    string scenarioName)
{
    Console.WriteLine("Deterministic Context Budgeting");
    Console.WriteLine($"Scenario: {scenarioName}");
    Console.WriteLine($"Provider: {config.Provider}");
    Console.WriteLine($"Model: {config.ModelId}");
    Console.WriteLine($"Endpoint: {config.BaseUrl}");
    Console.WriteLine($"EnableModelCall: {config.EnableModelCall}");
    Console.WriteLine();

    Console.WriteLine("Budget");
    Console.WriteLine($"- Model Context Window: {config.ModelContextWindowTokens}");
    Console.WriteLine($"- Reserved Output Tokens: {config.ReservedOutputTokens}");
    Console.WriteLine($"- Fixed Prompt Tokens: {config.FixedPromptTokens}");
    Console.WriteLine($"- Available Context Tokens: {result.AvailableContextTokens}");
    Console.WriteLine($"- Used Context Tokens: {result.UsedContextTokens}");
    Console.WriteLine($"- Remaining Context Tokens: {result.RemainingContextTokens}");
    Console.WriteLine();

    Console.WriteLine("Included Blocks");
    foreach (var packed in result.IncludedBlocks)
    {
        Console.WriteLine(
            $"- {packed.Block.BlockId} | tokens={packed.TokenCount} | priority={packed.Block.Priority} | required={packed.Block.IsRequired}");
    }

    Console.WriteLine();
    Console.WriteLine("Excluded Blocks");
    if (result.ExcludedBlocks.Count == 0)
    {
        Console.WriteLine("- none");
        return;
    }

    foreach (var excluded in result.ExcludedBlocks)
    {
        Console.WriteLine(
            $"- {excluded.Block.BlockId} | tokens={excluded.TokenCount} | reason={excluded.Reason}");
    }
}

static string StripThinkBlocks(string response)
{
    if (string.IsNullOrWhiteSpace(response))
    {
        return string.Empty;
    }

    const string openTag = "<think>";
    const string closeTag = "</think>";
    var cleaned = response;

    while (true)
    {
        var openIndex = cleaned.IndexOf(openTag, StringComparison.OrdinalIgnoreCase);
        if (openIndex < 0)
        {
            break;
        }

        var closeIndex = cleaned.IndexOf(closeTag, openIndex + openTag.Length, StringComparison.OrdinalIgnoreCase);
        if (closeIndex < 0)
        {
            cleaned = cleaned.Remove(openIndex).Trim();
            break;
        }

        var removeLength = (closeIndex + closeTag.Length) - openIndex;
        cleaned = cleaned.Remove(openIndex, removeLength).Trim();
    }

    return string.IsNullOrWhiteSpace(cleaned) ? response.Trim() : cleaned;
}
