# Student Project Management System (CPMS)

Dự án quản lý đồ án tốt nghiệp sinh viên (Capstone Project Management System - CPMS).
Kiến trúc Backend được tổ chức tinh gọn theo cấu trúc **một project ASP.NET Core Web API** (tương tự RestaurantManagement) với đầy đủ các module nghiệp vụ kết nối trực tiếp với Frontend React (Vite) và SQL Server.

---

## 1. Công nghệ & Nền tảng

<<<<<<< HEAD
- **Backend:** .NET 8 / ASP.NET Core Web API
- **ORM & Database:** Entity Framework Core 8, SQL Server / LocalDB
- **Xác thực & Phân quyền:** JWT Bearer (Token + Refresh Token rotation), BCrypt WorkFactor 12, Role-based (Admin, Lecturer, Student)
- **API Documentation:** Swagger / OpenAPI UI
- **Frontend:** React 18, Vite, React Router DOM, Axios Interceptors
- **Testing:** xUnit, Moq, Microsoft.EntityFrameworkCore.InMemory

---

## 2. Cấu trúc Project

```text
StudentProjectManagement/
├── src/
│   └── StudentProjectManagement/
│       ├── Controller/               # API Controllers (RESTful)
│       │   ├── AuthController.cs            # Login, Register, Refresh, Logout
│       │   ├── TopicController.cs           # Topics CRUD & Registrations
│       │   ├── MilestonesController.cs      # Milestones & Progress Tracking
│       │   ├── SubmissionsController.cs     # Student submissions & Lecturer reviews
│       │   ├── GradingController.cs         # Chấm điểm & Tiêu chí đánh giá
│       │   ├── DefenseScheduleController.cs # Hội đồng & Lịch bảo vệ đồ án
│       │   ├── StatisticsController.cs      # Dashboard thống kê tổng thể
│       │   └── AdminController.cs           # Quản trị tài khoản & người dùng
│       ├── Data/
│       │   ├── ApplicationDbContext.cs      # DbContext (Full entities & relationships)
│       │   ├── DbSeeder.cs                  # Seed dữ liệu mẫu cho Roles & Accounts
│       │   ├── Configurations/              # Fluent API Configurations cho từng entity
│       │   └── Migrations/                  # EF Core Migrations
│       ├── DTOs/
│       │   ├── Admin/, Auth/, Common/, Defense/, Grading/, Milestones/, Statistics/, Topics/
│       ├── Models/
│       │   ├── BaseEntity.cs                # Guid Id, CreatedAt/By, UpdatedAt/By, Soft Delete (IsDeleted)
│       │   ├── User.cs, Role.cs, UserRoleAssignment.cs
│       │   ├── Topic.cs, TopicRegistration.cs
│       │   ├── Milestone.cs, Submission.cs
│       │   ├── Grade.cs, EvaluationCriteria.cs, GradeDetail.cs
│       │   └── DefenseCommittee.cs, CommitteeMember.cs, DefenseSlot.cs
│       ├── Services/                        # Business logic layer
│       │   ├── Interfaces/                  # Service interfaces
│       │   └── AdminService.cs, AuthService.cs, CurrentUserService.cs, DefenseScheduleService.cs,
│       │       GradingService.cs, JwtTokenService.cs, MilestoneService.cs, StatisticsService.cs,
│       │       SubmissionService.cs, TopicService.cs
│       ├── Program.cs
│       └── appsettings.json
├── tests/
│   └── StudentProjectManagement.UnitTests/  # Unit tests cho các services
├── client/                                  # React 18 + Vite Frontend
│   ├── src/
│   │   ├── services/api.js                  # Axios client với JWT interceptor & API endpoints
│   │   ├── pages/
│   │   │   ├── auth/                        # Login, Register
│   │   │   ├── student/                     # Topics, Applications, Milestones, Submissions...
│   │   │   ├── lecturer/                    # Topics, Applications, Milestones, Submissions...
│   │   │   └── admin/                       # Dashboard, Users, Topics, Departments...
└── README.md
```

---

## 3. Danh sách Module & Tính năng hoàn chỉnh

| Module | Tính năng chính |
|---|---|
| **1. Authentication & Authorization** | Đăng ký tài khoản, đăng nhập, cấp Access Token (JWT) & Refresh Token, logout, phân quyền chặt chẽ theo 3 roles: `Admin`, `Lecturer`, `Student`. |
| **2. Topic Management** | Tạo, sửa, xóa, tìm kiếm/lọc đề tài đồ án; sinh viên nộp hồ sơ/nguyện vọng đăng ký; giảng viên duyệt/từ chối đăng ký kèm phản hồi. |
| **3. Milestones & Progress** | Quản lý các mốc tiến độ theo đề tài (Proposal, Midterm, Final); tính toán % hoàn thành của sinh viên theo thời gian thực; kiểm tra hạn nộp (overdue). |
| **4. Submissions** | Sinh viên nộp bài báo cáo qua URL (Google Drive/GitHub); giảng viên đánh giá, chấm duyệt (Approved/Rejected) và gửi nhận xét. |
| **5. Grading & Evaluation** | Quản lý tiêu chí đánh giá (Evaluation Criteria) với trọng số; giảng viên/hội đồng chấm điểm chi tiết hoặc chấm tổng thể; tự động quy đổi thang điểm 10. |
| **6. Defense Schedule** | Thiết lập hội đồng bảo vệ (Defense Committee); phân công thành viên hội đồng (Chủ tịch, Thư ký, Ủy viên); xếp lịch bảo vệ (Defense Slots) theo phòng và giờ. |
| **7. Statistics & Dashboard** | Thống kê số lượng sinh viên, giảng viên, đề tài mở/đã gán, tiến độ nộp bài, điểm trung bình; báo cáo tổng kết theo đề tài. |
| **8. Admin Management** | Quản trị danh sách người dùng toàn hệ thống; thêm/sửa thông tin, thay đổi vai trò (Role), kích hoạt hoặc vô hiệu hóa tài khoản. |

