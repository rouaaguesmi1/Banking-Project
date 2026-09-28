namespace BankFlow.Domain.Common;

/// <summary>
/// Base type for all exceptions representing a violated business rule.
/// Application/Api layers can catch this generically to distinguish
/// "the request broke a business rule" from unexpected system failures.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}