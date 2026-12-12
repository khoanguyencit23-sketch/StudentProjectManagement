using StudentProjectManagement.Models;

namespace StudentProjectManagement.UnitTests.Accounts;

public sealed class AccountStatusModelTests
{
    [Fact]
    public void AccountStatuses_AreIndependent()
    {
        var user = new User
        {
            EmailVerificationStatus = EmailVerificationStatus.Unverified,
            ApprovalStatus = ApprovalStatus.Pending,
            AccountStatus = AccountStatus.Active
        };

        Assert.Equal(EmailVerificationStatus.Unverified, user.EmailVerificationStatus);
        Assert.Equal(ApprovalStatus.Pending, user.ApprovalStatus);
        Assert.Equal(AccountStatus.Active, user.AccountStatus);

        user.AccountStatus = AccountStatus.Locked;

        Assert.Equal(EmailVerificationStatus.Unverified, user.EmailVerificationStatus);
        Assert.Equal(ApprovalStatus.Pending, user.ApprovalStatus);
        Assert.Equal(AccountStatus.Locked, user.AccountStatus);
    }

    [Fact]
    public void IsActiveCompatibilityProperty_ChangesOnlyAccountStatus()
    {
        var user = new User
        {
            EmailVerificationStatus = EmailVerificationStatus.Verified,
            ApprovalStatus = ApprovalStatus.Rejected,
            AccountStatus = AccountStatus.Active
        };

        user.IsActive = false;

        Assert.Equal(AccountStatus.Locked, user.AccountStatus);
        Assert.Equal(EmailVerificationStatus.Verified, user.EmailVerificationStatus);
        Assert.Equal(ApprovalStatus.Rejected, user.ApprovalStatus);

        user.IsActive = true;

        Assert.Equal(AccountStatus.Active, user.AccountStatus);
        Assert.Equal(EmailVerificationStatus.Verified, user.EmailVerificationStatus);
        Assert.Equal(ApprovalStatus.Rejected, user.ApprovalStatus);
    }

    [Fact]
    public void PasswordHash_CanBeNullForExternalLoginOnlyAccounts()
    {
        var user = new User
        {
            Email = "student@eiu.edu.vn",
            NormalizedEmail = "STUDENT@EIU.EDU.VN",
            PasswordHash = null
        };

        Assert.Null(user.PasswordHash);
    }
}
