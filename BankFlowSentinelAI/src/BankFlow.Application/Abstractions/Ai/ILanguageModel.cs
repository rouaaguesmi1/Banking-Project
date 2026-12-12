namespace BankFlow.Application.Abstractions.Ai;

public sealed record LanguageModelReply(string Text, string Model);

/// <summary>
/// A text-in, text-out model. It receives no repositories, tools, or identifiers it could act on,
/// and its replies are untrusted input.
/// </summary>
public interface ILanguageModel
{
    /// <returns>The raw reply, or null when the model is disabled, unreachable, or too slow.</returns>
    Task<LanguageModelReply?> CompleteJsonAsync(
        string systemPrompt, string userPrompt, string jsonSchema, CancellationToken cancellationToken = default);
}
