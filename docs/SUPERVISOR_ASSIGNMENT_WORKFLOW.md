# CPMS Topic Registration and Supervisor Assignment

## Workflow

This workflow applies to registration of an existing official topic. Student and Lecturer topic proposals remain separate and are reviewed in the Admin Proposals & Categories screen.

1. The Student Group Leader submits a topic registration. The backend records the authenticated applicant and the group.
2. Admin reviews the request from **Admin Portal → Topic Registrations**. Admin may Approve or Reject; a rejection requires a reason.
3. Once approved, Admin assigns one active and approved Lecturer. The registration remains Approved and the topic is not closed yet.
4. The assigned Lecturer sees the request at **Lecturer Portal → Supervisor Assignments**. The Lecturer can Accept only; there is no Reject action.
5. On Accept, the backend sets `Topic.SupervisorId`, sets the assignment to Accepted, closes the topic, locks the group, and queues a notification for group members.

## Authorization

- Admin alone may approve/reject a registration and assign a Lecturer.
- Only the Lecturer referenced by `SupervisorAssignment.LecturerId` may accept that pending assignment.
- A Lecturer cannot accept another Lecturer's assignment and cannot reject or cancel it.
- Admin assignment selection is limited to active, approved Lecturer accounts.
- A filtered unique index allows only one current PendingAcceptance/Accepted assignment per registration. Cancelled assignments remain as history and a replacement assignment may be created while the registration is still approved. An Accepted assignment is final.

## Data model

`SupervisorAssignment` stores `RegistrationId`, `LecturerId`, `AssignedByUserId`, `AssignedAt`, `AcceptedAt`, and `Status` (`PendingAcceptance`, `Accepted`, `Cancelled`). `Topic.SupervisorId` is nullable because a topic may have no actual Supervisor until the assigned Lecturer accepts. A preferred Supervisor on the Admin Topic form is optional and is not treated as the final Supervisor for a Student registration.

## Migration

Migration `20261121220000_AddSupervisorAssignmentWorkflow`:

- Alters `Topics.SupervisorId` to nullable.
- Creates `SupervisorAssignments` and its filtered unique/index constraints.
- Backfills existing approved registrations that already have a `Topics.SupervisorId` as accepted assignments, preserving existing supervised projects.
- Only backfilled accepted assignments close their topic and lock their group. Approved registrations with no existing Supervisor remain without an accepted assignment and can proceed through the Admin assignment UI.

Apply with:

```powershell
dotnet ef database update --project .\src\StudentProjectManagement --startup-project .\src\StudentProjectManagement
```

No database drop or manual `__EFMigrationsHistory` changes are required.

## API

| Method | Route | Access |
|---|---|---|
| `GET` | `/api/v1/Topic/applications` | Admin; Lecturer sees only applications for accepted supervised topics |
| `PUT` | `/api/v1/Topic/{topicId}/registrations/{registrationId}/status` | Admin |
| `POST` | `/api/v1/SupervisorAssignments/registrations/{registrationId}/assign` | Admin |
| `GET` | `/api/v1/SupervisorAssignments/mine` | Lecturer |
| `POST` | `/api/v1/SupervisorAssignments/{assignmentId}/accept` | Assigned Lecturer |

## Manual test checklist

1. As Student Group Leader, submit a registration for an official published topic.
2. As Admin, open **Topic Registrations**. Confirm the request appears under Pending.
3. Reject once with a reason; confirm the Student receives a status notification.
4. Submit a new registration (or use another pending registration), Approve it, then assign an active approved Lecturer.
5. Confirm the assignment appears in the Lecturer's **Supervisor Assignments** inbox and a notification is created.
6. Log in as a different Lecturer and verify the assignment cannot be accepted by that account.
7. Log in as the assigned Lecturer and Accept. Confirm `SupervisorAssignments.Status = 1`, `AcceptedAt` is set, `Topics.SupervisorId` references that Lecturer, `Topics.Status = Closed`, and the Student group is locked.
8. Confirm group members receive a notification and the topic is visible under the assigned Lecturer's supervised topics.
9. Verify an accepted assignment cannot be reassigned and Lecturer UI contains no Reject action.
