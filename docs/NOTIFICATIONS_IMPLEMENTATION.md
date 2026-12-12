# CPMS In-App Notifications

## Scope

Notifications are persisted in SQL Server and are scoped to the authenticated recipient. The client no longer uses hard-coded demo notification records.

## Database

The `Notifications` table is introduced by migration:

```powershell
dotnet ef database update --project .\src\StudentProjectManagement --startup-project .\src\StudentProjectManagement
```

Important fields:

- `RecipientUserId`: notification owner; derived only by backend when reading or mutating the inbox.
- `Title`, `Message`, `Category`: notification content and UI grouping.
- `TargetUrl`: optional internal application route authored by backend event handlers.
- `RelatedEntityType`, `RelatedEntityId`: optional reference to the source business record.
- `IsRead`, `ReadAt`: read receipt.
- `IsDeleted`: soft-delete flag.

## API

All endpoints require an authenticated account allowed by the `ApprovedAccount` policy. The API never accepts a recipient user ID from the client.

| Method | Route | Description |
|---|---|---|
| GET | `/api/v1/Notifications` | Current user's inbox and summary counts; newest 100 items |
| PATCH | `/api/v1/Notifications/{id}/read` | Mark one owned notification as read |
| PATCH | `/api/v1/Notifications/read-all` | Mark all current user's unread notifications as read |
| DELETE | `/api/v1/Notifications/{id}` | Soft-delete one owned notification |

A notification ID belonging to another user is treated as not found, preventing users from probing or mutating another inbox.

## Business events currently producing notifications

- Group invitation sent to a student; invitation accepted or declined by the invitee.
- Group topic application submitted and reviewed by Admin.
- Admin assigns a Supervisor to an approved registration; the assigned Lecturer is notified.
- The assigned Lecturer accepts; members of the Student group are notified that the Supervisor is confirmed.
- Student group topic proposal approved, rejected, or returned for revision.
- Milestone created or materially updated for an approved topic.
- Submission approved or returned for revision by its Supervisor/Admin.
- Defense slot assigned, completed, or cancelled.
- Student/Lecturer account approved by Admin.

Notification records are queued on the same scoped `ApplicationDbContext` as the business operation and persisted by the same `SaveChangesAsync` call. This avoids a business action succeeding while its notification write silently uses a separate database context.

## Frontend behavior

Opening `/student/notifications` issues `GET /api/v1/Notifications`. Opening an unread item issues `PATCH /api/v1/Notifications/{id}/read` before navigating to its internal target route. The page also supports mark-all-read, soft delete, refresh, and All/Unread filters.

The list is fetched when the page opens; this implementation is persisted polling-on-entry, not SignalR or push notifications.
