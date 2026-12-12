# Fix: Development local Admin authorization

## Problem

The login service already allowed the two existing local Admin identities in the Development environment (`admin@spm.local` and `admin@cpms.local`). However, `AccountAuthorizationHandler` still rejected every account whose email was not `@eiu.edu.vn`. Since the protected module controllers use the `ApprovedAccount` policy, login succeeded but calls to Topics, Proposals, Reports, Pending Approvals, Defense, Projects, Departments, and System Settings were rejected during authorization.

The refresh-token path also enforced the EIU-only rule unconditionally, which would eventually interrupt a local Admin session after its access token expired.

## Changes

- Added `DevelopmentLocalAdminPolicy`, a shared check for the two exact pre-seeded local Admin email addresses.
- The check succeeds only when the host environment is `Development` and the matching database user actually has the `Admin` role.
- Reused that check in password login, ApprovedAccount authorization, and refresh-token validation.
- Kept approval status, account status, email verification, token-version, and database-role checks in force.
- EIU email rules remain unchanged for Production and for all other accounts.
- Added authorization tests for a valid Development local Admin, a local non-Admin account, and a local Admin under Production.

## Deployment

Replace the project source with this package or copy the changed files into the matching project paths. No database migration or SQL change is required. Sign out and sign back in after updating the API so that the client receives a fresh access/refresh-token pair.
