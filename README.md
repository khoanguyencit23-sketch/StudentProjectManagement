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
│       │   ├── DbSeeder.cs                  # Seed Roles, EIU (Development) và Bootstrap Admin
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

## 4. Khởi tạo tài khoản quản trị

Không còn mật khẩu demo cố định được lưu trong source. Seeder chỉ tạo tài khoản Admin đầu tiên khi đủ ba cấu hình `BootstrapAdmin` được cung cấp. Dùng User Secrets trong máy phát triển:

```bash
dotnet user-secrets set "BootstrapAdmin:FullName" "System Administrator" --project src/StudentProjectManagement
dotnet user-secrets set "BootstrapAdmin:Email" "admin@your-university.edu.vn" --project src/StudentProjectManagement
dotnet user-secrets set "BootstrapAdmin:Password" "REPLACE_WITH_A_STRONG_UNIQUE_PASSWORD" --project src/StudentProjectManagement
```

Password bootstrap phải có ít nhất 12 ký tự, gồm chữ hoa, chữ thường và chữ số. Sau khi tài khoản đã tồn tại, đổi mật khẩu bootstrap không thay đổi mật khẩu tài khoản đã tạo.

Môi trường Development tự seed trường Eastern International University với domain `eiu.edu.vn`. Production cần Admin đăng nhập và quản lý trường/domain ở **Admin Portal → Universities** trước khi mở đăng ký.

---

## 5. Google OAuth configuration

1. In Google Cloud Console, create an OAuth 2.0 Client ID of type **Web application**.
2. Add the frontend origin (for example `http://localhost:5173`) to Authorized JavaScript origins.
3. Add the backend origin only if your deployment flow requires it; this implementation sends a Google ID token from the browser to the API for server-side verification.
4. Set the same Web Client ID in both locations:
   - Backend User Secrets: `dotnet user-secrets set "Google:ClientId" "YOUR_WEB_CLIENT_ID" --project src/StudentProjectManagement`
   - Frontend `client/.env.local`: `VITE_GOOGLE_CLIENT_ID=YOUR_WEB_CLIENT_ID`
5. Restart the backend and Vite dev server after setting configuration. Never put a Google client secret in the frontend or commit real credentials.

The API endpoint is `POST /api/v1/Auth/google` with `{ "idToken": "..." }`. For a new Google identity, the API returns `requiresRegistration: true`; submit the same still-valid ID token with `universityId` and `requestedRole` (`Student` or `Lecturer`) to complete registration. The backend validates the ID token, verified email and exact active university domain. It stores the Google subject in `UserExternalLogins`; it does not store Google access tokens or ID tokens. New accounts are created as `Verified`, `Pending`, and `Active`, with no local password hash.

## 6. Hướng dẫn cài đặt và chạy project

### Cấu hình bắt buộc trước khi chạy Backend

ASP.NET Core không tự đọc file `.env`; dùng User Secrets hoặc biến môi trường. Không commit giá trị secret thật. Tạo các secret cục bộ:

```bash
dotnet user-secrets set "Jwt:SecretKey" "REPLACE_WITH_RANDOM_SECRET_AT_LEAST_32_UTF8_BYTES" --project src/StudentProjectManagement
dotnet user-secrets set "Otp:HashKey" "REPLACE_WITH_A_DIFFERENT_RANDOM_SECRET_AT_LEAST_32_UTF8_BYTES" --project src/StudentProjectManagement
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_SQL_SERVER_CONNECTION_STRING" --project src/StudentProjectManagement
```

Cấu hình SMTP nếu cần gửi OTP/email thật:

```bash
dotnet user-secrets set "Email:Smtp:Host" "YOUR_SMTP_HOST" --project src/StudentProjectManagement
dotnet user-secrets set "Email:Smtp:Port" "587" --project src/StudentProjectManagement
dotnet user-secrets set "Email:Smtp:EnableSsl" "true" --project src/StudentProjectManagement
dotnet user-secrets set "Email:Smtp:UserName" "YOUR_SMTP_USERNAME" --project src/StudentProjectManagement
dotnet user-secrets set "Email:Smtp:Password" "YOUR_SMTP_PASSWORD" --project src/StudentProjectManagement
dotnet user-secrets set "Email:Smtp:FromEmail" "no-reply@your-domain.example" --project src/StudentProjectManagement
```

Google Login cần cùng một Web Client ID ở Backend và Frontend (xem mục Google OAuth). Không cần Google credentials để chạy các unit tests không gọi Google.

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
