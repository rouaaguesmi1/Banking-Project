namespace BankFlow.Application.Common;

/// <summary>The caller could not be authenticated.</summary>
public class AuthenticationFailedException : Exception
{
    public AuthenticationFailedException(string message) : base(message) { }
}

/// <summary>The caller is authenticated but may not perform this operation.</summary>
public class AccessDeniedException : Exception
{
    public AccessDeniedException(string message) : base(message) { }
}
