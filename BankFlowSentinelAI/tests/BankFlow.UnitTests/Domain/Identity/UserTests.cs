using BankFlow.Domain.Identity;

namespace BankFlow.UnitTests.Domain.Identity;

public class UserTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void RepeatedFailures_LockTheUser_UntilTheLockoutEnds()
    {
        var user = User.ForAnalyst("a@example.com", "A", "hash");

        for (var i = 0; i < User.MaxFailedLogins - 1; i++) user.RecordFailedLogin(Now);
        Assert.False(user.IsLockedOut(Now));

        user.RecordFailedLogin(Now);
        Assert.True(user.IsLockedOut(Now));
        Assert.False(user.IsLockedOut(Now + User.LockoutDuration));
    }

    [Fact]
    public void SuccessfulLogin_ResetsTheFailureCount()
    {
        var user = User.ForAnalyst("a@example.com", "A", "hash");
        for (var i = 0; i < User.MaxFailedLogins - 1; i++) user.RecordFailedLogin(Now);

        user.RecordSuccessfulLogin();
        user.RecordFailedLogin(Now);

        Assert.False(user.IsLockedOut(Now));
    }
}
