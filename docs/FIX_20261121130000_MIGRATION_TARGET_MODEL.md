# Fix: Phase 5 migration target model navigation ordering

## Symptom
Applying `20261121130000_Phase5StatisticsAndReporting` failed while EF Core built the migration target model:

`Navigation 'StudentProjectManagement.Models.StudentGroup (Dictionary<string, object>).Members' was not found.`

## Cause
The migration Designer and model snapshot configured `StudentGroup.Members` and `StudentGroup.Invitations` before the corresponding collection navigations were introduced by the `GroupMember` and `GroupInvitation` relationship metadata. EF's string-based migration model builder therefore attempted to configure a navigation that did not yet exist.

## Change
Moved the `StudentGroup` collection navigation configuration (`Members`, `Invitations`, `TopicRegistrations`) until after the `GroupMember` and `GroupInvitation` relationships are configured in:

- `Data/Migrations/20261121100000_Phase4DefenseAndPerStudentEvaluation.Designer.cs`
- `Data/Migrations/20261121130000_Phase5StatisticsAndReporting.Designer.cs`
- `Data/Migrations/ApplicationDbContextModelSnapshot.cs`

No tables, columns, indexes, constraints, migration Up/Down operations, business logic, or existing data were changed. This is an ordering correction in EF migration metadata only.

## Database recovery / retry
The previous `dotnet ef database update` successfully applied migrations through `20261121120000_AddApprovedGroupMembershipLock`; Phase 5 failed before it was recorded as applied. After replacing the project with this package, rerun:

```powershell
dotnet build .\StudentProjectManagement.sln -c Release
dotnet ef database update --project .\src\StudentProjectManagement --startup-project .\src\StudentProjectManagement
```

Do not delete the database or edit `__EFMigrationsHistory`. EF should retry the still-pending Phase 5 migration.

## Verification status
- Static source inspection: completed.
- ZIP integrity: verified.
- `dotnet build` / `dotnet ef database update`: not executable in the packaging environment (no .NET SDK / SQL Server). Must be confirmed on the user's Windows environment.
