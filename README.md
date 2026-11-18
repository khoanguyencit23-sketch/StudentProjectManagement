# Student Project Management System (CPMS)

Dự án quản lý đồ án tốt nghiệp sinh viên (Capstone Project Management System - CPMS).
Kiến trúc Backend được tổ chức tinh gọn theo cấu trúc **một project ASP.NET Core Web API** (tương tự RestaurantManagement) với đầy đủ các module nghiệp vụ kết nối trực tiếp với Frontend React (Vite) và SQL Server.

---

## 1. Công nghệ & Nền tảng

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
