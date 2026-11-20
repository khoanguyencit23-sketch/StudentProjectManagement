# CPMS Business Rules

This document is the shared business-rule baseline for the six functional modules integrated into the consolidated CPMS backend. Rule IDs are stable references for code reviews, API tests, and future acceptance tests.

**Status meanings**
- **Enforced**: the rule is checked in the current application/service implementation on this branch.
- **Partially enforced**: the main path is checked, but one or more edge cases or workflows still need implementation/testing.
- **Not implemented**: recorded as a product rule, but the current data model/API does not enforce it yet.

## 1. Authentication & Authorization (AUTH)

| ID | Business rule | Status |
|---|---|---|
| BR-AUTH-01 | A user must authenticate with valid credentials; passwords are stored as BCrypt hashes and are never stored as plain text. | Enforced |
| BR-AUTH-02 | Access to protected academic modules requires an authenticated account that is email-verified, approved, and active through the `ApprovedAccount` policy. | Enforced |
| BR-AUTH-03 | Registration and password recovery use short-lived, purpose-specific OTP verification; an OTP is single-use and must not be accepted after expiry. | Enforced in the existing Auth/OTP implementation; requires provider-level integration tests |
| BR-AUTH-04 | Registration must use an active university and an active, verified university email domain. | Enforced |
| BR-AUTH-05 | New Student/Lecturer accounts remain pending approval until an authorized administrator approves them. | Enforced |
| BR-AUTH-06 | A user may perform only actions permitted by the server-side role and account policy; frontend route/menu visibility is not an authorization boundary. | Enforced at protected API endpoints; verify each new endpoint in role-based integration tests |
| BR-AUTH-07 | Refresh tokens are rotated and stored as hashes; password/token security events invalidate previous refresh sessions. | Enforced in the existing Auth implementation |

## 2. Topic Management (TOP)

| ID | Business rule | Status |
|---|---|---|
| BR-TOP-01 | Only an approved Lecturer/Admin may create a topic; an update/delete is allowed only to the assigned supervisor or Admin. | Enforced |
| BR-TOP-02 | A public topic list must not expose student-proposed topics while they are awaiting approval. | Enforced |
| BR-TOP-03 | A Student may apply only to an open topic with available capacity. | Enforced |
| BR-TOP-04 | A Student cannot have more than one approved topic registration; duplicate pending applications to the same topic are rejected. | Enforced |
| BR-TOP-05 | Approving a registration increments the topic's occupied slots; a full topic becomes Assigned. Rejection/reversion releases a slot. | Enforced transactionally |
| BR-TOP-06 | When a Student's application is approved, other pending applications from that Student are automatically rejected. | Enforced |
| BR-TOP-07 | A Student-proposed topic is created in PendingApproval and is not treated as a publicly open topic. | Enforced |
| BR-TOP-08 | Only the topic supervisor or Admin may review registrations for that topic. | Enforced |
| BR-TOP-09 | Topic categories are many-to-many. A category filter is OR-based; an update with CategoryIds=null preserves links, while an empty list removes all links. | Enforced on this branch |
| BR-TOP-10 | Category IDs submitted by a client must exist and must not contain duplicates. | Enforced on this branch |

## 3. Milestones & Project Progress (PROGRESS)

| ID | Business rule | Status |
|---|---|---|
| BR-PRO-01 | Only the assigned topic supervisor or Admin may create/update/delete milestones and create/reassign/review tasks. | Enforced |
| BR-PRO-02 | A milestone cannot be deleted after submissions exist or while tasks are attached. | Enforced on this branch |
| BR-PRO-03 | A task must belong to an existing milestone and have a non-empty title and a future deadline. | Enforced |
| BR-PRO-04 | Every task must have at least one assignee, at least one primary assignee, and every assignee must be an approved Student on that topic. | Enforced |
| BR-PRO-05 | Only a Student assigned to a task may update its progress. | Enforced |
| BR-PRO-06 | Student progress updates cannot directly set a task to Completed or SubmittedForReview; completion is a supervisor decision. | Enforced |
| BR-PRO-07 | A Blocked task must include a reason. Completion percentage must remain between 0 and 100. | Enforced |
| BR-PRO-08 | A progress update must include a non-empty, valid Base64 RowVersion from the last read; stale versions are rejected and the client must reload before retrying. | Enforced |
| BR-PRO-09 | A task can be submitted only at exactly 100% completion and only from ToDo, InProgress, or RevisionRequired; duplicate submission while awaiting review is rejected. | Enforced |
| BR-PRO-10 | Only a task in SubmittedForReview may be reviewed by its supervisor/Admin; requesting revision requires a non-empty comment. | Enforced |
| BR-PRO-11 | A milestone can be completed only when it contains at least one task and every task is Completed. | Enforced |
| BR-PRO-12 | Task creation, reassignment, progress changes, review, and feedback create progress-history records. | Enforced for implemented service actions |
| BR-PRO-13 | Progress and task/feedback details are visible only to Admin, the topic supervisor, or an approved member of that topic; task lists are restricted to tasks assigned to the current Student. | Enforced |

