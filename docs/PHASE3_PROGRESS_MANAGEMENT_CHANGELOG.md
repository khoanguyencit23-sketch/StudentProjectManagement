# Phase 3 – Progress Management (based on Phase 1 Fix 1)

## Scope and integration note

This is a selective update of the existing Progress/Milestone implementation. It does not replace the project architecture or rewrite unrelated modules.

**Temporary Phase 2 boundary:** this working copy is based on Phase 1 Fix 1 and does not yet contain the Student Group/GroupMember/Group Leader model being developed separately. Until that code is supplied and reviewed, project-member checks use approved `TopicRegistration` records, and management operations are temporarily exposed to the assigned Lecturer/Supervisor. No replacement or fabricated Group entity has been introduced. Before merging with Phase 2, rewire membership and leader permissions to the actual group model and verify every ProjectId/GroupId scope.

## Business rules addressed

- Task creation produces an unassigned `ToDo` task; approved project members can self-select it.
- Only one active assignee is allowed per task. Reassignment changes that single active assignment and records history.
- The assigned member updates progress, marks their task `Completed` directly, and can recover an `Uncomplete` task to `Completed`.
- `Uncomplete` is a persisted task state. A Supervisor records a reason; the current Uncomplete task count determines `GroupCompletionScore = max(0, 100 - U)`.
- The assigned Supervisor can return a `Blocked` task to `InProgress`; a member cannot independently clear the Blocked state. The Blocked reason is retained in history.
- Milestones do not auto-complete when their tasks are completed. The assigned Supervisor must explicitly confirm completion, and all tasks must already be `Completed`.
- `Overdue` is calculated as a warning from the deadline and completion state; it is not stored as a task or milestone status.
- Progress history can reference a Task or a Milestone, preserving create/update/delete/status/assignment actions without deleting history rows.
- Member base contribution is calculated as `100% / TotalMembers`. The individual deduction for an Uncomplete task remains marked as pending configuration; no penalty value or formula has been invented.
- Existing milestone submission/reporting remains separate from task completion. `SubmissionService` does not require all Tasks/Milestones to be completed before a submission, and submission does not change Task/Milestone state.
- Task and Milestone updates use optimistic concurrency information to reject stale edits rather than silently overwriting newer data.

## Main code areas changed

- `Models/TaskStatus.cs`, `Models/ProjectTask.cs`, `Models/ProgressHistory.cs`
- Progress DTOs, `IProgressService`, `ProgressService`, `MilestoneService`
- `TasksController`, `MilestonesController`
- EF configurations and model snapshot
- `client/src/services/api.js`
- Student task progress panel and Lecturer task management panel
- Phase 3 unit tests in `tests/StudentProjectManagement.UnitTests/Milestones`

## Database migration

New migration: `20261121110000_RefineProgressManagement`.

It:

1. Adds `ProjectTasks.UncompleteReason`.
2. Maps legacy persisted statuses to the Version 1.1 status values: `SubmittedForReview` and `RevisionRequired` become `InProgress`; `Completed` remains `Completed`; `Blocked` remains `Blocked`; legacy `Overdue` becomes `InProgress` because Overdue is now derived.
3. Retains one deterministic active assignee per task (prefers `IsMainAssignee`, then earliest creation time), aligns already-assigned `ToDo` tasks to `InProgress`, and adds a filtered unique index enforcing one active assignee per task.
4. Makes `ProgressHistories.TaskId` nullable and adds `MilestoneId`, a corresponding foreign key/index, and a check constraint requiring exactly one parent (`TaskId` or `MilestoneId`). Existing Task history rows are retained.

The `Down` migration maps the new states to the closest legacy states (`Completed` to legacy `Completed`, `Uncomplete` to `RevisionRequired`, and `Blocked` to legacy `Blocked`). It removes Milestone-only history rows because the prior schema cannot represent Milestone-level history; existing Task history rows remain. It also cannot restore which legacy rows were formerly `ToDo` while already assigned, because those rows are promoted to `InProgress` during the forward migration. Back up the database before applying this migration; rolling it back may lose Milestone-only history and should be treated as a data migration, not a routine code rollback.

Apply the migration using the application's normal EF Core migration process after reviewing the target database and backing it up.

## Known integration work after Phase 2

1. Replace approved `TopicRegistration` membership checks with the actual `GroupMember` relationship for the relevant project.
2. Grant Group Leader create/manage Milestones and create/manage Tasks according to the final group model; keep Supervisor scope limited to assigned groups.
3. Ensure every task/member/contribution/history query is scoped to the exact group/project, not merely the role.
4. Review how Group Completion Score and member contribution aggregate when a project contains group members and any member changes are allowed by Phase 2.
5. Review the migration against the Phase 2 model snapshot before combining migrations; keep a single coherent EF migration chain and snapshot.

## Verification status

- Static source review and targeted source checks were performed while preparing this phase.
- `.NET build` and unit tests were **not run in this environment** because the .NET SDK is unavailable here.
- Frontend `npm ci` did not complete in this environment, so Vite build and ESLint were **not verified** here.
- The original Phase 1 base has no event-notification persistence/delivery layer for Progress events. Progress history and feedback are included; automated in-app/email notification delivery remains a follow-up rather than introducing a new notification subsystem in this selective patch.
- The updated unit tests are included, but the receiving machine must run the solution build, unit tests, Vite build and lint before treating this phase as verified.

## Follow-up fix after receiving local test results

The receiving-machine test run reported 191/194 passing, with two `SelectTaskAsync` concurrency failures and one overly strict history assertion. The following targeted changes were made:

- `SelectTaskAsync` now persists the `ToDo` → `InProgress` parent-row transition first and inserts the single assignee plus `TaskSelected` history in the same relational transaction. The SQL Server rowversion check remains on the parent transition, and the filtered unique index remains the final database guard against duplicate active assignees. This avoids treating the parent update plus newly-added dependent row as a false concurrency conflict in the EF InMemory test provider.
- The reassignment test now asserts that both `TaskReassigned` and `TaskStatusChanged` history events exist. Both events are expected when a supervisor reassigns a `ToDo` task and it is promoted to `InProgress`; the earlier `SingleAsync()` assertion incorrectly assumed only one history event could be written.
- Replaced a filtered `Assert.Single(collection.Where(...))` with the predicate overload to remove xUnit2031.

These are source-level corrections based on the supplied test output. This environment does not have the .NET SDK, so the receiving machine must rerun build and unit tests to verify the fix.


### Fix 3 – Task self-selection persistence

- Self-selection now checks the persisted active `TaskAssignee` row as well as the loaded navigation collection before accepting a claim.
- The new `TaskAssignee` is inserted through `DbSet` while EF relationship fix-up keeps the returned task DTO populated.
- Relational databases continue to translate unique-index conflicts into a safe task-already-selected response. InMemory tests now surface the provider's underlying persistence exception if one occurs, so test failures are diagnosable rather than being incorrectly reported as a competing member.
