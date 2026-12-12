# Phase 2 – Topic Management & Student Group

This change set incrementally extends the existing .NET 8 / EF Core / SQL Server API and React client. It does not replace the project structure or rewrite unrelated modules.

## Delivered

### Student groups

- Added `StudentGroup`, `GroupMember`, and `GroupInvitation` entities and EF Core configurations.
- A student can belong to one active group at a time; creating a group makes its creator the initial Group Leader.
- The Group Leader can invite an active Student by university email or user ID. Invitations expire after 7 days.
- Invitees can accept or decline; accepting adds the student as a member and cancels their other pending invitations.
- Members can leave; the Group Leader can remove members and transfer leadership to an existing member. A Group Leader must transfer leadership before leaving.
- Group detail endpoints are restricted to current members. Responses after leaving/declining do not disclose the group's member list.

### Topic lifecycle and proposals

- Official topics can only be created by Admin, with an active Lecturer explicitly assigned as Supervisor.
- Lecturer proposals are submitted through a separate endpoint and remain pending until Admin review.
- Student proposals are owned by the student's group and submitted by its Group Leader. A group-based `TopicRegistration` is created in the same transaction.
- Admin can Approve, Reject, or Request Revision for either proposal type. A revision must be resubmitted by its owner through the revision endpoint.
- Proposal changes/deletion are blocked through the ordinary official-topic update/delete endpoints so those endpoints cannot bypass proposal review.
- Public topic catalogue results include published/open official and approved Lecturer topics, but do not expose Student Proposal records.
- Object-level access checks restrict Student Proposal detail to its group, the assigned Supervisor, or Admin.

### Categories and registrations

- Added `Category.IsActive` and Admin endpoints to list, create, activate, and deactivate categories.
- Every new/update proposal or official topic must have at least one active category. A category cannot be deactivated if that would leave a topic without an active category.
- Added nullable `TopicRegistration.GroupId`; `StudentId` remains populated with the submitting Group Leader for compatibility with existing consumers. New group-based code should use `GroupId` as the team relationship.
- Existing individual registrations are not rewritten or auto-converted to groups.

### Client and tests

- Added the Student Group page and API client methods.
- Added Admin proposal review and category management page.
- Updated Admin topic creation to assign a Supervisor, Lecturer topic submission to use the Lecturer Proposal workflow, and Student topic actions to work through the Group Leader.
- Added Student/Lecturer proposal status and revision UI.
- Added/updated focused Unit Test source for group creation/invitations/leadership, proposal access/workflow, category rules, and proposal endpoint guards.

## Main API routes

All routes are versioned under `/api/v1` and require an approved account unless noted otherwise.

| Method | Route | Access | Purpose |
|---|---|---|---|
| POST | `/Groups` | Student | Create group |
| GET | `/Groups/me` | Student | Get current group |
| GET | `/Groups/{groupId}` | Member | Get group details |
| POST | `/Groups/{groupId}/invitations` | Group Leader | Invite Student |
| GET | `/Groups/invitations/me` | Student | List incoming invitations |
| POST | `/Groups/invitations/{invitationId}/accept` | Invitee | Accept invitation |
| POST | `/Groups/invitations/{invitationId}/decline` | Invitee | Decline invitation |
| DELETE | `/Groups/{groupId}/members/{studentId}` | Leader or self | Remove member / leave |
| PUT | `/Groups/{groupId}/leader` | Group Leader | Transfer leadership |
| POST | `/Topic` | Admin | Create Official Topic |
| POST | `/Topic/lecturer-proposals` | Lecturer | Submit Lecturer Proposal |
| POST | `/Topic/propose` | Student Group Leader | Submit Student Proposal |
| GET | `/Topic/proposals/student/mine` | Student Group Leader | List own group proposals |
| GET | `/Topic/proposals/mine` | Lecturer | List own lecturer proposals |
| GET | `/Topic/proposals/pending` | Admin | List proposals awaiting review |
| PUT | `/Topic/proposals/{id}/review` | Admin | Approve / Reject / Request Revision |
| PUT | `/Topic/proposals/{id}/revision` | Proposal owner | Resubmit a revision |
| GET | `/Topic/categories/manage` | Admin | List all categories |
| POST | `/Topic/categories` | Admin | Create category |
| PUT | `/Topic/categories/{id}` | Admin | Rename/activate/deactivate category |

## Database migration

Migration added:

`20261121090000_AddStudentGroupsAndTopicProposalWorkflow`

Before applying to a real database, take a backup and validate on a staging database first. From the repository root:

```bash
dotnet ef migrations list \
  --project src/StudentProjectManagement/StudentProjectManagement.csproj \
  --startup-project src/StudentProjectManagement/StudentProjectManagement.csproj

dotnet ef database update \
  --project src/StudentProjectManagement/StudentProjectManagement.csproj \
  --startup-project src/StudentProjectManagement/StudentProjectManagement.csproj
```

The API connection string/environment variables must point to the intended database. Do not apply the migration to production before reviewing the generated SQL and taking a restorable backup.

## Local verification

```bash
dotnet test StudentProjectManagement.sln

cd client
npm ci
npm run build
npm run lint
```

The change set includes migration and test source, but those commands still need to be run in a development environment with the .NET 8 SDK and the project dependencies available.
