# Phase 5 migration identity correction

## Root cause

The original Phase 5 migration was created with ID:

`20261121110000_Phase5StatisticsAndReporting`

That ID is already recorded in `__EFMigrationsHistory` in the local test database. During the merge, the migration ID was changed to:

`20261121130000_Phase5StatisticsAndReporting`

The migration's `Up()` operations were otherwise identical. EF Core therefore treated Phase 5 as a new, pending migration and attempted to create `AcademicPeriods` and `ReportExportHistories` again.

## Correction

Restore the original migration ID and filenames:

- `20261121110000_Phase5StatisticsAndReporting.cs`
- `20261121110000_Phase5StatisticsAndReporting.Designer.cs`

Do not drop either table, delete migration history, or manually insert a migration history row. Existing database migration history should recognize the restored original ID as already applied.

## Verification on the local machine

Run:

```powershell
dotnet build .\StudentProjectManagement.sln -c Release
dotnet ef migrations list --project .\src\StudentProjectManagement --startup-project .\src\StudentProjectManagement
dotnet ef database update --project .\src\StudentProjectManagement --startup-project .\src\StudentProjectManagement
```

Expected: the migration list contains `20261121110000_Phase5StatisticsAndReporting` (not `20261121130000_Phase5StatisticsAndReporting`) and EF does not try to recreate Phase 5 tables. Other pending migrations, if any, may still be applied.

## Scope

This correction only restores the historical migration identity. It does not change the Phase 5 schema operations or application code. The project has not been built with the .NET SDK in the packaging environment; run the commands above in the local development environment.
