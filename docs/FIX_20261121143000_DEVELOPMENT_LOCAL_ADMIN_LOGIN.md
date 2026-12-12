# Development-only local Admin sign-in

## Change

`AuthService.LoginAsync` now permits the two existing local test administrator emails:

- `admin@spm.local`
- `admin@cpms.local`

This exception applies only when ASP.NET Core is running in the `Development` environment and the email resolves to an existing, non-deleted user that has the `Admin` role. Password verification, account status, email verification, lockout, audit logging, and token issuance remain unchanged.

All other non-EIU emails remain rejected. Production continues to require an institutional `@eiu.edu.vn` email. Registration and Google sign-in policies are not changed.

## Files changed

- `src/StudentProjectManagement/Services/AuthService.cs`

## Verification

The source was inspected and the patch applied to the existing Phase 5 migration-identity-fixed candidate. This environment does not have the .NET SDK, so `dotnet build` and `dotnet test` could not be run here. Run both commands on the developer machine before using the package.
