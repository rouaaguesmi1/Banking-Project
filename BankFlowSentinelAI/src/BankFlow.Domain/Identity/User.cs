using BankFlow.Domain.Common;
using BankFlow.Domain.Customers;

namespace BankFlow.Domain.Identity;

public readonly record struct UserId(Guid Value)
{
    public static UserId New() => new(Guid.NewGuid());
    public override string ToString() => Value.ToString();
}

public enum UserRole
{
    Customer,
    Analyst
}

/// <summary>
/// Login credentials, kept apart from <see cref="Customer"/>: bank staff sign in but are not customers.
/// </summary>
public class User : Entity<UserId>
{
    public const int MaxFailedLogins = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public string Email { get; private set; }
    public string DisplayName { get; private set; }
    public string PasswordHash { get; private set; }
    public UserRole Role { get; private set; }
    public CustomerId? CustomerId { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTime? LockedUntilUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    // Reserved for EF Core materialization — never call directly.
    private User()
    {
        Email = DisplayName = PasswordHash = string.Empty;
    }

    private User(string email, string displayName, string passwordHash, UserRole role, CustomerId? customerId)
        : base(UserId.New())
    {
        Email = email;
        DisplayName = displayName;
        PasswordHash = passwordHash;
        Role = role;
        CustomerId = customerId;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static User ForCustomer(Customer customer, string passwordHash) =>
        new(customer.Email, customer.FullName, passwordHash, UserRole.Customer, customer.Id);

    public static User ForAnalyst(string email, string displayName, string passwordHash) =>
        new(email.Trim().ToLowerInvariant(), displayName.Trim(), passwordHash, UserRole.Analyst, null);

    public bool IsLockedOut(DateTime nowUtc) => LockedUntilUtc > nowUtc;

    public void RecordFailedLogin(DateTime nowUtc)
    {
        FailedLoginCount++;
        if (FailedLoginCount < MaxFailedLogins) return;

        LockedUntilUtc = nowUtc + LockoutDuration;
        FailedLoginCount = 0;
    }

    public void RecordSuccessfulLogin()
    {
        FailedLoginCount = 0;
        LockedUntilUtc = null;
    }
}
