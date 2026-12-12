using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace BankFlow.Infrastructure.Ai;

/// <summary>Turns text into vectors whose closeness reflects similar meaning.</summary>
public interface IEmbeddingModel
{
    /// <returns>One vector per text, or null when the model is disabled or unreachable.</returns>
    Task<IReadOnlyList<float[]>?> EmbedAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default);
}

/// <summary>
/// Gets vectors from a local Ollama server. After a failure it waits a minute before trying again, so a
/// missing model does not slow down every question.
/// </summary>
public sealed class OllamaEmbeddingModel(
    IHttpClientFactory httpClients, OllamaOptions options, TimeProvider clock, ILogger<OllamaEmbeddingModel> logger)
    : IEmbeddingModel
{
    public const string HttpClientName = "ollama-embeddings";

    private sealed record EmbedResponse(float[][]? Embeddings);

    private DateTimeOffset _retryAfter = DateTimeOffset.MinValue;

    public async Task<IReadOnlyList<float[]>?> EmbedAsync(
        IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        if (!options.Enabled || clock.GetUtcNow() < _retryAfter) return null;

        try
        {
            using var response = await httpClients.CreateClient(HttpClientName).PostAsJsonAsync(
                "/api/embed", new { model = options.EmbeddingModel, input = texts }, cancellationToken);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<EmbedResponse>(cancellationToken);
            if (body?.Embeddings is { } vectors && vectors.Length == texts.Count) return vectors;
        }
        catch (Exception ex) when (
            ex is HttpRequestException or JsonException
            || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogWarning(ex, "Embedding model {Model} was unavailable; searching help articles by keyword", options.EmbeddingModel);
        }

        _retryAfter = clock.GetUtcNow().AddMinutes(1);
        return null;
    }
}
