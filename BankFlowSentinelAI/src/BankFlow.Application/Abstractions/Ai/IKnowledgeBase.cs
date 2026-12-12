namespace BankFlow.Application.Abstractions.Ai;

public sealed record HelpPassage(string Article, string Section, string Text);

/// <summary>Searches the bank's published help articles. It holds no customer data.</summary>
public interface IKnowledgeBase
{
    /// <returns>The best matches first, or an empty list when nothing is relevant.</returns>
    Task<IReadOnlyList<HelpPassage>> SearchAsync(string question, int limit, CancellationToken cancellationToken = default);
}
