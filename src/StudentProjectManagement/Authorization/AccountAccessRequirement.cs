using Microsoft.AspNetCore.Authorization;

namespace StudentProjectManagement.Authorization;

public sealed class AccountAccessRequirement : IAuthorizationRequirement
{
    public AccountAccessRequirement(bool allowPendingOrRejected)
    {
        AllowPendingOrRejected = allowPendingOrRejected;
    }

    public bool AllowPendingOrRejected { get; }
}
