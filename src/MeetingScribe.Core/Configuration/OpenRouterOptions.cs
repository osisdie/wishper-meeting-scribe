namespace MeetingScribe.Core.Configuration;

public sealed class OpenRouterOptions
{
    public const string Section = "OpenRouter";

    public string ApiKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1";

    public string Model { get; set; } = "anthropic/claude-sonnet-4-20250514";

    public int MaxTokens { get; set; } = 4096;

    public double Temperature { get; set; } = 0.3;
}
