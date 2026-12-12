# Post-merge Verification – Phase 1–6

## Automated checks completed
| Check | Result | Notes |
|---|---|---|
| API/client route contract | PASS | 120 client calls ↔ 124 backend routes |
| Internal App navigation | PASS | 34 links resolve to 42 registered routes |
| Portal route uniqueness | PASS | No duplicate nested portal routes |
| Role/session static checks | PASS | Lecturer-only portal, Lecturer Defense read-only, refresh queue/session expiry |
| Phase 1–4 source preservation | PASS | Auth, Group, Topic, Progress, Defense and Grading core files retained from fixed Phase 1–4 base |
| Migration ordering | PASS (static) | Phase 5 migration ordered after Phase 1–4 final migration `20261121120000` |
| Environment secret exclusion | PASS | No `.env` runtime file copied; only `.env.example` files retained |

## Checks not executable here
- `dotnet build StudentProjectManagement.sln --configuration Release`: not run; .NET SDK is not installed in the build container.
- `dotnet test StudentProjectManagement.sln --configuration Release`: not run for the same reason.
- `npm run build` / `npm run lint`: not run; npm dependencies are not installed in this offline environment.
- SQL Server migration apply/rollback: not run; no SQL Server instance is available.

## Required local commands (Windows PowerShell)
```powershell
# From repository root
 dotnet clean .\StudentProjectManagement.sln --configuration Release
 dotnet build .\StudentProjectManagement.sln --configuration Release
 dotnet test .\StudentProjectManagement.sln --configuration Release

# Frontend
 cd client
 npm ci
 npm run test:contracts
 npm run build
 npm run lint
 cd ..

# Database (after backup and against a staging database first)
 dotnet ef database update --project .\src\StudentProjectManagement\StudentProjectManagement.csproj --startup-project .\src\StudentProjectManagement\StudentProjectManagement.csproj
```

## Business-rule follow-up still required
Statistics & Reporting v1.1 needs further completion for Proposal type/status metrics, Topic-by-Category metrics, detailed Task status/Overdue statistics, Defense state/attendance metrics, and score min/max/distribution. The contribution deduction for Uncomplete tasks also remains unspecified in the approved Progress rules and must not be guessed.
