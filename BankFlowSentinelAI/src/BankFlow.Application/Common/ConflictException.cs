namespace BankFlow.Application.Common;

/// <summary>
/// Thrown when a use case detects a state conflict (e.g. a uniqueness rule)
/// that can only be checked by querying persisted data.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}