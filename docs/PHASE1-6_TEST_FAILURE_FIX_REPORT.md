# Phase 1–6 Candidate – Test Failure Follow-up

## Input test result

The Windows test run supplied for this candidate reported:

- Solution build: succeeded.
- Unit tests: 228 total, 211 passed, 17 failed.
- One xUnit analyzer warning (`xUnit2009`) in `StatisticsServiceTests.cs`.

This patch addresses the failing test assumptions/fixtures and two Topic Registration behaviors that conflicted with the latest Topic Management v1.2 appendix/errata. It has **not** been compiled or executed in this packaging environment because the .NET SDK is unavailable here. Run the commands in the final hand-off on Windows before treating this patch as verified.

## Changes in this patch

1. **Progress test data now represents a real Student Group.**
   - `MilestoneTestHelpers.SeedAsync` creates the Supervisor, two Students, a StudentGroup, GroupMember rows, and an approved TopicRegistration linked to that Group.
   - Task creation tests act as the Student who is the Group Leader; they no longer impersonate the Lecturer to create a task.
   - Reassignment, progress and contribution tests use the second seeded group member instead of inventing an unrelated individual registration.
   - This preserves the production authorization checks rather than weakening them to satisfy old fixtures.

2. **Progress controller authorization tests follow the module role model.**
   - Group Leader is a group-level role carried by a Student account, not a System Role.
   - Actions available to Group Leader or Supervisor permit the `Student, Lecturer` role gate; `ProgressService` still checks that a Student is actually the Group Leader/member of that specific project.
   - Supervisor-only confirmation/feedback actions remain Lecturer-only.
   - Blocked task resolution is available to Supervisor or Group Leader per the Progress Management exception-handling rules.

3. **Official Topic mutation is Admin-only.**
   - Tests now assert Admin-only Update/Delete, consistent with Topic Management v1.2.
   - Test fixtures performing these operations now authenticate as Admin so they reach the intended business validation.

4. **Topic Registration review is Admin-only.**
   - `TopicController.ReviewRegistration` and `TopicService.ReviewRegistrationAsync` now enforce Admin-only review, as specified in the Topic Management v1.2 appendix/errata.
   - Lecturer retains read access to registrations for topics in their scope, but does not Approve/Reject the registration.

5. **Admin approval no longer closes the Topic or locks the Group prematurely.**
   - On Admin approval, the registration is marked Approved and the slot reservation is recorded.
   - Topic remains Published and Group remains unlocked until the assigned Lecturer accepts the Supervisor assignment, as required by Topic Management v1.2.
   - A regression test now checks this state transition instead of the superseded v1.1 expectation that Admin approval immediately changes Topic to Closed.

6. **EF InMemory proposal test has the required Supervisor principal.**
   - The test now seeds the referenced Lecturer/User before loading the Topic's required Supervisor navigation, allowing the intended proposal-workflow guard to be exercised.

7. **xUnit analyzer warning corrected.**
   - `Assert.True(FileName.EndsWith(...))` replaced with `Assert.EndsWith(...)`.

8. **Progress comment corrected.**
   - The Unblock XML summary now reflects that the Supervisor or Group Leader can review a Blocked task.

## Important functional gaps still present in the source

The Topic Management v1.2 acceptance flow is **not yet complete** in this candidate. The following are not implemented by this patch and must not be considered done:

- No `SupervisorAssignment` persistence model/service/controller exists.
- No Admin endpoint exists to assign a Lecturer after registration approval.
- No Lecturer endpoint exists to Accept a Supervisor assignment.
- Consequently, there is not yet a complete code path that changes Topic to Closed and locks the Group after Lecturer Accept.
- `RegistrationStatus` still lacks `Cancelled`.
- The current registration model is still based on a required StudentId per registration and does not fully implement the v1.2 `ApplicantStudentId` + optional GroupId lifecycle.
- The existing registration review route shape is still the older Topic-scoped PUT route rather than the v1.2 proposed review route.

The status change in this patch deliberately prevents the known premature close/lock. Do not deploy the registration workflow as complete until Supervisor Assignment + Accept is implemented transactionally, with audit history and the v1.2 group/lecturer constraints.

## Verification status

- Source edits and file paths: inspected.
- ZIP archive: will be integrity-checked after packaging.
- `dotnet build`: not run here (no .NET SDK in this environment).
- `dotnet test`: not run here (no .NET SDK in this environment).

## Windows verification commands

From the extracted project root:

```powershell
dotnet clean .\StudentProjectManagement.sln --configuration Release
dotnet build .\StudentProjectManagement.sln --configuration Release
dotnet test .\StudentProjectManagement.sln --configuration Release
```


## Follow-up for the latest Windows test run (1 remaining failure)

The supplied run reports 227/228 passing after a successful Release build. The remaining failure was an outdated `Assert.Single(progress.Students)` expectation in `MilestoneServiceTests`. The fixture represents an approved two-member Student Group, and the caller is its assigned Supervisor. Under Progress Management v1.1, a Supervisor can view progress for all members in the supervised group; therefore the service correctly returns two `StudentProgressDto` rows.

The test was updated to assert both group members explicitly: Student A has one Approved milestone out of two (50%), while Student B has no submissions (0%). The production `MilestoneService.GetTopicProgressAsync` was deliberately left unchanged because its two-row result is correct for a Supervisor.

This is a test-only correction. No production service, API, model, migration, or authorization rule was changed in this follow-up. Re-run `dotnet test .\StudentProjectManagement.sln --configuration Release` on Windows to confirm the full suite. Build/test execution has not been performed in this packaging environment.
