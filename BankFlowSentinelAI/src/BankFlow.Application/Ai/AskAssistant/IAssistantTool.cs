using BankFlow.Application.Abstractions.Ai;

namespace BankFlow.Application.Ai.AskAssistant;

/// <param name="Lines">Shown to the customer exactly as written here. They are never sent to the model.</param>
/// <param name="Passages">Public help text, which the model may reword.</param>
public sealed record ToolResult(IReadOnlyList<string> Lines, IReadOnlyList<HelpPassage> Passages);

/// <summary>
/// Something the assistant may look up. The model can only name a tool. It supplies no arguments, so it
/// cannot ask for another customer's data: each tool calls a use case that reads the signed-in customer
/// from the verified token. Every tool is read-only, and none may be added that changes state.
/// </summary>
public interface IAssistantTool
{
    string Name { get; }

    /// <summary>Tells the model when to choose this tool.</summary>
    string Description { get; }

    /// <summary>The heading shown above the result.</summary>
    string Label { get; }

    /// <summary>Word beginnings that point to this tool. See <see cref="AssistantPrompt.ChooseTools"/>.</summary>
    IReadOnlyList<string> Keywords { get; }

    Task<ToolResult> RunAsync(string question, CancellationToken cancellationToken);
}
