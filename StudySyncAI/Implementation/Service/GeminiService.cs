using System.Text.Json;
using StudySyncAI.Interfaces.Services;

namespace StudySyncAI.Implementation.Service;

public class GeminiService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public GeminiService(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _apiKey = config["Gemini:ApiKey"];
    }

    public async Task<string> GetResponse(string prompt)
    {
        if (string.IsNullOrEmpty(_apiKey))
            throw new Exception("Gemini API key is missing");

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            }
        };

        // Key goes in a header, not the URL, so it doesn't end up in logs or error messages
        const string url = "https://generativelanguage.googleapis.com/v1/models/gemini-2.5-flash:generateContent";

        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = JsonContent.Create(requestBody)
        };
        request.Headers.Add("x-goog-api-key", _apiKey);

        var response = await _httpClient.SendAsync(request);

        var responseText = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Gemini error: {responseText}");
        }
        
        var json = JsonSerializer.Deserialize<JsonElement>(responseText);
        var text = json
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return text ?? throw new Exception("Gemini returned empty text");
    }
}
