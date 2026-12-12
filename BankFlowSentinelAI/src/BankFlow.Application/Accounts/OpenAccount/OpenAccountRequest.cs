namespace BankFlow.Application.Accounts.OpenAccount;

public sealed record OpenAccountRequest(Guid CustomerId, string Currency, decimal OpeningBalance, string Type = "Checking");
