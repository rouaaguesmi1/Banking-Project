namespace BankFlow.Application.Common;

/// <summary>
/// A single orchestrated operation: validate input, coordinate Domain + repositories,
/// return a DTO. Every use case in the Application layer implements this.
/// </summary>
public interface IUseCase<in TRequest, TResponse>
{
    Task<TResponse> ExecuteAsync(TRequest request, CancellationToken cancellationToken = default);
}