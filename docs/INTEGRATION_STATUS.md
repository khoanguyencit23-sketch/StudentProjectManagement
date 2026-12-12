# CPMS – Four-Phase Integration Status

The current ZIP is a **four-phase integration candidate**, assembled selectively from Phase 1 Fix 1, Phase 2 Implemented, Phase 3 Fix 3 and Phase 4 Fixed 2.

It preserves the existing .NET 8 / EF Core / SQL Server and React + Vite architecture. See [`INTEGRATION_MERGE_REPORT.md`](./INTEGRATION_MERGE_REPORT.md) for the exact source selection, merged behavior, migration chronology, verification commands and outstanding requirement gaps.

## Current status

| Area | Integration status | Verification |
|---|---|---|
| Authentication & Authorization | Phase 1 changes restored and combined with Phase 2/4 user model | Static review only |
| Topic & Student Group | Group/Topic services retained and membership locking added | Static review only |
| Progress Management | Phase 3 services/UI/tests integrated with GroupId/GroupMembers membership | Unit tests still need machine verification |
| Defense Schedule & Evaluation | Phase 4 services/UI retained; cross-committee same-day room/overlap rules included | Static review only |
| Statistics & Reporting | Admin/Lecturer/Student role-scoped endpoints included; report export history and Excel/CSV remain outstanding | Static review only |
| EF Core migrations | Added migrations sequenced and snapshot updated | Not applied to SQL Server |
| Frontend | Phase 1/3 screens integrated into Phase 2/4 shell | Vite build and ESLint not run |

## Important

- This is not yet a production-ready release. It is a merge candidate with explicitly documented gaps.
- The merged migration chain must be inspected and exercised on a disposable database copy before any shared database is updated.
- Do not replace the four original ZIP archives; they are the recovery points for each phase.
