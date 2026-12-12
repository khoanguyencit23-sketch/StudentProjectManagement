# Group Leader Task Creation UI Fix

## Problem
Task creation was removed from the Lecturer progress panel in accordance with the CPMS rule that the Group Leader creates tasks. However, the creation form had not yet been added to the Student Task & Progress panel, leaving no UI path for creating tasks.

## Change
- The Student Task & Progress panel loads the current student's group via `GET /api/v1/Groups/me`.
- It shows the task creation section only when the current user is the Group Leader and the group's registered topic matches the currently approved topic.
- The form allows choosing a milestone, title, optional description, and deadline.
- It calls the existing `POST /api/v1/milestones/{milestoneId}/tasks` endpoint through `progressApi.createTask`.
- Tasks are created without an assignee so approved group members can select available tasks.
- The existing backend authorization remains authoritative: `TasksController` requires the Student role and `ProgressService.CreateTaskAsync` calls `EnsureGroupLeaderAsync`, which verifies that the current user leads the group with an approved registration for the topic.
- Lecturer task creation remains hidden; lecturers monitor, edit, reassign, provide feedback, and record Uncomplete decisions.

## Database
No model, schema, or migration change is required. The API and service-side Group Leader authorization already existed.
