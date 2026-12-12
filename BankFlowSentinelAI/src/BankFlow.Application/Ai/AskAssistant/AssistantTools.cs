using System.Globalization;
using BankFlow.Application.Abstractions.Accounts;
using BankFlow.Application.Abstractions.Ai;
using BankFlow.Application.Accounts.ListAccounts;
using BankFlow.Application.Accounts.ListTransactions;
using BankFlow.Application.Insights.GetCashFlow;
using BankFlow.Application.Payments.ListPayments;

namespace BankFlow.Application.Ai.AskAssistant;

internal static class Wording
{
    public static string Money(decimal amount, string currency) =>
        string.Create(CultureInfo.InvariantCulture, $"{amount:N2} {currency}");

    public static string Date(DateTime value) => value.ToString("MMMM d, yyyy", CultureInfo.InvariantCulture);

    public static string MonthName(int month) => CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);

    /// <summary>Enough for customers to recognise their account at a glance.</summary>
    public static string Ending(string accountNumber) => $"ending {accountNumber[^3..]}";

    /// <summary>
    /// Keeps only the records whose text shares a word with the question, or all of them if none do, so
    /// "How much was my rent?" lists rent.
    /// </summary>
    public static IReadOnlyList<T> Narrow<T>(IReadOnlyList<T> records, string question, Func<T, string> text)
    {
        // Comparing word beginnings lets "grocery" find "Groceries". "Month" is left out because it
        // names a period, and would otherwise match "Monthly saving".
        var stems = question.Split([' ', ',', '.', '?', '!', '"'], StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 4 && !w.StartsWith("month", StringComparison.OrdinalIgnoreCase)).Select(w => w[..Math.Min(5, w.Length)]).ToList();
        var matches = records.Where(r =>
            stems.Any(s => $" {text(r)}".Contains(" " + s, StringComparison.OrdinalIgnoreCase))).ToList();
        return matches.Count > 0 ? matches : records;
    }
}

public sealed class AccountsTool(ListAccountsUseCase listAccounts) : IAssistantTool
{
    public string Name => "get_accounts";
    public string Description => "Current balance, type and status of each of the customer's accounts.";
    public string Label => "Your accounts";
    public IReadOnlyList<string> Keywords => ["balance", "account", "do i have", "money left", "frozen", "afford"];

    public async Task<ToolResult> RunAsync(string question, CancellationToken cancellationToken)
    {
        var accounts = await listAccounts.ExecuteAsync(new ListAccountsRequest(), cancellationToken);
        if (accounts.Count == 0) return new ToolResult(["You have no accounts yet."], []);

        var totals = accounts.GroupBy(a => a.Currency).Where(g => g.Count() > 1)
            .Select(g => $"Total in {g.Key}: {Wording.Money(g.Sum(a => a.Balance), g.Key)}");
        return new ToolResult(
            [
                .. accounts.Select(a =>
                    $"{a.Type} {Wording.Ending(a.AccountNumber)}: {Wording.Money(a.Balance, a.Currency)}"
                    + (a.FrozenByBank ? ", frozen by the bank" : a.Status == "Active" ? "" : $", {a.Status.ToLowerInvariant()}")),
                .. totals
            ], []);
    }
}

public sealed class RecentTransactionsTool(ListTransactionsUseCase listTransactions) : IAssistantTool
{
    public string Name => "get_recent_transactions";
    public string Description => "The latest money in and out, with date, description and amount. For a specific transaction, recent spending, or why a balance changed.";
    public string Label => "Your latest transactions";
    public IReadOnlyList<string> Keywords =>
        ["transaction", "recent", "my last", "the last", "latest", "bought", "purchase", "drop", "lower", "down", "less", "chang", "twice",
         "receiv", "arriv", "how much was", "how much is", "salary", "rent", "grocer"];

    public async Task<ToolResult> RunAsync(string question, CancellationToken cancellationToken)
    {
        var page = await listTransactions.ExecuteAsync(new ListTransactionsRequest(null, 1, 100), cancellationToken);
        if (page.Items.Count == 0) return new ToolResult(["You have no transactions yet."], []);

        return new ToolResult(
            [
                .. Wording.Narrow(page.Items, question, t => t.Description).Take(6).Select(t =>
                    $"{Wording.Date(t.OccurredAtUtc)}: {t.Description}, {Wording.Money(t.Amount, t.Currency)} "
                    + $"{(t.Direction == "Debit" ? "out of" : "into")} the account {Wording.Ending(t.AccountNumber)}")
            ], []);
    }
}

