# Defense Schedule & Evaluation API

Module quản lý lịch bảo vệ, hội đồng và chấm điểm (theo `DefenseSchedule.pdf`, BR-DEF-01..09, BR-EVA-01..09).

## Chạy lần đầu

```bash
cd DefenseScheduleManagement
dotnet restore
dotnet ef migrations add InitialCreate     # cần: dotnet tool install --global dotnet-ef --version 8.*
dotnet run                                  # tự chạy migration + tạo tài khoản Admin
```

- Nếu đã có database `DefenseScheduleDb` cũ (tạo từ model trước), hãy xóa đi trước khi chạy: `dotnet ef database drop`.
- Tài khoản Admin mặc định: `admin@eiu.edu.vn` / `Admin@123` (đổi trong `appsettings.json` → `SeedAdmin`).
- Swagger: `http://localhost:5177/swagger` → bấm **Authorize**, dán token lấy từ `POST /api/auth/login`.

## Chạy test

```bash
cd ..
dotnet test DefenseScheduleManagement.Tests
```

Gồm 3 tầng (chi tiết từng test case trong `TEST_CASES.md`):
- `Helpers/`: unit test hàm thuần.
- `Controllers/`: unit test controller với EF InMemory.
- `Integration/`: integration test qua `WebApplicationFactory` + `HttpClient`, có JWT thật. Không cần SQL Server.

## Endpoint

Giữ nguyên route gốc `api/[controller]`; riêng 6 endpoint chấm điểm theo đúng đường dẫn trong PDF.

| Method | Endpoint | Role | Luật |
|---|---|---|---|
| POST | /api/Auth/register, /api/Auth/login | Public | (TẠM – phần của nhóm) |
| POST | /api/Auth/users | Admin | Tạo Lecturer/Admin |
| GET/POST/PUT/DELETE | /api/DefenseDay | GET: đã đăng nhập; ghi: Admin | BR-DEF-07, 08 |
| GET/POST/PUT/DELETE | /api/DefenseCommittee | Admin | BR-DEF-02 |
| GET/POST/PUT/DELETE | /api/CommitteeMember | Admin | BR-DEF-01, 03, 06 |
| PATCH | /api/CommitteeMember/{id}/replace | Admin | BR-DEF-14: thay giảng viên vắng mặt (giữ vai trò) |
| GET/POST/PUT/DELETE | /api/DefenseSchedule | Admin (GET {id}: người tham gia) | BR-DEF-03, 06, 08, 09, 10 (20 phút), 13 (lịch bù) |
| GET | /api/DefenseSchedule/my | Lecturer, Student | BR-DEF-11: SV xem đề tài + GVHD (lịch, phòng, hội đồng khi đã công bố); BR-DEF-12: GV xem danh sách nhóm mình hướng dẫn (thành viên, ngày, giờ, phòng) và vai trò của mình trong hội đồng từng nhóm |
| PATCH | /api/DefenseSchedule/{id}/publish, /unpublish | Admin | Công bố lịch |
| GET/POST/PUT/DELETE | /api/DefenseScheduleStudent | Admin | BR-DEF-09; PUT chuyển SV vắng sang lịch bù (BR-DEF-13) |
| GET | /api/defense-schedules/{id}/students/{studentId}/evaluation | Admin, Lecturer | BR-DEF-04, 05 |
| POST | /api/defense-schedules/{id}/students/{studentId}/scores | Lecturer | BR-EVA-01, 02, 03 |
| PUT | /api/defense-schedules/{id}/students/{studentId}/scores | Lecturer | BR-EVA-08 |
| GET | /api/defense-schedules/{id}/results | Admin, Lecturer, Student | BR-EVA-04, 05, 06 |
| GET | /api/defense-schedules/{id}/results/export | Admin, Lecturer | BR-EVA-07 |
| PATCH | /api/admin/defense-schedules/{id}/results/lock | Admin | BR-EVA-09 |

## Quy trình nghiệp vụ

1. Admin tạo hội đồng và thêm đủ 3 thành viên: Chairman, Reviewer, Supervisor.
2. Admin tạo ngày bảo vệ: ngày + phòng (1 ngày dùng 1 phòng, nhưng có thể có nhiều hội đồng).
3. Admin tạo lịch 20 phút cho từng nhóm (bỏ trống `endTime` thì tự tính) và chọn `committeeId` (hội đồng chấm nhóm đó). Supervisor của hội đồng phải là GVHD của nhóm (BR-DEF-03); nhiều nhóm cùng GVHD có thể dùng chung hội đồng. Một GV có thể là Supervisor nhóm này và Chairman/Reviewer nhóm khác, miễn không trùng giờ. Giờ các nhóm trong ngày không chồng nhau; `Location` tự lấy theo phòng của ngày.
4. Admin xếp sinh viên đã được duyệt đề tài vào lịch.
5. Admin công bố lịch → sinh viên / giảng viên xem bằng `/api/DefenseSchedule/my`. Sinh viên có đề tài Approved luôn thấy đề tài và GVHD; khi lịch đã công bố thì thấy thêm ngày, giờ, phòng và hội đồng chấm.
6. Trong phiên bảo vệ, mỗi giảng viên nhập độc lập 1 điểm (thang 100) cho từng sinh viên, không theo tiêu chí; đủ 3 điểm → hệ thống tự tính điểm trung bình. Giảng viên được sửa điểm của mình trước khi khóa.
7. Admin khóa kết quả → không ai sửa được nữa (không có phúc khảo); xuất phiếu CSV.

**Vắng mặt**
- Sinh viên vắng: Admin tạo lịch bù cùng đề tài (`POST /api/DefenseSchedule`), rồi chuyển sinh viên sang (`PUT /api/DefenseScheduleStudent/{id}`), làm trước khi khóa kết quả.
- Giảng viên vắng: `PATCH /api/CommitteeMember/{id}/replace` với `{ "lecturerId": ... }` khi giảng viên đó chưa nhập điểm.

## Ghi chú

- `User`, `Topic`, `TopicRegistration`, `AuthController`, `TopicController`, `TopicRegistrationController` là bản TẠM — khi merge thì dùng bản của nhóm (giữ tên khóa `UserId`, `TopicId` hoặc sửa lại cho khớp).
- BR-DEF-10 (thời lượng trình bày) bị thiếu nội dung trong PDF nên chưa cài đặt.
