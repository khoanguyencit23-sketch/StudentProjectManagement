# Phase 4 Implementation — Defense Schedule & Evaluation

## Source baseline and scope

- Base source: `StudentProjectManagement-Phase2-implemented.zip` (Phase 2 implementation output).
- This package contains Phase 2 plus Phase 4 changes only.
- Phase 1 and Phase 3 from the other ChatGPT session have not been merged or incorporated.
- Existing application architecture and the existing React/.NET modules were retained; changes are limited to Defense Schedule, Grading, related registration visibility/reporting, frontend role screens, migrations, and tests.

## Implemented business rules

### Defense committees

- Only Admin can create/delete committees, assign defense slots, change slot status, and record attendance.
- Committee creation requires exactly three different active, approved, verified Lecturer accounts and exactly one role each: `Chairman`, `Reviewer`, and `Supervisor`.
- The `Supervisor` member must be the actual supervisor assigned to the approved topic registration before a slot can be assigned.
- Committee roster changes are disabled after committee creation. The legacy add/remove-member endpoints remain for compatibility but reject mutations; create a replacement committee before assigning slots.

### Defense scheduling

- A defense slot is generated as exactly 20 minutes (`EndTime = ScheduledTime + 20 minutes`).
- The registration must be `Approved` and must not already have another active defense slot.
- A room is required. All slots in the same committee/day must use the same room.
- Conflict checks use full time intervals, not equality of start times. Overlap checks cover the committee, room, lecturers shared across committees, and individual students shared across registrations.
- Each scheduled slot captures a frozen per-student roster in `StudentDefenseResults`. Later group membership changes do not alter who was scheduled, who can be graded, or who can access their own result.
- Cancellation is blocked after attendance or evaluation records exist to preserve the audit trail.

### Individual evaluation

- Every rostered student receives three independent grades: `Supervisor`, `Chairman`, and `Reviewer`.
- The server derives the evaluator role from the committee assignment; clients cannot choose their own evaluation role.
- Scores use a 0–100 scale. Criterion-based totals are normalized to 100; manual totals are validated between 0 and 100.
- Each evaluator can modify/delete their own unlocked grade and lock their own grade. Admin cannot lock a lecturer's evaluator grade on their behalf.
- Admin records attendance individually. Marking a student `Absent` generates three locked system grades of zero for that student.
- Admin locks the official final result per student only after all three evaluator grades are locked, or after the student is marked absent.
- Average score is the arithmetic mean of the three role scores. `Pass` requires a score strictly greater than 40; 40 or lower is `Fail`. Absence is `Absent` with final score 0.
- Students can access only their own roster/result. Provisional scores are hidden from the student until Admin locks the final result.

## Main source changes

### Backend

- Added `Models/StudentDefenseResult.cs` and the `StudentDefenseResults` DbSet/configuration.
- Added `DefenseSlot.EndTime`.
- Added `Grade.StudentId`, `Grade.StudentUser`, and `Grade.IsSystemGenerated`.
- Updated `DefenseScheduleService`, `GradingService`, their interfaces/controllers, and relevant DTOs.
- Restricted schedule-management endpoints to Admin; kept schedule reads available to Admin/Lecturer/Student with server-side scope checks.
- Scoped topic registration and grade reads so an assigned examiner sees only approved registrations assigned to their committee; the topic supervisor/Admin retain broader visibility.
- Updated student grade PDF generation and statistics aggregation to use the per-student result and Admin publication lock.

### Frontend

- Added Admin Defense Schedule & Results page at `/admin/defense`.
- Removed lecturer schedule-management navigation; lecturers use the grading screen for their assigned defense roster and role-specific scoring.
- Updated the Student Defense screen and My Project final-result lookup to use the frozen roster and individual published result.
- Updated API clients for attendance, evaluator lock, final-result lock, and per-student final-result reads.

### Migration

Migration: `20261121100000_Phase4DefenseAndPerStudentEvaluation`

The migration:

- Adds and backfills `DefenseSlots.EndTime` as 20 minutes after the existing start time.
- Adds `Grades.StudentId` and backfills it from the legacy `TopicRegistration.StudentId`.
- Adds `Grades.IsSystemGenerated`.
- Converts legacy 0–10 grade totals to the 0–100 scale.
- Preserves duplicate historical canonical-role grades by moving extra active duplicates to a `Legacy_<id>` evaluation label; it does not delete those rows or treat them as one of the three official roles.
- Creates `StudentDefenseResults` and backfills the roster for existing slots from the group roster/leader or the individual registration.
- Adds indexes and foreign keys for per-student defense results and grades.

**Important legacy-data note:** Previous committee roles were free-form (the old model documented `Chair`, `Member`, and `Secretary`). Those roles cannot be safely inferred as the new `Chairman`, `Reviewer`, and actual-topic `Supervisor` without reviewing the assigned lecturers. The migration therefore does not silently rewrite legacy committee roles. Admin should review/recreate legacy committees with the exact three new roles before assigning new slots or using them for Phase 4 grading. Existing grade rows are retained; historical noncanonical roles do not count as one of the three official Phase 4 evaluations.

## Verification status

- JavaScript/JSX/TS/TSX syntax parse: **passed** for 51 source files using the TypeScript parser.
- ZIP integrity: verified when the release package was assembled.
- Backend .NET build and Unit Tests: **not run**. The current work environment does not have the .NET SDK/C# compiler.
- Vite production build and ESLint: **not run**. The frontend dependency directory is not present in this environment; a full dependency install/build could not be verified here.
- SQL Server migration execution: **not run**. The migration is authored but has not been applied to a live database.

## Local validation commands

Run from the repository root after backing up the target database:

```bash
dotnet ef database update \
  --project src/StudentProjectManagement/StudentProjectManagement.csproj \
  --startup-project src/StudentProjectManagement/StudentProjectManagement.csproj

dotnet test StudentProjectManagement.sln

cd client
npm ci
npm run build
npm run lint
```

Do not apply the migration directly to production before reviewing the legacy committee and grade data note above and testing the migration on a database copy.

## Merge boundary

This package is a standalone Phase 4 work product based on the Phase 2 ZIP. Do not merge it with the separate Phase 1/3 implementation until those changes are available for a three-way integration review. The next review should compare Phase 1/3, Phase 2, and Phase 4 together, especially shared `TopicRegistration`, `StudentGroup`, `DefenseSlot`, `Grade`, migration ordering, and frontend route/API changes.
