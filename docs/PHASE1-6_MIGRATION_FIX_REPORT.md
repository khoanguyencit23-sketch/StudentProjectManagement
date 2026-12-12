# Phase 1–6 Migration Fix – ProgressHistories string columns

## Root cause
The `RefineProgressManagement` migration attempted to change `ProgressHistories.PreviousValue` and `NewValue` to `nvarchar(6000)`. SQL Server supports `nvarchar(n)` only up to 4000; longer Unicode text must use `nvarchar(max)`.

## Changes
- `ProgressEntitiesConfiguration.cs`: map `PreviousValue` and `NewValue` explicitly to `nvarchar(max)` so EF does not generate the invalid `nvarchar(6000)` type.
- `20261121110000_RefineProgressManagement.cs`: update both forward alterations to `nvarchar(max)` and align rollback metadata with the actual prior `nvarchar(4000)` schema.
- `ApplicationDbContextModelSnapshot.cs`: update both properties to `nvarchar(max)` and remove the invalid 6000 max-length annotations.

## Data safety
This does not drop or truncate either column. It widens the columns to SQL Server's `nvarchar(max)`, preserving existing values and permitting long history payloads. Do not delete the database or edit `__EFMigrationsHistory` manually.

## Expected migration behavior
The previous migration `20261121080000_AddAuthenticationLockoutFields` was applied before the failing migration. EF Core applies a migration transactionally by default; the failed `RefineProgressManagement` migration should not be recorded as applied. Verify with:

```sql
SELECT [MigrationId]
FROM [__EFMigrationsHistory]
ORDER BY [MigrationId];
```

Then rerun `dotnet ef database update`.

## Remaining warnings
EF Core warnings about required relationships to globally filtered `User` and `Topic` are separate model-design warnings. They did not cause SQL error 2717 and are not changed in this patch.

## Validation limitation
Static source checks and ZIP integrity are performed for this patch. A SQL Server migration must still be run on the user's SQL Server instance to confirm the environment-specific result.
