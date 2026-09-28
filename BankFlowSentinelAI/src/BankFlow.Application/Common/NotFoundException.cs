namespace BankFlow.Application.Common;

/// <summary>
/// Thrown when a use case looks up a required entity that doesn't exist.
/// Not a DomainException — this is an orchestration concern, not a business rule.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}