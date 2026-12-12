# Fix EF Core migration target-model navigation ordering

## Symptom

Running `dotnet ef database update` failed while EF Core built the target model for migration `20261121220000_AddSupervisorAssignmentWorkflow`:

`Navigation 'StudentProjectManagement.Models.TopicRegistration (Dictionary<string, object>).SupervisorAssignments' was not found.`

## Cause

The generated migration designer and model snapshot called `b.Navigation("SupervisorAssignments")` inside the `TopicRegistration` metadata block before the `SupervisorAssignment` relationship's `.WithMany("SupervisorAssignments")` had introduced that collection navigation into EF's string-based target model.

## Change

Moved the `TopicRegistration.SupervisorAssignments` navigation configuration into a separate `modelBuilder.Entity("StudentProjectManagement.Models.TopicRegistration", ...)` block immediately after the `SupervisorAssignment` relationship block in:

- `Data/Migrations/20261121220000_AddSupervisorAssignmentWorkflow.Designer.cs`
- `Data/Migrations/ApplicationDbContextModelSnapshot.cs`

No `Up()`/`Down()` migration operations, database schema, seed data, or business rules were changed.

## Validation

- Confirmed the navigation is configured after the relationship introducing it in both metadata files.
- ZIP integrity checked with `unzip -t`.
- .NET EF migration execution was not available in the packaging environment; run `dotnet ef database update` on the development machine to validate against SQL Server.
