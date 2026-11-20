# Thay đổi so với code gốc

Giữ nguyên cấu trúc gốc:
- route `api/[controller]`;
- tên controller và method (`GetAll`, `GetById`, `Create`, `Update`, `Delete`);
- controller nhận thẳng entity, trả `Ok(...)`, `BadRequest("...")`, `NotFound()`;
- inject thẳng `DefenseDBContext`, không thêm Service/Repository.

Các file tạm của nhóm (`Topic`, `TopicRegistration`, `TopicController`, `TopicRegistrationController`) không đụng tới.

## 1. Cấu trúc MỚI (chưa có trong code gốc)

### Thư mục mới
| Thư mục | Mục đích |
|---|---|
| `DTOs/` | Lớp request/response cho phần chấm điểm, đăng nhập, thay giảng viên. Không có entity tương ứng nên phải dùng lớp riêng, giống thư mục `DTOs/` trong bài mẫu Lab4. |
| `Helpers/` | `DefenseRules.cs` chứa các luật nghiệp vụ thuần (giờ chồng nhau, hội đồng đủ 3 người, tính điểm), dùng chung giữa các controller và để viết unit test. `UserClaims.cs` lấy UserId từ JWT. |
| `DefenseScheduleManagement.Tests/` | Project test xUnit + Moq + EF InMemory, gồm 3 tầng: `Helpers/` (unit), `Controllers/` (unit test controller), `Integration/` (integration). Tổng 144 test case, xem `TEST_CASES.md`. |

### File mới
| File | Mục đích |
|---|---|
| `Models/DefenseScore.cs` | Điểm của 1 giảng viên cho 1 sinh viên trong 1 phiên (thang 100) |
| `Controllers/DefenseEvaluationController.cs` | 6 endpoint chấm điểm, đúng đường dẫn trong đặc tả mục 5 (`/api/defense-schedules/...`). Đây là controller duy nhất không dùng `api/[controller]`, vì đặc tả quy định sẵn đường dẫn. |
| `Controllers/AuthController.cs` | **TẠM**: đăng ký, đăng nhập lấy JWT, Admin tạo tài khoản. Khi merge thì dùng bản Auth của nhóm. |
| `README.md`, `CHANGES.md`, `TEST_CASES.md`, `.gitignore` | Hướng dẫn chạy, danh sách thay đổi, danh mục test case, bỏ qua bin/obj khi push git |

### Endpoint mới trong controller có sẵn
| Endpoint | Luật |
|---|---|
| `GET /api/DefenseSchedule/my` | BR-DEF-11, 12: sinh viên và giảng viên xem lịch |
| `PATCH /api/DefenseSchedule/{id}/publish`, `/unpublish` | Công bố / hủy công bố lịch |
| `PATCH /api/CommitteeMember/{id}/replace` | BR-DEF-14: thay giảng viên vắng mặt |

### Trường mới trong model có sẵn
| Model | Thêm | Bỏ |
|---|---|---|
| `DefenseDay` | `Room` | `CommitteeId`, `Committee` (hội đồng chuyển sang từng lịch) |
| `DefenseCommittee` | `DefenseSchedules` | `DefenseDays` |
| `DefenseSchedule` | `CommitteeId`, `Committee`, `IsPublished`, `PublishedDate`, `IsResultLocked`, `LockedDate`, `Scores` | — |
| `User` (tạm) | `[JsonIgnore]` trên `Password` | — |

### Cấu hình mới
- `Program.cs`:
  - thêm JWT (`AddAuthentication().AddJwtBearer`, `UseAuthentication`);
  - Swagger có nút Authorize;
  - tự chạy migration và tạo tài khoản Admin đầu tiên;
  - nếu database không phải SQL Server (khi chạy integration test) thì dùng `EnsureCreated()` thay cho `Migrate()`;
  - cuối file thêm `public partial class Program { }` để project test dùng được `WebApplicationFactory<Program>` theo slide ch6.
- `appsettings.json`: thêm `JwtSettings`, `SeedAdmin`.
- `.csproj`: thêm `Microsoft.AspNetCore.Authentication.JwtBearer`, `Microsoft.EntityFrameworkCore.Tools`.

## 2. Thay đổi trong file có sẵn (chỉ thêm kiểm tra nghiệp vụ, không đổi cách viết)
- `DefenseDayController`:
  - bắt buộc nhập phòng;
  - không cho tạo trùng ngày;
  - đổi phòng thì cập nhật `Location` của các lịch trong ngày;
  - chỉ Admin được ghi.
- `DefenseCommitteeController`: chỉ Admin dùng; không cho xóa hội đồng đang gán cho lịch.
- `CommitteeMemberController`:
  - BR-DEF-01: đúng 3 người, 3 vai trò, không trùng vai trò;
  - BR-DEF-03: Supervisor phải là GVHD;
  - BR-DEF-06: không trùng giảng viên, không trùng giờ;
  - không cho sửa khi lịch đã công bố.
- `DefenseScheduleController`:
  - BR-DEF-08: không chồng giờ trong ngày;
  - BR-DEF-10: mỗi phiên 20 phút, tự tính giờ kết thúc;
  - BR-DEF-03: kiểm tra hội đồng gán cho lịch;
  - đề tài phải có sinh viên được duyệt;
  - cho phép lịch bù (BR-DEF-13);
  - không cho xóa lịch đã có điểm.
- `DefenseScheduleStudentController`:
  - sinh viên phải có đăng ký Approved đúng đề tài;
  - mỗi sinh viên chỉ thuộc 1 lịch;
  - dùng PUT để dời sinh viên vắng sang lịch bù (BR-DEF-13).
- `CommitteeMember.cs`: sửa ghi chú vai trò thành Chairman / Reviewer / Supervisor.
