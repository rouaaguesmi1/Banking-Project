using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Ai;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Application.Observability;
using FluentValidation;

namespace BankFlow.Application.Ai.AskAssistant;

public sealed record AskAssistantRequest(string Question);

/// <summary>Facts read from the customer's own records, worded by this application and never by the model.</summary>
public sealed record AssistantRecords(string Label, IReadOnlyList<string> Lines);

/// <param name="Answer">Null when the records answer the question by themselves.</param>
/// <param name="Model">The model that worded <paramref name="Answer"/>, or null when this application did.</param>
/// <param name="Articles">The help articles behind the answer.</param>
public sealed record AssistantAnswerDto(
    string? Answer, string? Model, IReadOnlyList<AssistantRecords> Records, IReadOnlyList<HelpPassage> Articles);

public sealed class AskAssistantRequestValidator : AbstractValidator<AskAssistantRequest>
{
    public AskAssistantRequestValidator()
    {
        RuleFor(x => x.Question)
            .Must(q => !string.IsNullOrWhiteSpace(q)).WithMessage("Type a question.")
            .MaximumLength(300).WithMessage("Keep your question under 300 characters.");
    }
}

/// <summary>
/// Answers a customer's question. The model has two jobs: naming the lookups the question needs, and
/// wording an answer from public help articles. Everything about the customer's money is read and
/// written by this application, so the model never receives account data and can never misquote it.
/// </summary>
public sealed class AskAssistantUseCase(
    IEnumerable<IAssistantTool> availableTools,
    ILanguageModel model,
    ICurrentUser currentUser,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    BankFlowTelemetry telemetry,
    IValidator<AskAssistantRequest> validator) : IUseCase<AskAssistantRequest, AssistantAnswerDto>
{
    private static readonly JsonSerializerOptions PromptFormat = new()
    {
        // Keeps apostrophes readable. The result goes into a prompt, never into HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public async Task<AssistantAnswerDto> ExecuteAsync(
        AskAssistantRequest request, CancellationToken cancellationToken = default)
    {
        var customerId = currentUser.RequireCustomer();
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var started = Stopwatch.GetTimestamp();
        var question = request.Question.Trim();
        var tools = await ChooseToolsAsync(question, cancellationToken);

        // One at a time: the tools share a database connection that cannot run queries in parallel.
        var results = new List<(IAssistantTool Tool, ToolResult Result)>();
        foreach (var tool in tools)
        {
            using var activity = BankFlowTelemetry.Activities.StartActivity($"assistant.tool {tool.Name}");
            results.Add((tool, await tool.RunAsync(question, cancellationToken)));
        }

        var records = results.Where(r => r.Result.Lines.Count > 0)
            .Select(r => new AssistantRecords(r.Tool.Label, r.Result.Lines)).ToList();
        var articles = results.SelectMany(r => r.Result.Passages).ToList();

        var (answer, usedModel) = articles.Count > 0
            ? await AnswerFromArticlesAsync(question, articles, cancellationToken)
            : (records.Count > 0 ? null : AssistantPrompt.OutOfScope, null);

        // The question itself is not stored: customers may type anything into it.
        audit.Record("assistant.asked", "Customer", customerId.ToString(),
            $"Looked up {string.Join(", ", tools.Select(t => t.Name))}; answered by {usedModel ?? "built-in rules"}");
        await unitOfWork.SaveChangesAsync(cancellationToken);
        telemetry.AiAnswered("assistant", usedModel is not null, Stopwatch.GetElapsedTime(started));

        return new AssistantAnswerDto(answer, usedModel, records, articles);
    }

    private async Task<(string? Answer, string? Model)> AnswerFromArticlesAsync(
        string question, IReadOnlyList<HelpPassage> articles, CancellationToken cancellationToken)
    {
        // A double quote copied into the model's JSON reply would end its answer early.
        var text = string.Join("\n\n", articles.Select(a => $"{a.Section}\n{a.Text}")).Replace('"', '\'');
        var reply = await model.CompleteJsonAsync(
            AssistantPrompt.AnswerSystem,
            $"Articles:\n{text}\n\n{JsonSerializer.Serialize(new { question }, PromptFormat)}",
            AssistantPrompt.AnswerSchema, cancellationToken);

        return AssistantPrompt.ParseAnswer(reply?.Text, text) is { } answer
            ? (answer, reply!.Model)
            : (articles[0].Text, null);
    }

    private async Task<IReadOnlyList<IAssistantTool>> ChooseToolsAsync(string question, CancellationToken cancellationToken)
    {
        var tools = availableTools.OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
        var reply = await model.CompleteJsonAsync(
            AssistantPrompt.ChooseSystem(tools),
            JsonSerializer.Serialize(new { question }, PromptFormat),
            AssistantPrompt.ChooseSchema(tools), cancellationToken);

        return AssistantPrompt.ChooseTools(reply?.Text, question, tools);
    }
}
