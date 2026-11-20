# CPMS v1.2 hardening status

## Working branch

- Branch: `fix/cpms-v1.2-hardening-20261121`
- Parent: `integration/cpms-six-modules-20261120`
- Pull request: [#14 — CPMS v1.2 hardening](https://github.com/khoanguyencit23-sketch/StudentProjectManagement/pull/14)
- The original integration branch and PR #12 remain unchanged.

## Changes included on this branch

| Area | Implemented in this hardening batch |
|---|---|
| Auth | Five-minute password login lockout after five failures; five-minute purpose-specific OTP lockout; persisted state; approval/OTP email flows retained. |
| Topic | Admin-only official topic create/update/delete and registration review; serializable registration review transaction and audit log; private student-proposal detail protection; Active Category state, admin status endpoint and at-least-one-active-category validation; Admin assigns/reassigns an approved Lecturer as Supervisor and reassignment audit. |
| Progress | Blocked task cannot be reopened by the assignee; Supervisor-only reopen endpoint; BlockedReason DTO; task Weight and weighted progress; separate GroupCompletionScore; Uncomplete state/reason/history; overdue no longer overwrites task state; Milestone deadline audit + notification without cascading to task deadlines. |
| Defense | Admin-only schedule management; personal role-filtered schedule endpoint; explicit AcademicYear/Semester; EndTime with a 20-minute default/backfill; same-day one-room and interval-overlap checks; three distinct Chairman/Reviewer/Supervisor roles; serializable slot assignment. |
| Grading | Only the original evaluator may update/delete their own unlocked grade; Admin locks; duplicate unversioned lock route removed; official score is one manually submitted 0–100 total, with no criterion aggregation; Pass is strictly greater than 40. |
| Statistics | School-wide dashboard, topic summary and PDF are Admin-only; Student report export is limited to Admin or the owning Student; shared six-field filter is applied to Dashboard, Topic Summary and PDF. |

## Remaining blockers before this PR can be marked Ready

1. Topic v1.2 group workflow is not implemented: `StudentGroup`, `GroupMember`, `Invited/Joined`, nullable `TopicRegistration.GroupId`, invitation acceptance, minimum two Joined members, group-level active registration, Leader-only cancellation.
2. Supervisor Assignment lifecycle is not implemented: `PendingAcceptance`, Lecturer Accept, Topic closing only after Accept, and cancellation returning the Topic to Published.
3. Progress still needs full Group Leader authority, one-assignee self-select workflow, Member Contribution and configurable Uncomplete deduction. Supervisor replacement currently reassigns the Topic's SupervisorId and preserves Topic-linked project data, but does not yet model assignment history as a dedicated SupervisorAssignment entity.
4. Defense still needs a persisted `DefenseDay` aggregate/unique room-per-day constraint, schedule window rules relative to Supervisor Accept, and explicit 15+5 session breakdown. Current same-day room and overlap validation is service-enforced in a serializable transaction.
5. Grading still needs per-Student grade records for group registrations and explicit Absent/0/Fail outcomes; the legacy single-Student TopicRegistration model does not yet support multi-student groups.
6. Statistics export to XLSX/CSV, export history, and dedicated Lecturer-own-groups/Student-self-statistics APIs remain to be implemented.
7. Full runtime role-based smoke tests and browser-based FE–BE verification remain outstanding. CI does not replace these acceptance tests.

## Database migrations added in this hardening branch

- `20261121100000_AddAuthenticationLockoutFields`
- `20261121110000_AddCategoryActiveFlag`
- `20261121120000_AddProjectTaskWeight`
- `20261121130000_AddDefenseAcademicPeriod`
- `20261121140000_AddDefenseSlotEndTime`

Legacy defense slots are backfilled to EndTime = ScheduledTime + 20 minutes. Apply migrations only to a separate test database after backing it up; this branch has not been applied to the developer's local database.

## Validation

CI runs on this branch must complete after the latest commit. Earlier green runs validate only the commit SHA stated in each run, not later commits. Do not mark this PR Ready or merge it until the blockers above have been resolved and role-based runtime acceptance tests pass.
