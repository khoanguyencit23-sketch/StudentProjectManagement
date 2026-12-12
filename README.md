# CPMS – Student Project Management System

<p align="center">
  <strong>CSW 306 · Group 4</strong><br>
  Hệ thống quản lý đồ án tốt nghiệp
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 8">
  <img src="https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?logo=dotnet&logoColor=white" alt="ASP.NET Core Web API">
  <img src="https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=20232A" alt="React 19">
  <img src="https://img.shields.io/badge/Vite-8-646CFF?logo=vite&logoColor=white" alt="Vite 8">
  <img src="https://img.shields.io/badge/SQL%20Server-Database-CC2927?logo=microsoftsqlserver&logoColor=white" alt="SQL Server">
</p>

CPMS (*Graduation Project Management System*) được xây dựng nhằm số hóa toàn bộ quy trình thực hiện đồ án tại trường đại học. Hệ thống thay thế việc quản lý rời rạc qua email và bảng tính bằng một nguồn dữ liệu đồng bộ duy nhất cho **Sinh viên (Student)**, **Giảng viên (Lecturer)** và **Giáo vụ / Quản trị viên (Academic Affairs Staff / Admin)**.

---

## Mục lục

- [1. Thành viên nhóm và phân công module](#1-thành-viên-nhóm-và-phân-công-module)
- [2. Công nghệ sử dụng](#2-công-nghệ-sử-dụng)
- [3. Kiến trúc và cấu trúc thư mục](#3-kiến-trúc-và-cấu-trúc-thư-mục)
- [4. Các chức năng chính theo module](#4-các-chức-năng-chính-theo-module)
- [5. Hướng dẫn cài đặt và chạy dự án](#5-hướng-dẫn-cài-đặt-và-chạy-dự-án)
  - [5.1. Yêu cầu môi trường](#51-yêu-cầu-môi-trường)
  - [5.2. Clone repository và build lần đầu](#52-clone-repository-và-build-lần-đầu)
  - [5.3. Cấu hình Backend User Secrets](#53-cấu-hình-backend-user-secrets)
  - [5.4. Khởi tạo database](#54-khởi-tạo-database)
  - [5.5. Cấu hình frontend](#55-cấu-hình-frontend)
  - [5.6. Khởi động hệ thống](#56-khởi-động-hệ-thống)
  - [5.7. Build, test và cập nhật sau khi pull](#57-build-test-và-cập-nhật-sau-khi-pull)
- [6. Tổng quan API và quy chuẩn phản hồi](#6-tổng-quan-api-và-quy-chuẩn-phản-hồi)
- [7. Xử lý lỗi thường gặp](#7-xử-lý-lỗi-thường-gặp)
- [8. Quy trình làm việc nhóm trên Git và checklist](#8-quy-trình-làm-việc-nhóm-trên-git-và-checklist)

---

## 1. Thành viên nhóm và phân công module

| Thành viên | MSSV (IRN) | Vai trò / Module phụ trách |
|---|---:|---|
| **Nguyễn Đăng Khoa** *(Leader)* | 2331200156 | **Tài khoản & Xác thực**, **Thống kê & Báo cáo**; quản lý nhóm, Git, tích hợp và sửa lỗi hệ thống (*Integration & Bug Fixing*) |
| **Ngô Thị Kim Hoa** | 2331200148 | **Quản lý đề tài & Nhóm** (*Topic & Group Management*), thiết kế slide |
| **Nguyễn Thành Tiến** | 2331200116 | **Quản lý tiến độ** (*Progress Management*), viết báo cáo đồ án (*Project Report*) |
| **Nguyễn Minh Khang** | 2331200044 | **Quản lý lịch bảo vệ** (*Defense Schedule*) |
| **Huỳnh Tân Phú** | 2331200168 | **Chấm điểm & Đánh giá** (*Grading & Evaluation*) |
| **Nguyễn Trọng Hiếu** | 2331200026 | **Frontend** (*React SPA & UI/UX*), thiết kế slide |

---

## 2. Công nghệ sử dụng

### Backend

- **Framework:** ASP.NET Core 8 Web API (.NET 8 / C# 12).
- **ORM và Database:** Entity Framework Core 8 (8.0.32 – Code First), Microsoft SQL Server / SQL Server LocalDB.
- **Authentication và Security:**
  - `Microsoft.AspNetCore.Authentication.JwtBearer` 8.0.32 (JWT Access Token 15 phút + Refresh Token Rotation 7 ngày).
  - `BCrypt.Net-Next` 4.0.3 (hash mật khẩu một chiều).
  - `Google.Apis.Auth` 1.78.0 (đăng nhập Google OAuth2, kiểm tra email tổ chức `@eiu.edu.vn`).
  - Email OTP xác thực đăng ký và khôi phục mật khẩu (lưu dưới dạng HMAC hash).
- **Reporting và Export:** QuestPDF 2026.9.2 (xuất báo cáo PDF), OpenXML và CSV builder tích hợp trong `StatisticsService` (xuất `.xlsx`, `.csv`).
- **API Documentation:** Swagger UI (`Swashbuckle.AspNetCore` 6.6.2), hỗ trợ Bearer Token.

### Frontend

- **Framework và Tooling:** React 19, Vite 8, React Router, Axios.

### Testing và DevOps

- **Unit Testing:** xUnit 2.9.3, Moq 4.21.0, EF Core InMemory 8.0.11, `coverlet.collector` (178 test methods / 228 test cases).
- **CI/CD:** GitHub Actions (`.github/workflows/ci.yml`) chạy tự động trên SQL Server 2022 container.

---

## 3. Kiến trúc và cấu trúc thư mục

Backend áp dụng kiến trúc phân tầng **Controller → Service → Data / EF Core** trong project chính `StudentProjectManagement`, đi kèm project kiểm thử đơn vị `StudentProjectManagement.UnitTests` và ứng dụng giao diện client.

> **Lưu ý:** Nên clone repository vào đường dẫn ngắn, ví dụ `D:\CPMS`, để hạn chế lỗi Windows liên quan đến độ dài đường dẫn.

```text
StudentProjectManagement/
├── .github/
│   └── workflows/
│       └── ci.yml                         # Pipeline CI: build, migrate và chạy test
├── client/                                # React 19 + Vite 8 SPA Frontend
│   ├── src/
│   │   └── services/
│   │       └── api.js                     # Axios API client
│   ├── .env.example                       # Mẫu biến môi trường Frontend
│   ├── .env.local                         # Cấu hình local (không commit lên Git)
│   ├── vite.config.js                     # Cấu hình Vite & Dev API Proxy
│   └── package.json
├── docs/                                  # Tài liệu đặc tả, báo cáo tích hợp & kiểm thử
├── src/
│   └── StudentProjectManagement/          # ASP.NET Core 8 Web API Project
│       ├── Authorization/                 # Policy & Requirement kiểm tra ApprovedAccount
│       ├── Controller/                    # 17 API Controllers kế thừa BaseApiController (/api/v1/...)
│       ├── Data/
│       │   ├── Configurations/             # Fluent API Entity Configurations
│       │   ├── Migrations/                 # 21 EF Core Migrations & ModelSnapshot
│       │   ├── ApplicationDbContext.cs     # DbContext, Global Soft-Delete Filter & Audit Fields
│       │   └── DbSeeder.cs                 # Roles, EIU domain, Topic categories & Bootstrap Admin
│       ├── DTOs/                           # Request/Response DTOs và Validation Attributes
│       ├── Models/                         # Entities kế thừa BaseEntity
│       ├── Properties/
│       │   └── launchSettings.json         # Cổng local: HTTPS 7180 / HTTP 5180
│       ├── Services/
│       │   ├── Helpers/                    # PdfDocumentBuilder.cs (QuestPDF)
│       │   ├── Interfaces/                 # Service Contracts phục vụ DI & Mocking
│       │   └── *.cs                        # Business Logic Services
│       ├── Program.cs                      # DI, JWT Auth, CORS, Swagger & Middleware
│       ├── appsettings.json                # Cấu hình mặc định (không chứa secrets)
│       └── StudentProjectManagement.csproj
├── tests/
│   └── StudentProjectManagement.UnitTests/ # xUnit + Moq + EF InMemory (228 test cases)
└── StudentProjectManagement.sln            # Solution chính
```

### Quy ước nền tảng dữ liệu

- **BaseEntity và Audit:** Mọi entity đều kế thừa `BaseEntity`, gồm `Id` (Guid), `CreatedAt`, `CreatedBy`, `UpdatedAt`, `UpdatedBy` và `IsDeleted`. `ApplicationDbContext` tự động điền thông tin audit khi lưu và chuyển thao tác xóa thành Soft Delete (`IsDeleted = true`) kèm Global Query Filter.
- **Optimistic Concurrency:** Các bảng `ProjectTasks` và `Milestones` sử dụng cột `RowVersion` để chống ghi đè dữ liệu đồng thời.
- **Phân quyền (RBAC và Policies):** Hệ thống có 3 vai trò chính: Admin (Academic Affairs Staff), Lecturer và Student. Các vai trò kết hợp với policy `ApprovedAccount` và `TokenVersion` để vô hiệu hóa token cũ khi đổi mật khẩu, đăng xuất hoặc thay đổi trạng thái phê duyệt.

---

## 4. Các chức năng chính theo module

### 4.1. Tài khoản và Xác thực (Account & Authentication)

- Đăng ký tài khoản bằng email trường (`@eiu.edu.vn`) qua mã OTP 6 chữ số hoặc đăng nhập Google OAuth2.
- Giáo vụ (Admin) duyệt hoặc từ chối tài khoản mới kèm lý do; khóa / mở khóa tài khoản; cơ chế khóa tạm thời 5 phút nếu nhập sai OTP hoặc mật khẩu quá 5 lần.
- Quản lý thông tin cá nhân, đổi / đặt lại mật khẩu qua OTP và làm mới token (Refresh Token Rotation).

### 4.2. Quản lý đề tài và Nhóm (Topic & Group Management)

- Duyệt danh mục đề tài có phân trang; tìm kiếm theo từ khóa, chuyên ngành, giảng viên hướng dẫn, trạng thái mở; lọc theo nhiều danh mục (OR logic).
- Giảng viên và sinh viên đề xuất đề tài (Proposal); Giáo vụ duyệt hoặc yêu cầu chỉnh sửa.
- Sinh viên tạo nhóm, mời thành viên, chuyển quyền nhóm trưởng và đăng ký đề tài; danh sách thành viên được khóa sau khi đăng ký được duyệt và giảng viên hướng dẫn xác nhận.

### 4.3. Quản lý tiến độ (Progress Management)

- Chia dự án thành các cột mốc (Proposal, Midterm, Final) và danh sách công việc (`ProjectTasks`).
- Mỗi task có tối đa một người thực hiện tại một thời điểm. Hệ thống hỗ trợ cập nhật phần trăm hoàn thành, đính kèm link minh chứng (HTTP / HTTPS), đánh dấu Completed, Uncomplete (kèm lý do), Blocked, theo dõi trễ hạn (Overdue) và phản hồi / trao đổi trên từng task.
- Nộp sản phẩm theo cột mốc (`Submissions`) để giảng viên hướng dẫn duyệt và ghi nhận lịch sử thay đổi (`ProgressHistories`).

### 4.4. Quản lý lịch bảo vệ (Defense Schedule Management)

- Thành lập hội đồng bảo vệ gồm đúng 3 giảng viên khác nhau (Chủ tịch, Thư ký, Ủy viên / GVHD).
- Phân bổ khung giờ bảo vệ 20 phút / nhóm trong một giao dịch (Serializable Transaction), kiểm tra xung đột phòng, hội đồng, giảng viên và sinh viên.
- Quản lý điểm danh bảo vệ của sinh viên trước và trong buổi hội đồng.

### 4.5. Chấm điểm và Đánh giá (Grading & Evaluation)

- Chấm điểm độc lập theo thang 100 từ 3 thành viên hội đồng (Chủ tịch, Thư ký, Ủy viên) cho từng sinh viên.
- Tự động xử lý trường hợp sinh viên vắng mặt nhận điểm 0 theo quy chế.
- Khóa bảng điểm cá nhân của từng giảng viên và khóa kết quả tổng hợp chung cuộc sau bảo vệ.

### 4.6. Thống kê và Báo cáo (Statistics & Reporting)

- Dashboard tổng hợp số liệu theo vai trò (Giáo vụ, Giảng viên, Sinh viên) và quản lý học kỳ (`AcademicPeriods`).
- Xuất báo cáo chính thức ra các định dạng Excel (`.xlsx`), PDF và CSV; lưu lịch sử xuất báo cáo (`ReportExportHistories`) để tải lại; cho phép sinh viên xuất phiếu kết quả cá nhân dạng PDF.

---

## 5. Hướng dẫn cài đặt và chạy dự án

**Phạm vi hướng dẫn:** Windows / PowerShell.

> **Lưu ý quan trọng:** Mỗi thành viên sử dụng một database LocalDB riêng trên máy cá nhân. Git chỉ lưu source code và EF Core migrations, không đồng bộ dữ liệu database, **.NET User Secrets** hoặc `client/.env.local`.

### 5.1. Yêu cầu môi trường (Prerequisites)

| Công cụ | Yêu cầu phiên bản | Lệnh kiểm tra (PowerShell) |
|---|---|---|
| Git | Git for Windows | `git --version` |
| .NET SDK | **.NET 8 SDK** (8.0.x, không chỉ Runtime) | `dotnet --list-sdks` |
| SQL Server | SQL Server LocalDB hoặc SQL Server Express / Developer | `sqllocaldb info` |
| Node.js và npm | **Node.js 20.19+**, **22.12+** hoặc **24+**; npm đi kèm | `node -v` và `npm -v` |
| SSMS / IDE | SSMS (khuyến nghị để xem DB), Visual Studio / VS Code | — |

Nếu LocalDB chưa khởi động, kiểm tra và khởi động bằng các lệnh sau:

```powershell
sqllocaldb info MSSQLLocalDB
sqllocaldb start MSSQLLocalDB
```

### 5.2. Clone repository và build lần đầu

Clone vào thư mục có **đường dẫn ngắn** (khuyến nghị `D:\CPMS` hoặc `C:\CPMS`) để tránh lỗi Windows về độ dài đường dẫn (`SNI.dll` / `path too long`).

```powershell
git clone <REPOSITORY_URL> D:\CPMS
Set-Location D:\CPMS

# Chuyển sang đúng branch tích hợp của nhóm (không tự giả định là main)
git fetch origin
git switch <TEAM_BRANCH>
git pull
```

Khai báo biến đường dẫn dùng lại trong phiên PowerShell hiện tại và kiểm tra build trước khi tạo database:

```powershell
$backend = ".\src\StudentProjectManagement\StudentProjectManagement.csproj"
$solution = ".\StudentProjectManagement.sln"

dotnet restore $solution
dotnet build $solution -c Release
```

### 5.3. Cấu hình Backend User Secrets

Backend không tự đọc file `.env` mà sử dụng **.NET User Secrets**. Project đã khai báo sẵn `UserSecretsId`, vì vậy không cần chạy `dotnet user-secrets init`.

#### Bước 1. Cấu hình Connection String riêng cho máy cá nhân

Thay `YOUR_INITIALS` bằng ký hiệu viết tắt của bạn.

```powershell
# Dùng SQL Server LocalDB (khuyến nghị)
$connection = "Server=(localdb)\MSSQLLocalDB;Database=StudentProjectManagementDb_Local_YOUR_INITIALS;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connection --project $backend
```

Hoặc sử dụng SQL Server Express:

```powershell
$connection = "Server=.\SQLEXPRESS;Database=StudentProjectManagementDb_Local_YOUR_INITIALS;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

#### Bước 2. Sinh khóa bảo mật `Jwt:SecretKey` và `Otp:HashKey`

Mỗi key cần tối thiểu **32 UTF-8 bytes**. Giữ `Otp:HashKey` ổn định, không tạo lại mỗi lần chạy.

```powershell
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$jwtBytes = New-Object byte[] 48
$otpBytes = New-Object byte[] 48
$rng.GetBytes($jwtBytes)
$rng.GetBytes($otpBytes)
$jwtKey = [Convert]::ToBase64String($jwtBytes)
$otpKey = [Convert]::ToBase64String($otpBytes)
$rng.Dispose()

dotnet user-secrets set "Jwt:SecretKey" $jwtKey --project $backend
dotnet user-secrets set "Otp:HashKey" $otpKey --project $backend

Remove-Variable jwtBytes, otpBytes, jwtKey, otpKey, rng
```

#### Bước 3. Cấu hình tài khoản Bootstrap Admin đầu tiên

- `DbSeeder` chỉ tạo Admin khi có đủ 3 giá trị: `FullName`, `Email` (kết thúc chính xác bằng `@eiu.edu.vn`) và `Password` (tối thiểu 12 ký tự, gồm chữ hoa, chữ thường và số).
- Không có mật khẩu demo dùng chung tự tạo trên database mới. `admin@spm.local` và `admin@cpms.local` chỉ là ngoại lệ đăng nhập Development nếu bản ghi Admin đã tồn tại sẵn trong DB.

```powershell
dotnet user-secrets set "BootstrapAdmin:FullName" "CPMS Local Administrator" --project $backend
dotnet user-secrets set "BootstrapAdmin:Email" "YOUR_ADMIN_EMAIL@eiu.edu.vn" --project $backend
dotnet user-secrets set "BootstrapAdmin:Password" "REPLACE_WITH_A_STRONG_PASSWORD" --project $backend
```

#### Bước 4. Cấu hình tích hợp tùy chọn (SMTP và Google Sign-In)

**SMTP** – dùng để gửi email OTP đăng ký và đặt lại mật khẩu. Backend vẫn chạy bình thường nếu bỏ qua cấu hình này.

```powershell
dotnet user-secrets set "Email:Smtp:Host" "YOUR_SMTP_HOST" --project $backend
dotnet user-secrets set "Email:Smtp:Port" "587" --project $backend
dotnet user-secrets set "Email:Smtp:EnableSsl" "true" --project $backend
dotnet user-secrets set "Email:Smtp:UserName" "YOUR_SMTP_USERNAME" --project $backend
dotnet user-secrets set "Email:Smtp:Password" "YOUR_SMTP_PASSWORD_OR_APP_PASSWORD" --project $backend
dotnet user-secrets set "Email:Smtp:FromEmail" "YOUR_VERIFIED_SENDER_EMAIL" --project $backend
```

**Google OAuth2** – tùy chọn, yêu cầu Web Client ID cho origin `http://localhost:5173` và tài khoản Google `@eiu.edu.vn`.

```powershell
dotnet user-secrets set "Google:ClientId" "YOUR_GOOGLE_WEB_CLIENT_ID" --project $backend
```

#### Bước 5. Kiểm tra User Secrets

Không chia sẻ kết quả của lệnh này trên các kênh công khai.

```powershell
dotnet user-secrets list --project $backend
```

### 5.4. Khởi tạo database (EF Core Migrations)

Project hiện đặt `Database:ApplyMigrationsOnStartup = false`, vì vậy cần chạy migration thủ công trước khi khởi động API.

```powershell
# Cài đặt dotnet-ef phiên bản 8.0.32
dotnet tool install --global dotnet-ef --version 8.0.32

# Nếu đã cài phiên bản khác, cập nhật bằng lệnh:
# dotnet tool update --global dotnet-ef --version 8.0.32

# Kiểm tra danh sách migrations và cập nhật database
dotnet ef migrations list --project $backend --startup-project $backend
dotnet ef database update --project $backend --startup-project $backend
```

**Kết quả mong đợi:** quá trình kết thúc bằng `Done.` và migration mới nhất không còn trạng thái `Pending`.

### 5.5. Cấu hình frontend (Vite Proxy)

Từ thư mục gốc của repository, sao chép file cấu hình mẫu:

```powershell
Copy-Item .\client\.env.example .\client\.env.local
```

Đảm bảo nội dung `client/.env.local` có cấu hình Vite Proxy như sau:

```dotenv
VITE_API_BASE_URL=
VITE_DEV_API_PROXY_TARGET=https://localhost:7180
VITE_GOOGLE_CLIENT_ID=
```

**Cơ chế Vite Proxy:** để trống `VITE_API_BASE_URL` khi chạy local để Vite tự động chuyển tiếp request `/api/v1/...` từ `http://localhost:5173` sang ASP.NET Core tại `https://localhost:7180`, tránh phát sinh lỗi CORS. Trong DevTools → Network, URL request hiển thị `localhost:5173` là hành vi bình thường của proxy.

Cài đặt dependencies cho frontend:

```powershell
Set-Location .\client
npm ci
```

### 5.6. Khởi động toàn bộ hệ thống

**Bước 1. Tin cậy chứng chỉ HTTPS local** (chạy một lần trên máy phát triển nếu trình duyệt cảnh báo):

```powershell
dotnet dev-certs https --trust
```

**Bước 2. Terminal 1 – Chạy Backend API** (tại thư mục gốc `D:\CPMS`):

```powershell
dotnet run --project .\src\StudentProjectManagement\StudentProjectManagement.csproj
```

Backend cung cấp các địa chỉ sau:

- Swagger UI: <https://localhost:7180/swagger>
- Backend HTTP: <http://localhost:5180>

**Bước 3. Terminal 2 – Chạy frontend** (tại `D:\CPMS\client`):

```powershell
npm run dev
```

Giao diện web: <http://localhost:5173>. Đăng nhập bằng tài khoản Bootstrap Admin đã cấu hình ở bước 5.3.

### 5.7. Build, test và cập nhật sau khi pull

**Kiểm tra Backend** (từ thư mục gốc repository):

```powershell
dotnet restore $solution
dotnet build $solution -c Release
dotnet test $solution -c Release
```

**Kiểm tra Frontend** (từ thư mục `client`):

```powershell
npm run lint
npm run test:contracts
npm run build
```

**Khi pull code có migration mới** (không cần xóa database cũ):

```powershell
git pull
dotnet restore $solution
dotnet ef database update --project $backend --startup-project $backend
```

---

## 6. Tổng quan API và quy chuẩn phản hồi

Tất cả endpoint đều được đánh phiên bản dưới tiền tố `/api/v1`.

| Nhóm chức năng | Base Route | Các endpoint tiêu biểu |
|---|---|---|
| **Auth & Account** | `/api/v1/Auth`, `/api/v1/Account`, `/api/v1/AdminAccount` | `register/send-otp`, `register/verify`, `login`, `google`, `refresh`, `logout`, `password/reset`, `me`, `pending`, `{id}/approval` |
| **Topics & Groups** | `/api/v1/Topic`, `/api/v1/Groups`, `/api/v1/SupervisorAssignments` | Danh mục đề tài, đề xuất đề tài, tạo nhóm, lời mời, đăng ký đề tài, phân công và xác nhận GVHD |
| **Progress & Submissions** | `/api/v1/Milestones`, `/api/v1/Tasks`, `/api/v1/Submissions` | Tạo milestone / task, nhận task, cập nhật tiến độ, Uncomplete, Blocked, feedback, nộp bài và duyệt bài |
| **Defense & Grading** | `/api/v1/DefenseSchedule`, `/api/v1/Grading` | Tạo hội đồng 3 giảng viên, xếp slot 20 phút, điểm danh, nhập điểm, khóa điểm và khóa kết quả cuối |
| **Statistics & System** | `/api/v1/Statistics`, `/api/v1/Notifications` | Dashboard theo vai trò, quản lý học kỳ, xuất báo cáo (xlsx / pdf / csv), lịch sử xuất báo cáo, thông báo |

### Định dạng response chuẩn (`ApiResponse<T>`)

Mọi phản hồi thành công hoặc thất bại đều sử dụng chung cấu trúc envelope để frontend xử lý thống nhất:

```json
{
  "success": true,
  "code": "SUCCESS",
  "message": "Operation completed successfully.",
  "data": {},
  "error": null,
  "timestamp": "2026-11-23T08:00:00+07:00"
}
```

- Các lỗi xác thực dữ liệu đầu vào trả về HTTP `400` với mã `VALIDATION_ERROR`.
- Các xung đột trạng thái nghiệp vụ (trùng lịch bảo vệ, vượt quá slot đề tài, sửa điểm đã khóa...) trả về HTTP `409`.

---

## 7. Xử lý lỗi thường gặp (Troubleshooting)

| Hiện tượng / Thông báo lỗi | Nguyên nhân | Cách khắc phục |
|---|---|---|
| `dotnet ef is not recognized` | Chưa cài EF CLI hoặc PATH chưa cập nhật | Cài / cập nhật `dotnet-ef` phiên bản `8.0.32`, sau đó mở lại cửa sổ PowerShell mới. |
| `Jwt:SecretKey` / `Otp:HashKey` nhỏ hơn 32 UTF-8 bytes | Thiếu key hoặc chuỗi quá ngắn | Sinh key ngẫu nhiên ≥ 32 bytes qua PowerShell và lưu vào User Secrets. |
| `Cannot connect to SQL Server` / error 40 | Sai tên instance hoặc LocalDB chưa chạy | Chạy `sqllocaldb start MSSQLLocalDB` và kiểm tra `ConnectionStrings:DefaultConnection`. |
| `SNI.dll` / `filename or extension is too long` | Thư mục clone nằm quá sâu trên Windows | Di chuyển / clone lại project vào đường dẫn ngắn như `D:\CPMS` hoặc `C:\CPMS`. |
| Database does not exist / no tables | Chưa áp dụng migration vào database hiện tại | Chạy `dotnet ef database update --project $backend --startup-project $backend`. |
| `BootstrapAdmin configuration error` | Thiếu một trong ba trường, sai đuôi `@eiu.edu.vn` hoặc mật khẩu yếu | Cấu hình đủ `FullName`, `Email` (`@eiu.edu.vn`) và `Password` (≥ 12 ký tự, gồm chữ hoa / chữ thường / số). |
| Frontend gọi API trả về `404` từ `localhost:5173` | Vite Proxy chưa cấu hình đúng hoặc chưa restart Vite | Để trống `VITE_API_BASE_URL`, đặt `VITE_DEV_API_PROXY_TARGET=https://localhost:7180` và chạy lại `npm run dev`. |
| Lỗi CORS trên trình duyệt | Gọi thẳng cổng Backend thay vì qua Vite Proxy | Sử dụng Vite Proxy mặc định hoặc thêm origin vào `Cors:AllowedOrigins`. |

---

## 8. Quy trình làm việc nhóm trên Git và checklist

### Quy tắc Git

1. Không commit trực tiếp lên nhánh `main` hoặc nhánh tích hợp của nhóm (`<TEAM_BRANCH>`).
2. Mỗi thành viên phát triển tính năng trên nhánh riêng theo quy ước `feature/<ten-module>`.
3. Mọi thay đổi cấu trúc database phải được đóng gói thành **EF Core Migration** và commit kèm code; không sửa schema trực tiếp trên SSMS.
4. Không commit các tệp nhạy cảm hoặc tệp sinh ra khi build: User Secrets, `client/.env.local`, `.env`, `node_modules/`, `client/dist/`, `bin/`, `obj/`, hoặc file database `.mdf` / `.ldf`.
5. Trước khi tạo Pull Request, đảm bảo các lệnh `dotnet build`, `dotnet test` (Backend), `npm run lint`, `npm run test:contracts` và `npm run build` (Frontend) đều thành công với exit code `0`.

### Checklist hoàn tất cài đặt cho thành viên mới

- [ ] Đã cài đủ Git, .NET 8 SDK, SQL Server LocalDB / Express và Node.js (20.19+ / 22.12+ / 24+).
- [ ] Đã clone đúng branch nhóm yêu cầu vào thư mục đường dẫn ngắn (ví dụ `D:\CPMS`) và `dotnet build` thành công.
- [ ] Đã cấu hình `ConnectionStrings:DefaultConnection` riêng, `Jwt:SecretKey`, `Otp:HashKey` (≥ 32 bytes) và Bootstrap Admin (`@eiu.edu.vn`, mật khẩu ≥ 12 ký tự) trong User Secrets.
- [ ] Đã chạy `dotnet ef database update` thành công (migration mới nhất không còn `Pending`).
- [ ] Đã tạo `client/.env.local` với `VITE_API_BASE_URL=` (để trống) và `VITE_DEV_API_PROXY_TARGET=https://localhost:7180`.
- [ ] Đã chạy Backend (`https://localhost:7180/swagger`), Frontend (`http://localhost:5173`) và đăng nhập thành công bằng tài khoản Bootstrap Admin.

---

<p align="center">
  <sub>CPMS · Student Project Management System · CSW 306 · Group 4</sub>
</p>
