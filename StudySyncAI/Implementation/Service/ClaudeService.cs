using System.Text.Json;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

// Calls Anthropic's Claude Messages API.
// Selected when "AI:Provider" is "Claude" (see Program.cs).
// Docs: https://platform.claude.com/docs/en/api/messages/create
public class ClaudeService : IAIService
{
    private const string Endpoint = "https://api.anthropic.com/v1/messages";
    private const string ApiVersion = "2026-10-21";

    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;
    private readonly string _model;
    private readonly int _maxTokens;

    public ClaudeService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _apiKey = config["Claude:ApiKey"];
        _model = config["Claude:Model"] ?? "claude-sonnet-5-5";

        // Big enough for a 50-question quiz in JSON
        _maxTokens = int.TryParse(config["Claude:MaxTokens"], out var max) ? max : 8000;
    }

    public async Task<string> GetResponse(string prompt)
    {
        if (string.IsNullOrEmpty(_apiKey))
            throw new Exception("Claude API key is missing. Set it with: dotnet user-secrets set \"Claude:ApiKey\" \"...\"");

        var requestBody = new
        {
            model = _model,
            max_tokens = _maxTokens,
            messages = new[]
            {
                new { role = "user", content = prompt }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
        {
            Content = JsonContent.Create(requestBody)
        };
        request.Headers.Add("x-api-key", _apiKey);
        request.Headers.Add("anthropic-version", ApiVersion);

        var response = await _httpClient.SendAsync(request);
        var responseText = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception($"Claude error ({(int)response.StatusCode}): {ReadErrorMessage(responseText)}");

        var json = JsonSerializer.Deserialize<JsonElement>(responseText);

        // The reply is a list of content blocks; join the text ones
        var text = string.Concat(json.GetProperty("content")
            .EnumerateArray()
            .Where(block => block.GetProperty("type").GetString() == "text")
            .Select(block => block.GetProperty("text").GetString()));

        if (json.TryGetProperty("stop_reason", out var stop) && stop.GetString() == "max_tokens")
            throw new Exception($"Claude's reply was cut off at {_maxTokens} tokens. Increase Claude:MaxTokens.");

        return string.IsNullOrWhiteSpace(text)
            ? throw new Exception("Claude returned empty text")
            : text;
    }

    // Pulls the human-readable message out of an error response, e.g.
    // {"type":"error","error":{"type":"invalid_request_error","message":"Your credit balance is too low..."}}
    private static string ReadErrorMessage(string responseText)
    {
        try
        {
            var json = JsonSerializer.Deserialize<JsonElement>(responseText);
            if (json.TryGetProperty("error", out var error) && error.TryGetProperty("message", out var message))
                return message.GetString() ?? responseText;
        }
        catch (JsonException)
        {
            // Not JSON; fall through
        }
        return responseText;
    }
}
