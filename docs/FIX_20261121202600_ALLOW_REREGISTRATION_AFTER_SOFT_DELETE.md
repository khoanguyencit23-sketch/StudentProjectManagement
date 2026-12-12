# Allow EIU re-registration after soft deletion

## Root cause

`Users` had a unique index on `NormalizedEmail` without a filter. The application already applies a global query filter (`!IsDeleted`), so registration correctly ignored a soft-deleted user and attempted to create a new account. SQL Server nevertheless rejected the insert because the old unique index still included rows where `IsDeleted = 1`.

## Fix

- `UserConfiguration` now defines a unique filtered index on `NormalizedEmail` with `[IsDeleted] = 0`.
- Migration `20261121202600_AllowReRegistrationAfterSoftDelete` replaces the old index with that filtered unique index. Its `Down` restores the original unfiltered unique index.
- The model snapshot is updated for future migration scaffolding.
- A registration regression test verifies that the old deleted record remains intact while a new account is created as `EmailVerificationStatus.Verified`, `ApprovalStatus.Pending`, with no granted system role.

## Apply

Run from the repository root:

```powershell
dotnet ef database update --project .\src\StudentProjectManagement --startup-project .\src\StudentProjectManagement
```

Then start the API and register again with the same EIU email. Complete OTP verification. The new account is submitted as Pending and must be approved by an Admin before it receives a Student/Lecturer role and normal access. The previous soft-deleted account and its history are retained.

No existing user rows are deleted or rewritten by this migration.