---

## 4. Tài khoản mẫu đăng nhập (Demo Accounts)

Hệ thống đã tích hợp sẵn Seeder tự động tạo các tài khoản mẫu khi chạy môi trường `Development`:

| Vai trò (Role) | Email | Mật khẩu | Quyền hạn |
|---|---|---|---|
| **Admin** | `admin@spm.local` | `Admin@12345` | Quản trị toàn hệ thống, người dùng, hội đồng, thống kê |
| **Lecturer** | `lecturer1@spm.local` | `Lecturer@12345` | Tạo đề tài, duyệt sinh viên, tạo mốc, chấm điểm, hội đồng |
| **Lecturer** | `lecturer2@spm.local` | `Lecturer@12345` | Giảng viên hướng dẫn / phản biện |
| **Student** | `student1@spm.local` | `Student@12345` | Đăng ký đề tài, theo dõi tiến độ, nộp bài, xem lịch bảo vệ |
| **Student** | `student2@spm.local` | `Student@12345` | Sinh viên thực hiện đồ án |

---

## 5. Hướng dẫn cài đặt & Chạy Demo

### Bước 1: Khởi động Backend ASP.NET Core
1. Mở terminal tại thư mục gốc:
   ```bash
   dotnet restore StudentProjectManagement.sln
   dotnet build StudentProjectManagement.sln
   ```
2. Cập nhật cơ sở dữ liệu SQL Server (nếu cần):
   ```bash
   dotnet ef database update --project src/StudentProjectManagement --startup-project src/StudentProjectManagement
   ```
3. Chạy Backend API:
   ```bash
   dotnet run --project src/StudentProjectManagement/StudentProjectManagement.csproj
   ```
4. Truy cập giao diện Swagger để kiểm tra toàn bộ API:
   👉 **`https://localhost:7142/swagger`** (hoặc port hiển thị trên terminal).

### Bước 2: Khởi động Frontend React
1. Mở một terminal mới:
   ```bash
   cd client
   npm install
   npm run dev
   ```
2. Truy cập ứng dụng tại:
   👉 **`http://localhost:5173`**

### Bước 3: Kiểm thử luồng nghiệp vụ
1. **Đăng nhập với vai trò Lecturer (`lecturer1@spm.local` / `Lecturer@12345`)**:
   - Vào mục **Manage Topics** tạo đề tài mới với số lượng slot.
2. **Đăng nhập với vai trò Student (`student1@spm.local` / `Student@12345`)**:
   - Vào **Browse Topics** tìm đề tài vừa tạo, bấm **Apply** và đính kèm link đề cương.
3. **Quay lại Lecturer**:
   - Vào **Student Applications** kiểm tra đơn đăng ký và bấm **Approve**.
4. **Kiểm tra Tiến độ & Chấm điểm**:
   - Tạo các mốc Milestones cho đề tài.
   - Sinh viên nộp bài tại mục **Submissions**.
   - Giảng viên chấm điểm tại API / giao diện Grading.
5. **Đăng nhập với vai trò Admin (`admin@spm.local` / `Admin@12345`)**:
   - Xem tổng quan các chỉ số tại **Dashboard Overview**.
   - Quản trị tài khoản tại **User Management**.

## Progress Management backend (FR-03)

The backend now includes task planning, assignees, progress updates, supervisor review, feedback, progress aggregation and immutable-by-API history records.

