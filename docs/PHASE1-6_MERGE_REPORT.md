# CPMS Phase 1–6 – Merge Report

## Kết quả
Đã hợp nhất có chọn lọc Phase 5 (Statistics & Reporting) và Phase 6 (frontend/session/API contract hardening) lên nền `StudentProjectManagement-Phase1-4-Candidate-Fixed-ProgressService.zip`.

## Quy tắc bảo toàn
- Giữ nguyên Authentication/Authorization, EIU-only policy, User lockout, Google login độc lập, Group/GroupMember/GroupInvitation, Topic workflows, Progress Management, Defense Schedule và per-student Grading của Phase 1–4.
- Giữ fix compile `ProjectMember.FullName` trong `ProgressService.cs`.
- Không nhập `UniversitiesController`, University management UI/API, `.env` hay thay đổi đa trường từ Phase 5/6 vì trái phạm vi Account & Authentication v1.
- Không thay thế toàn bộ `api.js`: giữ các API client Group/Progress/Topic hiện có, chỉ hợp nhất refresh interceptor và Stats API.

## Thành phần Phase 5 được thêm
- StatisticsController/StatisticsService/IStatisticsService.
- DTOs Dashboard, Topic Summary, Filter, Academic Period, Report.
- Models AcademicPeriod và ReportExportHistory.
- Admin Reports page, Admin dashboard, scoped Lecturer dashboard, Student personal dashboard/PDF.
- Unit tests cho StatisticsService.

## Thành phần Phase 6 được thêm
- Session-expiry event handler và route guard Lecturer-only.
- Refresh queue reject/session clearing khi refresh token thất bại.
- Lecturer read-only Defense Schedule page và navigation.
- `client/scripts/verify-api-contract.mjs`, npm script `test:contracts`.

## Database migration
- Giữ toàn bộ migration và snapshot Phase 1–4.
- Thêm migration `20261121130000_Phase5StatisticsAndReporting` sau `20261121120000_AddApprovedGroupMembershipLock`.
- Hợp nhất AcademicPeriod/ReportExportHistory vào DbContext, snapshot và migration target model.

## Các kiểm tra thực hiện
- Đã chạy API contract verifier sau khi tích hợp (kết quả được ghi lại trong phần kiểm thử của gói bàn giao).
- Kiểm tra tĩnh rằng `ProgressService.cs` vẫn dùng `member.FullName` và không bị ghi đè bởi ZIP Phase 5.
- Kiểm tra tĩnh rằng các endpoint Student `/students/me/...`, Lecturer `/lecturer/me/...` và Admin global Stats tồn tại.
- Đã kiểm tra không có University management API/UI hoặc `.env` được nhập từ Phase 5.
- Chưa chạy được `dotnet build`/`dotnet test` trong container này do không có .NET SDK. Cần chạy trên Windows sau khi giải nén.
- Chưa chạy Vite build/ESLint do dependencies chưa được cài trong môi trường offline. Contract script là kiểm tra route/API tĩnh, không thay thế runtime tests.

## Known gaps còn lại theo 5 tài liệu nghiệp vụ
1. Statistics: cần bổ sung Proposal breakdown (Official vs Student, Pending/Approved/Rejected/RevisionRequested), Category statistics, Task status/Overdue metrics, Defense status/attendance counts, score min/max/distribution.
2. Contribution deduction cho Task Uncomplete: tài liệu chưa chốt mức trừ. Không tự đặt mức; cần quyết định nghiệp vụ hoặc cấu hình.
3. Cần kiểm thử tích hợp thực tế với SQL Server, refresh token rotation, tải file report, quyền Admin/Lecturer/Student và migration upgrade từ database Phase 1–4.

## Tác động remote
Đây là bản ZIP candidate trong môi trường làm việc. Không tạo branch, không push commit và không chỉnh sửa repository GitHub.