## 4. Submissions (SUB)

| ID | Business rule | Status |
|---|---|---|
| BR-SUB-01 | A submission URL must be a valid HTTP/HTTPS URL; the current module stores links, not uploaded file bytes. | Enforced |
| BR-SUB-02 | Only a Student with an Approved registration for the milestone's topic may submit. | Enforced |
| BR-SUB-03 | A submission or resubmission must be received no later than the milestone deadline. | Enforced |
| BR-SUB-04 | A Student may have only one submission record per milestone; resubmission updates that record. | Enforced by service/schema |
| BR-SUB-05 | An Approved submission is immutable to the Student. | Enforced |
| BR-SUB-06 | A Pending or Rejected submission may be resubmitted; the state returns to Pending and prior review fields are cleared. | Enforced |
| BR-SUB-07 | Only the topic supervisor or Admin may review a submission; a rejection must include review notes. | Enforced |

## 5. Grading & Evaluation (GRADE)

| ID | Business rule | Status |
|---|---|---|
| BR-GRADE-01 | A grade may be created only by the assigned topic supervisor, a member of the assigned defense committee, or Admin. | Enforced by service authorization checks |
| BR-GRADE-02 | EvaluationType is derived from trusted server-side assignment (Supervisor/Chairman/Reviewer); the client cannot choose its own evaluator role. | Enforced on this branch |
| BR-GRADE-03 | An evaluator may submit only one grade per topic registration; subsequent changes use update rather than duplicate creation. | Enforced |
| BR-GRADE-04 | A locked grade is final for that evaluator and cannot be edited or deleted through normal grading operations. | Enforced |
| BR-GRADE-05 | A final grade is available only when locked Supervisor, Chairman, and Reviewer grades all exist; the Supervisor grade must belong to the topic's actual Supervisor. FinalScore is the arithmetic mean of the three scores rounded to two decimals. | Enforced on this branch |
| BR-GRADE-06 | Dashboard/topic averages and student grade reports use locked, complete final grades only; incomplete evaluations are not counted as final grades. | Enforced on this branch |
| BR-GRADE-07 | Students may view only their own completed final result; evaluator-level grade details are restricted to the topic supervisor, the evaluator, assigned council members, or Admin. | Enforced on this branch; controller and service authorization tests added |
| BR-GRADE-08 | The final-score formula uses the detailed evaluation score produced by the grading service; criteria, weights, score bounds, and duplicate criteria IDs are validated server-side. | Enforced on this branch; boundary and weighted-calculation tests added |

## 6. Defense Schedule (DEFENSE)

| ID | Business rule | Status |
|---|---|---|
| BR-DEF-01 | Only a Lecturer/Admin may manage committees and defense slots. | Enforced |
| BR-DEF-02 | A committee's defense date must be in the future when it is created. | Enforced on this branch |
| BR-DEF-03 | Committee members must be distinct, active, email-verified, approved Lecturer/Admin accounts. | Enforced on this branch |
| BR-DEF-04 | Only an Approved topic registration may be scheduled, and it may have only one active (non-cancelled) defense slot. | Enforced |
| BR-DEF-05 | A slot must be in the future and on the committee's defense date. | Enforced on this branch |
| BR-DEF-06 | An active slot must not conflict at the same start time with another slot using the same room, the same committee, or the same Student. | Enforced |
| BR-DEF-07 | Slot status is limited to Scheduled, Completed, or Cancelled. Completed/Cancelled are terminal; use a new slot to reschedule. | Enforced on this branch |
| BR-DEF-08 | Defense slot duration and interval overlap are not yet enforced. The current consolidated schema stores ScheduledTime but has no EndTime/duration field; conflicts are checked at the exact start time only. | Not implemented |
| BR-DEF-09 | The alternate DefenseScheduleManagement project uses a different committee model and must not be merged wholesale into CPMS. | Architecture decision |

## Change control

Any change to an API, service, entity, migration, or frontend workflow that affects a rule above must:
1. Preserve the rule ID in the pull request description.
2. Add or update a unit/integration test for the affected rule.
3. Update this document if the rule's meaning or enforcement status changes.

## 7. v1.2 hardening overlay (2026-11-21)

The following overlay records the additional edge cases being addressed in `fix/cpms-v1.2-hardening-20261121`. It does not claim that the original v1.2 Group/Assignment requirements are complete.