### API routes

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/v1/milestones/{milestoneId}/tasks` | Supervisor creates a task and assigns approved students |
| PUT | `/api/v1/tasks/{id}` | Supervisor updates task details, deadline and assignees |
| PATCH | `/api/v1/tasks/{id}/progress` | Assigned student updates status, percentage, result and evidence (requires `RowVersion`) |
| POST | `/api/v1/tasks/{id}/submit-review` | Assigned student submits a completed task for review |
| PATCH | `/api/v1/tasks/{id}/review` | Supervisor approves or requests revision with a comment |
| PATCH | `/api/v1/milestones/{milestoneId}/completion` | Supervisor confirms milestone completion after all tasks complete |
| GET | `/api/v1/projects/{topicId}/progress` | Project progress dashboard; in this repository `topicId` is the current project key |
| GET | `/api/v1/projects/{topicId}/progress-history` | Progress change history |
| POST | `/api/v1/tasks/{id}/feedback` | Supervisor sends feedback |
| POST | `/api/v1/tasks/{id}/feedback/replies` | Approved student replies to feedback |
| GET | `/api/v1/tasks/{id}/feedback` | View task feedback and replies |

### Status and data rules

- Task statuses: `ToDo`, `InProgress`, `SubmittedForReview`, `RevisionRequired`, `Completed`, `Blocked`.
- `IsOverdue` is calculated from the deadline and is not stored as a manually editable status.
- A task needs at least one approved student assignee and at least one main assignee.
- Only its assigned supervisor (or Admin) can plan/reassign/review tasks. A student can update only a task assigned to their own account.
- Students cannot mark a task `Completed`; the supervisor review action does that. A reason is mandatory for `Blocked`, and a comment is mandatory when requesting revision.
- Milestone progress and project progress are calculated from task completion percentages using equal task weights. Milestone status becomes `Completed` only when every task is completed.
- `RowVersion` provides optimistic concurrency detection. A stale update returns HTTP 409 rather than silently overwriting another update.
- Progress history is append-only through the API; there is no user-facing delete operation.

### Existing repository model limitations

The supplied source currently models an approved topic registration as an individual `StudentId`; it does not contain the `Project`, `Group`, or `GroupLeader` entities described in FR-03. To keep the new backend compatible with the existing schema, `topicId` is used as the project identifier and approved individual registrations are used for task assignment and access checks. Consequently, the current source cannot enforce a distinct Group Leader-only review submission, whole-group visibility, reassignment after a member leaves, supervisor handover, project-cancellation read-only mode, or group dissolution rules. Those require the group/project domain model to be added by the team before those FR-03 cases can be implemented accurately.

The repository also has no notification delivery infrastructure; this module records progress changes and feedback but does not yet send the FR-03 email/in-app notifications. Apply the new EF Core migration `20261120150000_AddProgressManagement` before using the endpoints.
=======
## Module Progress Management (Milestone / Task / Progress / Feedback)

Theo tài liệu *Business Rules – Progress Management v1.0*. Trong repo hiện tại `Topic` đóng vai trò Project,
nhóm = các `TopicRegistration` đã `Approved`; Supervisor = `Topic.SupervisorId`.

**12 API** (tiền tố `/api/v1` theo NFR-04):

| Controller | Method | Endpoint | Quyền |
|---|---|---|---|
| Milestone | GET | `/projects/{projectId}/milestones` | Supervisor, Leader, Member |
| Milestone | POST | `/projects/{projectId}/milestones` | Supervisor |
| Milestone | PUT | `/milestones/{id}` | Supervisor |
| Milestone | PATCH | `/milestones/{id}/completion` | Supervisor |
| Task | POST | `/milestones/{milestoneId}/tasks` | Supervisor |
| Task | PUT | `/tasks/{id}` | Supervisor |
| Task | PATCH | `/tasks/{id}/progress` | Thành viên được giao (Supervisor) |
| Task | POST | `/tasks/{id}/submit-review` | Group Leader (Supervisor) |
| Task | PATCH | `/tasks/{id}/review` | Supervisor |
| Progress | GET | `/projects/{projectId}/progress` | Supervisor, Leader, Member |
| Progress | GET | `/projects/{projectId}/progresshistory` | Supervisor, Leader, Member |
| TaskFeedback | POST | `/tasks/{id}/feedback` | Supervisor |

Điểm chính:

- **Phân quyền theo dự án** (`ProjectAccessService`): kiểm tra `ProjectId` + quan hệ thành viên, không chỉ Role. Admin được xem như Supervisor (override).
- **Task status:** `ToDo → InProgress ⇄ Blocked → SubmittedForReview → Completed | RevisionRequired → InProgress ...`. Thành viên chỉ đặt `InProgress`/`Blocked`; chỉ Supervisor xác nhận `Completed` (có thể xác nhận trực tiếp).
- **Overdue** không lưu DB: tính từ deadline và status (`IsOverdue`, danh sách quá hạn/sắp đến hạn trong dashboard).
- **Tiến độ** tự tính theo trọng số: `Σ(weight × %) / Σ weight` (mặc định weight = 1); người dùng không tự nhập % tổng.
- **Progress History** là append-only (không có API sửa/xóa); ghi cùng transaction với thay đổi, gồm trạng thái/tiến độ/deadline cũ và mới.
- **Đồng thời (EX-PRO-10):** `RowVersion` trên Milestone và Task; request PUT/PATCH phải gửi lại `rowVersion` đã đọc, nếu dữ liệu đã bị người khác sửa trả 409.
- **Chỉ đọc (EX-PRO-09):** Topic không ở trạng thái `OpenForRegistration`/`Assigned` thì không tạo/cập nhật được.
- **Minh chứng** chỉ là URL `http/https`.
- **Thông báo (mục 8):** phát qua `IProgressNotifier` (hiện chỉ ghi log), chưa có kênh in-app/email.

> Migration `AddProgressManagementModule` đã kèm trong repo. Sau khi pull, chạy `dotnet ef database update`.
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
