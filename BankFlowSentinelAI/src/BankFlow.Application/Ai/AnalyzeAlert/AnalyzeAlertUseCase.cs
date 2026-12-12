using System.Diagnostics;
using BankFlow.Application.Abstractions;
using BankFlow.Application.Abstractions.Ai;
using BankFlow.Application.Abstractions.Audit;
using BankFlow.Application.Abstractions.Fraud;
using BankFlow.Application.Abstractions.Identity;
using BankFlow.Application.Common;
using BankFlow.Application.Fraud;
using BankFlow.Application.Observability;
using BankFlow.Domain.Ai;
using BankFlow.Domain.Fraud;

namespace BankFlow.Application.Ai.AnalyzeAlert;

public sealed record AnalyzeAlertRequest(Guid AlertId);

/// <summary>
/// Asks the language model to explain an alert to the analyst. The result is stored as advice only:
/// this use case never resolves the alert or touches a balance. Without a usable reply, it falls back
/// to text built from the fraud signals.
/// </summary>
public sealed class AnalyzeAlertUseCase(
    IFraudAlertRepository alerts,
    ILanguageModel model,
    ICurrentUser currentUser,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    BankFlowTelemetry telemetry,
    TimeProvider clock) : IUseCase<AnalyzeAlertRequest, AlertAnalysisDto>
{
    public async Task<AlertAnalysisDto> ExecuteAsync(AnalyzeAlertRequest request, CancellationToken cancellationToken = default)
    {
        currentUser.RequireAnalyst();

        var found = await alerts.GetCaseAsync(new FraudAlertId(request.AlertId), cancellationToken)
            ?? throw new NotFoundException($"Alert '{request.AlertId}' was not found.");
        if (found.Alert.Status != FraudAlertStatus.Open)
            throw new FraudAlertAlreadyResolvedException();

        var started = Stopwatch.GetTimestamp();
        var now = clock.GetUtcNow().UtcDateTime;
        var facts = AlertPrompt.BuildUserPrompt(found, now);
        var reply = await model.CompleteJsonAsync(
            AlertPrompt.System, facts, AlertPrompt.ReplySchema, cancellationToken);

        var parsed = reply is null ? null : AlertPrompt.ParseReply(reply.Text, facts);
        var usedModel = parsed is null ? null : reply!.Model;
        var (summary, suggestion) = parsed ?? AlertPrompt.Fallback(found.Alert);

        var analysis = found.Analysis;
        if (analysis is null)
        {
            analysis = new AlertAnalysis(found.Alert.Id, summary, suggestion, usedModel, now);
            await alerts.AddAnalysisAsync(analysis, cancellationToken);
        }
        else
        {
            analysis.Replace(summary, suggestion, usedModel, now);
        }

        audit.Record("alert.analyzed", "FraudAlert", found.Alert.Id.ToString(),
            $"Suggested {suggestion} using {usedModel ?? "built-in rules"}");
        await unitOfWork.SaveChangesAsync(cancellationToken);
        telemetry.AiAnswered("alert-analysis", usedModel is not null, Stopwatch.GetElapsedTime(started));

        return AlertAnalysisDto.FromDomain(analysis);
    }
}
