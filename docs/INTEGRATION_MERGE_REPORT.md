# CPMS – Four-Phase Integration Candidate

## Source archives used

| Phase | Source archive | Integration role |
|---|---|---|
| 1 – Authentication & Authorization | `StudentProjectManagement-Phase1-Authentication-Authorization-Fix1.zip` | Authentication services, authorization handler/policies, account approval, login/OTP lockout, account UI and focused tests |
| 2 – Topic Management & Student Group | `StudentProjectManagement-Phase2-implemented.zip` | Topic/category/proposal workflow, groups, invitations, Group Leader and group membership |
| 3 – Progress Management | `StudentProjectManagement-Phase3-Progress-Management-Fix3.zip` | Milestone/Task workflow, single assignee, self-selection, Completed/Uncomplete/Blocked, history, progress UI and tests |
| 4 – Defense Schedule & Evaluation | `StudentProjectManagement-Phase4-fixed2.zip` | Defense committees/schedules, 20-minute slots, individual defense results, grading and Statistics foundation |

The project keeps the existing .NET 8 / EF Core / SQL Server backend and React + Vite client. This is a selective source merge, not a rewrite.

## Integrated changes

### Authentication & Authorization

- Restored the EIU-only institutional email policy (`@eiu.edu.vn`) and independent Google / Email-Password authentication methods.
- Restored OTP expiry, per-purpose OTP attempt lockout and resend cooldown, and Email/Password login lockout.
- Kept pending/rejected-account self-service access separate from approved business access.
- Kept approval/rejection and role changes under Admin-only endpoints.
- Removed the multi-university management API and UI from the Version 1 application surface. University/domain tables are retained for existing account relationships and EIU seed data; the settings service forces the fixed EIU name.
- Admin user update now rejects non-EIU email addresses and does not expose AccountStatus lock/unlock through the profile API.

### Topic Management & Student Group

- Retained StudentGroup, GroupMember and GroupInvitation entities and services, including single active group membership, Group Leader and invitation acceptance.
- Added persistent `StudentGroups.IsLocked` and checks that prevent inviting, accepting, removing or transferring members after an approved registration.
- Added membership-count validation using `SystemSettings.MinMembers` / `MaxMembers` at registration/proposal/review boundaries.
- Added duplicate pending/approved registration checks across the group and its members; approval closes the Official Topic and locks the group.
- Enforced Admin-only official-topic update/delete and Admin-only proposal review; proposal rejection/revision requires explanatory notes.
- Admin approval of a Student Proposal requires choosing an active Lecturer as Supervisor.

### Progress Management

- Merged Phase 3's milestone/task services, DTOs, controllers, configurations, focused UI panels and unit-test source.
- Progress membership checks now include the complete `GroupMembers` list for an approved `TopicRegistration.GroupId`; legacy individual registrations remain supported.
- Group Leader is resolved through `StudentGroup.LeaderId` for task creation and management; Supervisor is resolved through the assigned Topic Supervisor.
- Added `StudentGroups.IsLocked`, one active TaskAssignee per task, retained ProgressHistory references to either Task or Milestone, and corresponding migration changes.
- Kept the v1.1 Group Completion Score formula and equal-base contribution; no unsupported per-Uncomplete penalty amount was invented.
- The Phase 3 Fix 3 provider-specific RowVersion handling is retained. Unit Tests must still be run on this integrated source.

### Defense Schedule & Evaluation

- Kept Phase 4 committee roles, actual Supervisor assignment, 20-minute slots, frozen per-student defense roster, independent evaluator scores and Admin final-result locking.
- Added cross-committee validation that a defense day uses one common room and that active sessions on the same date do not overlap.

### Statistics & Reporting

- Restricted school-wide dashboard, topic summaries and full report PDF to Admin.
- Added Lecturer `/api/lecturers/me/statistics` and Student `/api/students/me/statistics`, deriving identity from the authenticated account.
- Added Student personal defense-result PDF export and retained the Admin-locked result filter for official result aggregation.
- Corrected completed-milestone aggregation to count actual `Milestone.Status == Completed` records.

### Database and frontend integration

- Kept one `ApplicationDbContext`, the Phase 4 application shell and the existing React/Vite route structure.
- Combined the Phase 1 authentication/account screens and Phase 3 progress panels with Phase 2/4 Topic, Group, Defense and Admin UI.
- Sequenced added migrations after the common schema foundation:
  - `20261121080000_AddAuthenticationLockoutFields`
  - `20261121090000_AddStudentGroupsAndTopicProposalWorkflow`
  - `20261121100000_Phase4DefenseAndPerStudentEvaluation`
  - `20261121110000_RefineProgressManagement`
  - `20261121120000_AddApprovedGroupMembershipLock`
- Updated `ApplicationDbContextModelSnapshot` for the merged model, including auth lockout fields, Group lock, ProgressHistory task/milestone linkage and the active single-assignee index.

## Known gaps / do not treat as fully requirement-complete yet

1. **Build and full regression suite are not verified in this environment.** The runtime has no .NET SDK. The latest user-supplied Phase 3 Fix 2 result was 192/194 passing with two `SelectTaskAsync` failures. Phase 3 Fix 3 was not yet confirmed by a user test run. The integrated candidate must be built and tested on a development machine.
2. **Database migrations are not executed here.** The combined migration sequence and snapshot require `dotnet ef migrations list`, generated SQL review, and applying to a disposable SQL Server database copy before using a shared database. Do not run against production directly.
3. **Statistics export scope is partial.** Admin PDF reporting and Student personal PDF are present, but Admin Excel/CSV export, report-export history and report download management are not implemented in this candidate.
4. **Defense timeline rule is partial.** Phase 4 models do not contain an explicit Supervisor-Accept timestamp/event. The one-month scheduling-start rule and approximately 14-day defense target cannot be safely inferred from a different timestamp and remain unimplemented pending a source event.
5. **Registration cancellation lifecycle is partial.** The current `RegistrationStatus` enum has Pending/Approved/Rejected; the specified `Cancelled` state and the Admin-only Approved-registration cancellation guard (including “no defense slot assigned”) remain to be implemented.
6. **Official Topic Draft creation is partial.** Current Admin creation publishes immediately; a Draft-then-Publish creation flow remains outstanding.
7. **Contribution penalty amount remains intentionally unset.** The requirements do not define the penalty per Uncomplete task; only the equal base contribution is calculated.
8. **Legacy committee data needs review.** Phase 4 documentation notes that old free-form committee roles cannot be safely converted to Chairman/Reviewer/Supervisor automatically. Review legacy committees before using them for new schedules.
9. **Frontend dependency build/lint is not verified.** The package lock is retained but `npm ci`, Vite build and ESLint need to be run on a machine with the configured npm registry/dependencies.

## Local verification checklist

From project root:

```powershell
dotnet restore StudentProjectManagement.sln
dotnet build StudentProjectManagement.sln --configuration Release
dotnet test StudentProjectManagement.sln --configuration Release
```

Frontend:

```powershell
cd client
npm ci
npm run build
npm run lint
```

Migration review (on a database copy only):

```powershell
dotnet ef migrations list --project src/StudentProjectManagement/StudentProjectManagement.csproj --startup-project src/StudentProjectManagement/StudentProjectManagement.csproj
dotnet ef migrations script --project src/StudentProjectManagement/StudentProjectManagement.csproj --startup-project src/StudentProjectManagement/StudentProjectManagement.csproj --output .\artifacts\merged-migrations.sql
```

Inspect the generated SQL, back up the target database, then apply only to a disposable/staging copy first.
