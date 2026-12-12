# Phase 1 – Authentication & Authorization

## Baseline and isolation

- Source snapshot: `integration/cpms-six-modules-20261120` uploaded as `StudentProjectManagement-integration-cpms-six-modules-20261120.zip` (source commit reported as `9fa6ef1`).
- Working branch: `feature/cpms-phase1-auth-authorization-20261121`.
- This is a local working branch created from the uploaded integration snapshot. It has not been pushed to GitHub; the connected GitHub identity did not have access to the private repository during this task.
- Application architecture and technology stack are retained: ASP.NET Core 8, EF Core 8, SQL Server, React, and Vite.

## Implemented requirements

### Institution and registration

- Version 1 uses Eastern International University and the exact `@eiu.edu.vn` email domain.
- Domain validation rejects subdomains, suffix lookalikes, malformed multiple-`@` addresses, and other domains.
- Registration no longer asks the user to select a university.
- Registration only accepts `Student` and `Lecturer`; it creates a `Verified`, `Pending`, `Active` account only after OTP verification.
- EIU configuration is seeded in every environment. The initial Admin account is created only from explicit `BootstrapAdmin` configuration and must use an EIU email.

### Independent authentication methods

- Google ID token, verified email, and exact EIU domain are validated on the backend.
- Google Login does not automatically link to a local account that has the same email.
- Existing legacy Google links on accounts with a local password are not accepted for Google sign-in; the account continues using Email/Password.
- Google-only accounts cannot set a local password through Password Setup, preventing an implicit link between the two authentication methods.
- Google ID tokens and Google passwords are not stored.

### OTP and login lockout

- OTPs are six digits, stored as keyed HMAC hashes, expire after five minutes, and are one-time use.
- Attempts are tracked independently by email and purpose. The fifth incorrect attempt invalidates the OTP and locks verification and resend for five minutes.
- Resend requires a minimum 60-second cooldown and replaces the previous OTP.
- Email/Password login is locked for five minutes after five consecutive incorrect attempts. Google failures do not affect this counter, and a lockout does not modify account approval/account status.
- Added persistence fields and indexes via migration `20261121090000_AddAuthenticationLockoutFields`.

### Authorization and Admin account management

- Authorization revalidates account status, email verification, EIU domain, token version, approval state, and current database role. The self-service profile returns both the originally requested role and the effective assigned role, so Admin reassignment is displayed correctly.
- Pending and Rejected accounts retain only their own account self-service access; module APIs require an Approved account.
- Admin review supports approval and rejection with mandatory rejection reason and records history/audit information. Initial submissions, resubmissions, approval/rejection and role changes are retained in account history. Rejected users retain the current session but it is restricted to self-service; approval invalidates old tokens so the user signs in again with the assigned role.
- Admin can update approved Student/Lecturer profile and role details; role changes revoke existing tokens and are recorded in account history and audit logs.
- Removed Version 1 APIs/UI for university/domain management, Admin self-creation, user deletion, and Admin lock/unlock operations.
- The general System Settings screen displays the fixed EIU institution name; the API rejects attempts to change it.

## API contract alignment

The account self-service contract uses the two documented routes only: `GET /api/v1/Account/me` and `PUT /api/v1/Account/me`. The PUT route updates the user's own name/department and, when the current approval state is Rejected, also resubmits the request as Pending. Approval/rejection is exposed through `GET /api/v1/AdminAccount/pending` and `PATCH /api/v1/AdminAccount/{id}/approval`; history is persisted internally and is not exposed through an extra read endpoint. The existing JWT `refresh` and `logout` routes are retained as session infrastructure because the current client depends on refresh-token rotation and revocation.

## Database update

From the repository root, after configuring `ConnectionStrings:DefaultConnection`, run:

```bash
dotnet ef database update --project src/StudentProjectManagement --startup-project src/StudentProjectManagement
```

Configure `Jwt:SecretKey`, `Otp:HashKey`, SMTP settings, optional Google Web Client ID, and `BootstrapAdmin` credentials using User Secrets or environment variables. Do not place production secrets in `appsettings.json` or commit them.

## Tests added or updated

- Exact institutional email domain validation.
- Email/Password login lockout after five consecutive failures.
- Registration OTP lockout and resend lockout behavior.
- Password OTP lockout and resend lockout behavior.
- Google account non-linking behavior, including legacy auto-linked local accounts.
- Authorization checks for Pending/Rejected/Approved states, current role, token version, and inactive accounts.

## Verification status and limitations

- `git diff --check` passed after edits.
- `appsettings.json` and `appsettings.Development.json` were parsed as valid JSON.
- The .NET SDK/CLI is not installed in the available environment, so `dotnet build` and unit tests could not be executed.
- Frontend dependencies could not be installed within the available execution window (`npm ci` timed out); Vite build and lint therefore remain unverified.
- This phase package contains source and migration changes, not build artifacts or a pre-migrated database.