public sealed class PaymentsTool(ListPaymentsUseCase listPayments) : IAssistantTool
{
    public string Name => "get_payments";
    public string Description => "Payments the customer sent and their status. For a payment that is held, under review, pending, stuck, rejected or failed.";
    public string Label => "Your payments";
    public IReadOnlyList<string> Keywords => ["payment", "held", "hold", "review", "pending", "stuck", "reject", "fail", "declin"];

    public async Task<ToolResult> RunAsync(string question, CancellationToken cancellationToken)
    {
        var page = await listPayments.ExecuteAsync(new ListPaymentsRequest(null, 1, 100), cancellationToken);
        if (page.Items.Count == 0) return new ToolResult(["You have not sent any payments yet."], []);

        return new ToolResult(
            [
                .. Wording.Narrow(page.Items, question, p => p.Reference).Take(5).Select(p =>
                    $"{Wording.Date(p.CreatedAtUtc)}: {p.Reference}, {Wording.Money(p.Amount, p.Currency)}, " + p.Status switch
                    {
                        "UnderReview" => "under review by bank staff. No money has left your account.",
                        "Rejected" => "declined by bank staff. No money left your account.",
                        "Failed" => $"could not be sent. No money left your account. {p.StatusReason}",
                        _ => "completed."
                    })
            ], []);
    }
}

public sealed class MonthlyTotalsTool(GetCashFlowUseCase getCashFlow, TimeProvider clock) : IAssistantTool
{
    public string Name => "get_monthly_totals";
    public string Description => "Total money in and money out for each of the last six months. For a named month, trends, or comparing months.";
    public string Label => "Your monthly totals, without transfers between your accounts";
    public IReadOnlyList<string> Keywords =>
        ["month", "spen", "earn", "trend", "average", "compare", "january", "february", "march", "april", "june", "july",
         "august", "september", "october", "november", "december"];

    public async Task<ToolResult> RunAsync(string question, CancellationToken cancellationToken)
    {
        var months = await getCashFlow.ExecuteAsync(new GetCashFlowRequest(6), cancellationToken);
        var active = months.Where(m => m.MoneyIn > 0 || m.MoneyOut > 0)
            .OrderByDescending(m => (m.Year, m.Month)).ThenBy(m => m.Currency).ToList();
        if (active.Count == 0) return new ToolResult(["No money has come in or gone out in the last six months."], []);

        bool Mentions(string words) => question.Contains(words, StringComparison.OrdinalIgnoreCase);
        var thisMonth = clock.GetUtcNow().Month;
        var lastMonth = clock.GetUtcNow().AddMonths(-1).Month;
        var named = active.Where(m => Mentions(Wording.MonthName(m.Month))
            || (m.Month == thisMonth && Mentions("this month")) || (m.Month == lastMonth && Mentions("last month"))).ToList();
        if (named.Count > 0) return new ToolResult([.. named.Select(Describe)], []);

        var most = active.Where(m => m.MoneyOut > 0).GroupBy(m => m.Currency).Select(g => g.MaxBy(m => m.MoneyOut)!)
            .Select(m => $"Most money out in {m.Currency}: {Wording.MonthName(m.Month)} {m.Year}");
        return new ToolResult([.. active.Select(Describe), .. most], []);
    }

    private string Describe(CashFlowMonth m)
    {
        var now = clock.GetUtcNow();
        var soFar = m.Year == now.Year && m.Month == now.Month ? " so far" : "";
        return $"{Wording.MonthName(m.Month)} {m.Year}{soFar}: {Wording.Money(m.MoneyIn, m.Currency)} in, {Wording.Money(m.MoneyOut, m.Currency)} out";
    }
}

public sealed class HelpTool(IKnowledgeBase knowledgeBase) : IAssistantTool
{
    public string Name => "search_help";
    public string Description => "The bank's help articles. For how something works, rules and limits, security, or how to do something such as send money or close an account.";
    public string Label => "Help articles";
    public IReadOnlyList<string> Keywords =>
        ["how do", "how can", "how long", "what happens", "stuck", "held", "review", "scam", "sign", "can i", "can you", "close",
         "freez", "lock", "password", "limit", "currenc", "safe", "open", "transfer", "send", "twice"];

    public async Task<ToolResult> RunAsync(string question, CancellationToken cancellationToken) =>
        new([], await knowledgeBase.SearchAsync(question, 3, cancellationToken));
}
