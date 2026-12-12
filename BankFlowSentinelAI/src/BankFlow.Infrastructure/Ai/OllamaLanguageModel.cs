using System.Net.Http.Json;
using System.Text.Json;
using BankFlow.Application.Abstractions.Ai;
using Microsoft.Extensions.Logging;

namespace BankFlow.Infrastructure.Ai;

public sealed class OllamaOptions
{
    public bool Enabled { get; set; } = true;
    public string BaseUrl { get; set; } = "http://localhost:11434";
    public string Model { get; set; } = "llama3.2";
    public string EmbeddingModel { get; set; } = "all-minilm";
    public int TimeoutSeconds { get; set; } = 60;
}

/// <summary>
/// Talks to a local Ollama server. Every failure becomes null, because the bank must keep working
/// when the model does not.
/// </summary>
public sealed class OllamaLanguageModel(HttpClient http, OllamaOptions options, ILogger<OllamaLanguageModel> logger)
    : ILanguageModel
{
    private sealed record ChatMessage(string Role, string Content);
    private sealed record ChatResponse(ChatMessage? Message);

    public async Task<LanguageModelReply?> CompleteJsonAsync(
        string systemPrompt, string userPrompt, string jsonSchema, CancellationToken cancellationToken = default)
    {
        if (!options.Enabled) return null;

        try
        {
            var request = new
            {
                model = options.Model,
                stream = false,
                format = JsonSerializer.Deserialize<JsonElement>(jsonSchema),
                // Ollama may otherwise reserve the model's full context, which is over 14 GB for llama3.2.
                options = new { temperature = 0, num_predict = 300, num_ctx = 4096 },
                messages = new[]
                {
                    new ChatMessage("system", systemPrompt),
                    new ChatMessage("user", userPrompt)
                }
            };

            using var response = await http.PostAsJsonAsync("/api/chat", request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
            return body?.Message?.Content is { Length: > 0 } text ? new LanguageModelReply(text, options.Model) : null;
        }
        catch (Exception ex) when (
            ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning(ex, "Ollama model {Model} was unavailable; using the built-in summary instead", options.Model);
            return null;
        }
    }
}
