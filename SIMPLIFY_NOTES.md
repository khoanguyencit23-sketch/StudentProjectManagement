# Simplify update notes

This archive is a working copy of the `dev` snapshot at commit `16c7458460fcd588fb4c383c8fcfd99c96e954e2`.

## Changes made

1. Removed the custom `GlobalExceptionMiddleware` and its registration from `Program.cs`.
2. Added a small `ExecuteAsync` helper to `BaseApiController` so controllers map common service exceptions to HTTP responses without repeating try/catch blocks in every action.
3. Updated Auth, Topic, Milestone, and Submission controllers to use the helper. Login/Refresh map authentication failures to 401; permission failures map to 403; not-found, validation, conflict, and unexpected errors map to 404, 400, 409, and 500.
4. Resolved Git conflict markers in `client/src/App.jsx`, `client/package.json`, and `client/package-lock.json`, keeping the `dev` side Axios dependency (`^1.20.0`).
5. Kept the four existing backend projects, current domain entities, migrations, React page/layout structure, and unit-test project.
6. Updated the README to document the simplified error-handling flow and current frontend authentication limitation.

## Intentionally not changed

- No Entity, database relationship, connection string, migration history, or business-service rule was intentionally changed.
- No GitHub branch was modified, pushed, or merged.
- No new architecture framework, CQRS, MediatR, repository abstraction, or additional `.csproj` was introduced.

## Validation status

- Archive source ref: `dev` snapshot, commit `16c7458460fcd588fb4c383c8fcfd99c96e954e2`.
- .NET build/test: not run in the packaging environment because the .NET SDK is not installed.
- `client/package.json` and `client/package-lock.json`: both parse as valid JSON and their root dependency declarations match.
- `npm ci`: not completed because package registry access timed out; an offline attempt confirmed at least one required package is not cached.
- `npm run build` / `npm run lint`: not run because dependencies could not be installed.
- .NET build/test: not run because the .NET SDK is not installed in the packaging environment.
- SQL Server runtime behavior and API endpoints were not exercised in this environment.

## Important frontend note

The Login and Register pages in the source snapshot are still presentation forms and do not yet complete the backend authentication flow. Frontend role route guards are therefore not enabled in this simplify pass. Backend authorization attributes remain in place; frontend authentication integration is a separate task.
