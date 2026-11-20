# CPMS v1.2 remediation tracker

## Branch and safety

- Remediation branch: `fix/cpms-v12-business-rules-20261121`
- Source branch: `integration/cpms-six-modules-20261120`
- The source branch, PR #12, `main`, and `dev` are not modified by this remediation work.
- This tracker records code changes and the remaining cross-module work. A successful build alone is not acceptance of the EIU business rules.

## Implemented in the first remediation slice

| Area | Change | Notes |
|---|---|---|
| Statistics security | School-wide dashboard, topic summary and global PDF report require Admin. Student PDF route is restricted to Admin/Student and a Student's requested StudentId is overwritten with the authenticated JWT user ID. | Prevents Student/Lecturer access to global data and StudentId spoofing. |
| Defense read authorization | Committee list/detail results are scoped by role. Admin sees all; Lecturer sees committees where they are Chairman/Reviewer or supervise a scheduled topic; Student sees only their own scheduled slots. | Committee details no longer disclose unrelated Student slots to a Student. Chairman/Reviewer role values are currently the strings used by the committee model. |
| Topic proposal confidentiality | Direct topic lookup checks ownership, selected Supervisor or attached registration for private Student Proposals (Admin remains allowed). | GroupMember visibility must be extended after Group entities are introduced. |
| Topic registration review | The review endpoint is Admin-only, consistent with Topic Management v1.2. | The old review state machine and transaction model still need replacement by group registration + supervisor assignment. |

## Remaining mandatory work

### Account & Auth
- Implemented on the remediation branch: purpose-scoped OTP lockout for five minutes after five invalid attempts; resend cooldown remains independently configured at 60 seconds.
- Implemented on the remediation branch: separate Email/Password failed-login counter and five-minute lock after five consecutive wrong passwords. Successful Google sign-in does not modify the counter.
- Audit every logging/console path and redact credentials, tokens, OTPs and password hashes.
- Verify SMTP delivery in a configured environment for registration OTP, password recovery/setup OTP and account approval/rejection notifications.

### Topic Management v1.2
- Introduce StudentGroup/GroupMember with Invited/Joined states and enforce Approved + single active group membership.
- Change TopicRegistration to a single registration request with nullable GroupId; do not duplicate registration rows for members.
- Introduce SupervisorAssignment with PendingAcceptance and Lecturer Accept; only Accept closes a Topic.
- Add Group Leader cancellation before Accept; cancel pending assignment and reopen/publish the Topic atomically.
- Make Approve/Accept/Cancel serializable and atomic, re-read state inside the transaction, persist AuditLog in the same transaction, and add database uniqueness/concurrency constraints.
- Add Category IsActive and enforce at least one active category for a topic/proposal; preserve already-used categories as Inactive instead of deleting.
- Add Lecturer Proposal and Request Revision flows. Private proposal reads must include authorized Joined group members when groups exist.

### Progress Management
- Partially implemented: backend and Lecturer UI now enforce exactly one assignee per Task. Member self-select for unassigned tasks awaits the Group/Task lifecycle design.
- Partially implemented: Student can report Blocked with a reason and cannot reopen a Blocked task; Supervisor/Admin can reopen with history. Group Leader authorization awaits the GroupMember model.
- Partially implemented: optional Task Weight and weighted Milestone/Group Progress are implemented; null weights are treated as equal. No Weight means equal weighting.
- Keep Group Completion Score separate: max(0, 100 - current Uncomplete task count).
- Add Uncomplete with mandatory reason and history; make the per-task personal contribution penalty a configurable System Setting (no hardcoded policy amount).
- Add Supervisor reassignment while retaining the same Milestones, Tasks, History and Feedback records; revoke former Supervisor write access.
- Record old/new Milestone deadline in immutable history and notify group members without mutating Task deadlines.

### Defense Schedule
- Add DefenseDay with one room per date and Admin-controlled creation/publication.
- Add per-group committee assignments enforcing three distinct lecturers: Chairman, Reviewer, Supervisor; Supervisor must match the accepted Supervisor assignment.
- Store slot EndTime or duration and reject interval overlaps; default duration is 20 minutes.
- Implement the 1-month-from-Supervisor-Accept eligibility and approximately 14-day planned defense rule.
- Add `GET /api/DefenseSchedule/my` and filter Lecturer results to supervised groups plus Chairman/Reviewer slots.
- Publish student-facing schedules only after Admin publication; do not expose unpublished schedules.

### Grading & Statistics
- Migrate official grading to a single 0–100 score per StudentId; remove criteria-derived totals from the official flow.
- Enforce one grade per student/evaluator, evaluator role derived from the assigned committee and self-only edit/delete before Admin lock.
- Implement Absent = 0 / Fail; final average only after all three grades are locked; Pass only when average > 40.
- Add one shared StatisticsFilter for academicYear, semester, defenseDate, supervisorId, topicId and categoryId across dashboard/report/export.
- Preserve historical rows across Closed/Archived/Dissolved states; do not use current active-state filters to erase historical aggregates.
- Add Admin XLSX/PDF/CSV exports and export history; Lecturer scoped statistics; Student self-only statistics and PDF export.

## Validation still required

- Backend build and unit tests on this branch.
- SQL Server migration test from an empty database and an upgraded copy of the previous integration schema.
- Role-based API integration tests for Admin/Lecturer/Student and private Student Proposal access.
- Runtime smoke tests against the frontend and backend. Do not apply the migration to a developer's primary database before backup and separate approval.
