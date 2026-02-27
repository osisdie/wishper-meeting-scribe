using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MeetingScribe.Core.Configuration;

namespace MeetingScribe.Core.Services.Ai;

public sealed class OpenRouterAiService
{
    private readonly ILogger<OpenRouterAiService> _logger;
    private readonly OpenRouterOptions _options;
    private readonly HttpClient _httpClient;

    public OpenRouterAiService(
        ILogger<OpenRouterAiService> logger,
        IOptions<OpenRouterOptions> options,
        HttpClient httpClient)
    {
        _logger = logger;
        _options = options.Value;
        _httpClient = httpClient;
    }

    public bool IsConfigured => !string.IsNullOrEmpty(_options.ApiKey);

    public async Task<string> TranslateAsync(
        string transcript, string targetLanguage, CancellationToken ct = default)
    {
        var prompt = $"""
            Translate the following meeting transcript to {targetLanguage}.
            Keep the timestamps and speaker labels intact.
            Only output the translated text, no explanations.

            {transcript}
            """;
        return await SendChatAsync(prompt, ct);
    }

    public async Task<string> SummarizeAsync(string transcript, CancellationToken ct = default)
    {
        var prompt = $"""
            Summarize the following meeting transcript concisely.
            Include:
            - Key discussion points
            - Decisions made
            - Important details mentioned

            Format as bullet points.

            {transcript}
            """;
        return await SendChatAsync(prompt, ct);
    }

    public async Task<string> ExtractActionItemsAsync(string transcript, CancellationToken ct = default)
    {
        var prompt = $"""
            Extract all action items from the following meeting transcript.
            For each action item, include:
            - What needs to be done
            - Who is responsible (if mentioned)
            - Deadline (if mentioned)

            Format as a numbered list.

            {transcript}
            """;
        return await SendChatAsync(prompt, ct);
    }

    public async IAsyncEnumerable<string> StreamChatAsync(
        string prompt,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct = default)
    {
        var request = BuildRequest(prompt, stream: true);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/chat/completions");
        httpRequest.Headers.Add("Authorization", $"Bearer {_options.ApiKey}");
        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(httpRequest,
            HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = await reader.ReadLineAsync(ct)) is not null && !ct.IsCancellationRequested)
        {
            if (!line.StartsWith("data: ")) continue;

            var data = line["data: ".Length..];
            if (data == "[DONE]") break;

            var chunk = JsonSerializer.Deserialize<ChatCompletionChunk>(data);
            var content = chunk?.Choices?.FirstOrDefault()?.Delta?.Content;
            if (!string.IsNullOrEmpty(content))
                yield return content;
        }
    }

    private async Task<string> SendChatAsync(string prompt, CancellationToken ct)
    {
        var request = BuildRequest(prompt, stream: false);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl}/chat/completions");
        httpRequest.Headers.Add("Authorization", $"Bearer {_options.ApiKey}");
        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(httpRequest, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<ChatCompletionResponse>(ct);
        return result?.Choices?.FirstOrDefault()?.Message?.Content ?? string.Empty;
    }

    private object BuildRequest(string prompt, bool stream) => new
    {
        model = _options.Model,
        messages = new[]
        {
            new { role = "user", content = prompt }
        },
        max_tokens = _options.MaxTokens,
        temperature = _options.Temperature,
        stream
    };

    // JSON DTOs for OpenRouter response
    private sealed class ChatCompletionResponse
    {
        [JsonPropertyName("choices")]
        public List<Choice>? Choices { get; set; }
    }

    private sealed class ChatCompletionChunk
    {
        [JsonPropertyName("choices")]
        public List<StreamChoice>? Choices { get; set; }
    }

    private sealed class Choice
    {
        [JsonPropertyName("message")]
        public MessageContent? Message { get; set; }
    }

    private sealed class StreamChoice
    {
        [JsonPropertyName("delta")]
        public MessageContent? Delta { get; set; }
    }

    private sealed class MessageContent
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
}