| ID | Additional rule | Status on hardening branch |
|---|---|---|
| AUTH-EDGE-01 | Never log OTP values, plaintext passwords, password hashes or Google ID tokens. | No direct logging of these values found in the reviewed Auth paths; a full-repository logging audit remains required. |
| AUTH-EDGE-02 | Five failed password attempts lock password login for five minutes; password and OTP counters remain separate. | Implemented with persisted user lockout state; CI and runtime tests required. |
| AUTH-EDGE-03 | Five invalid OTP attempts lock only the matching purpose for five minutes. | Implemented with persisted purpose-specific lockout state; CI and runtime tests required. |
| TOP-EDGE-01 | Registration review by Admin uses a serializable transaction and writes AuditLog. | Implemented for the existing single-student registration flow. |
| TOP-EDGE-02 | At least one active Category must remain associated with each Topic. | Implemented in create/update and Category deactivation validation. |
| PRO-EDGE-01 | Blocked work cannot be reopened by its assignee; Supervisor must review and reopen. | Implemented as Supervisor-only unblock; Group Leader authority awaits Group model. |
| PRO-EDGE-02 | Milestone/Project progress uses task weights; completion score is independent of percentage progress. | Implemented; weights default to 1 (equal weighting). |
| PRO-EDGE-03 | Uncomplete is explicit and has a reason/history; the contribution deduction amount is configurable and is not hardcoded. | Uncomplete state/reason/history and GroupCompletionScore implemented; Member Contribution and deduction setting remain outstanding. |
| PRO-EDGE-04 | Changing a Milestone deadline must audit old/new values and notify members, without changing task deadlines. | Implemented for approved single-student registrations. |
| DEF-EDGE-01 | A defense slot lasts 20 minutes and same-day sessions cannot overlap or use different rooms. | Implemented in Admin slot assignment; DefenseDay database aggregate remains outstanding. |
| DEF-EDGE-02 | Committee roles are exactly Chairman, Reviewer and the Topic's Supervisor. | Implemented at slot assignment; verify committee lifecycle and runtime tests. |
| REP-EDGE-01 | Admin statistics/report filters are consistent across academicYear, semester, defenseDate, supervisorId, topicId and categoryId. | Implemented for Dashboard, Topic Summary and PDF; XLSX/CSV and export history remain outstanding. |
| GRADE-EDGE-01 | Official grade is one 0–100 total per evaluator; the completed average uses the three locked roles and Pass requires >40. | Implemented for current single-student registration structure. Group per-student and Absent results remain outstanding. |


## 8. Group Management and Supervisor Assignment (GROUP / ASSIGN)

The current hardening increment introduces the Group aggregate and invitation membership foundation. This does **not** mean Group-based TopicRegistration or SupervisorAssignment is complete.

| ID | Business rule | Status |
|---|---|---|
| BR-GROUP-01 | A Group has one designated Leader and membership records distinguish Leader from Member. | Enforced in Group entities and create-group service |
| BR-GROUP-02 | A new group is created with its Leader as the initial Joined member. | Enforced |
| BR-GROUP-03 | Only an active, approved, email-verified Student account may create a group, invite members, or respond to an invitation. | Enforced in service |
| BR-GROUP-04 | Only the current Leader may invite or remove members. The invited Student alone may accept or decline an invitation. | Enforced in service and API role policy |
| BR-GROUP-05 | Invitation lifecycle distinguishes Invited, Joined, Declined and Removed. | Enforced |
| BR-GROUP-06 | A Student may join only one active group. Serializable service transactions and a filtered unique SQL Server index protect the invariant. | Enforced at service and database layers; concurrency integration test remains required |
| BR-GROUP-07 | Only current joined members may view group details. | Enforced |
| BR-GROUP-08 | A group must have at least two Joined members before Topic registration; one active registration per group; registration cancellation belongs to Leader. | Not implemented; TopicRegistration is still single-Student and has no GroupId |
| BR-ASSIGN-01 | Admin approval creates a SupervisorAssignment in PendingAcceptance; the assigned Lecturer must Accept before Topic closes. | Not implemented |
| BR-ASSIGN-02 | Cancelling an unaccepted SupervisorAssignment restores the Topic to its open/published state and preserves the assignment audit history. | Not implemented |
| BR-ASSIGN-03 | Replacing an accepted SupervisorAssignment must use an explicit audited reassignment process; changing Topic.SupervisorId alone is not the assignment lifecycle. | Not implemented |

Group invitation and membership changes write AuditLog events. Group migration is `20261121150000_AddStudentGroups`. Existing single-Student TopicRegistration rows are unchanged by this increment.
