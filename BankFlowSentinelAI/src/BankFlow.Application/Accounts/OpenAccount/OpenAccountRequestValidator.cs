using BankFlow.Domain.Accounts;
using FluentValidation;

namespace BankFlow.Application.Accounts.OpenAccount;

public sealed class OpenAccountRequestValidator : AbstractValidator<OpenAccountRequest>
{
    /// <summary>Opening deposits are simulated money, so they are capped.</summary>
    public const decimal MaxOpeningBalance = 50_000m;
    public static readonly IReadOnlyList<string> SupportedCurrencies = ["USD", "EUR", "GBP"];

    public OpenAccountRequestValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("CustomerId is required.");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required.")
            .Must(c => c is null || SupportedCurrencies.Contains(c.Trim().ToUpperInvariant()))
            .WithMessage($"Currency must be one of {string.Join(", ", SupportedCurrencies)}.");

        RuleFor(x => x.OpeningBalance)
            .GreaterThanOrEqualTo(0).WithMessage("Opening balance cannot be negative.")
            .LessThanOrEqualTo(MaxOpeningBalance).WithMessage("Opening balance cannot exceed 50,000.")
            .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Opening balance can have at most 2 decimals.");

        RuleFor(x => x.Type)
            .Must(t => Enum.GetNames<AccountType>().Contains(t))
            .WithMessage("Account type must be Checking or Savings.");
    }
}
