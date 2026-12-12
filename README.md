**CPMS – Student Project Management System (CSW 306)**  
Hệ thống quản lý đồ án tốt nghiệp (**CPMS** – Graduation Project Management System) được xây dựng nhằm số hóa toàn bộ quy trình thực hiện đồ án tại trường đại học, thay thế việc quản lý rời rạc qua email và bảng tính bằng một nguồn dữ liệu đồng bộ duy nhất cho  **Sinh viên (Student)**,  **Giảng viên (Lecturer)** và  **Giáo vụ / Quản trị viên (Academic Affairs Staff / Admin)**.  
![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAnEAAAACCAYAAAA3pIp+AAAABmJLR0QA/wD/AP+gvaeTAAAACXBIWXMAAA7EAAAOxAGVKw4bAAAANklEQVR4nO3OMQ2AABAAsSNBCkJfFSqwwIgHRiywEZJWQZeZ2ao9AAD+4lyruzq+ngAA8Nr1AOH8BeZxN/IIAAAAAElFTkSuQmCC)  
**1. Thành viên nhóm & Phân công Module (Group 4)**  
| | | |  
|-|-|-|  
| *Thành viên* | **MSSV (IRN)** | *Vai trò / Module phụ trách* |   
| **Nguyễn Đăng Khoa***(Leader)* | 2331200156 | **Tài khoản & Xác thực**,  **Thống kê & Báo cáo**; Quản lý nhóm, Git, tích hợp & sửa lỗi hệ thống *(Integration & Bug Fixing)* |   
| **Ngô Thị Kim Hoa** | 2331200148 | **Quản lý đề tài & Nhóm***(Topic & Group Management)*, Thiết kế Slide |   
| **Nguyễn Thành Tiến** | 2331200116 | **Quản lý tiến độ***(Progress Management)*, Viết báo cáo đồ án  *(Project Report)* |   
| **Nguyễn Minh Khang** | 2331200044 | **Quản lý lịch bảo vệ***(Defense Schedule)* |   
| **Huỳnh Tân Phú** | 2331200168 | **Chấm điểm & Đánh giá***(Grading & Evaluation)* |   
| **Nguyễn Trọng Hiếu** | 2331200026 | **FrontEnd***(React SPA & UI/UX)*, Thiết kế Slide |   
   
![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAnEAAAACCAYAAAA3pIp+AAAABmJLR0QA/wD/AP+gvaeTAAAACXBIWXMAAA7EAAAOxAGVKw4bAAAAM0lEQVR4nO3OMQ0AIAwAwZKQ6kBqjSAOJywYYCIkd9OP36pqRMQMAAB+sfqJfLoBAMCN3NYoAzBA+QG0AAAAAElFTkSuQmCC)  
**2. Công nghệ sử dụng (Technology Stack)**  
**Backend**  
- Framework: ASP.NET Core 8 Web API (.NET 8 / C# 12)  
- ORM & Database: Entity Framework Core 8 (8.0.32 – Code First), Microsoft SQL Server / SQL Server LocalDB  
- Authentication & Security:  
  - Microsoft.AspNetCore.Authentication.JwtBearer 8.0.32 (JWT Access Token 15 phút + Refresh Token Rotation 7 ngày)  
  - BCrypt.Net-Next 4.0.3 (Hash mật khẩu một chiều)  
  - Google.Apis.Auth 1.78.0 (Đăng nhập Google OAuth2 kiểm tra email tổ chức @eiu.edu.vn)  
  - Email OTP xác thực đăng ký và khôi phục mật khẩu (lưu dạng HMAC hash)  
- Reporting & Export:QuestPDF 2026.9.2 (xuất báo cáo PDF), OpenXML & CSV builder tích hợp trong StatisticsService (xuất .xlsx, .csv)  
- API Documentation: Swagger UI (Swashbuckle.AspNetCore 6.6.2) hỗ trợ Bearer Token  
**Frontend**  
- Framework & Tooling: React 19, Vite 8, React Router, Axios  
**Testing & DevOps**  
- Unit Testing: xUnit 2.9.3, Moq 4.21.0, EF Core InMemory 8.0.11, coverlet.collector (178 test methods / 228 test cases)  
- CI/CD: GitHub Actions (.github/workflows/ci.yml) chạy tự động trên SQL Server 2022 container  
![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAnEAAAACCAYAAAA3pIp+AAAABmJLR0QA/wD/AP+gvaeTAAAACXBIWXMAAA7EAAAOxAGVKw4bAAAANklEQVR4nO3OMQ2AABAAsSNBCkLfFR7wwIgHRiywEZJWQZeZ2ao9AAD+4lyruzq+ngAA8Nr1AOIEBeX8aGZPAAAAAElFTkSuQmCC)  
**3. Kiến trúc & Cấu trúc thư mục (Architecture & Project Structure)**  
Hệ thống Backend áp dụng kiến trúc phân tầng (**Controller → Service → Data/EF Core**) nằm trong project chính StudentProjectManagement, đi kèm project kiểm thử đơn vị StudentProjectManagement.UnitTests và ứng dụng giao diện client.  
StudentProjectManagement/                   # Khuyến nghị clone vào đường dẫn ngắn (VD: D:\CPMS)  
 ├── .github/  
 │   └── workflows/  
 │       └── ci.yml                          # Pipeline CI tự động build, migrate & chạy test  
 ├── client/                                 # React 19 + Vite 8 SPA Frontend  
 │   ├── src/  
 │   │   └── services/  
 │   │       └── api.js                      # Axios API client  
 │   ├── .env.example                        # Mẫu biến môi trường Frontend  
 │   ├── .env.local                          # Cấu hình local (không commit lên Git)  
 │   ├── vite.config.js                      # Cấu hình Vite & Dev API Proxy  
 │   └── package.json  
 ├── docs/                                   # Tài liệu đặc tả, báo cáo tích hợp & kiểm thử  
 ├── src/  
 │   └── StudentProjectManagement/           # ASP.NET Core 8 Web API Project  
 │       ├── Authorization/                  # Policy & Requirement kiểm tra trạng thái tài khoản (ApprovedAccount)  
 │       ├── Controller/                     # 17 API Controllers kế thừa BaseApiController (/api/v1/...)  
 │       ├── Data/  
 │       │   ├── Configurations/             # Fluent API Entity Configurations (IEntityTypeConfiguration)  
 │       │   ├── Migrations/                 # 21 EF Core Migrations & ModelSnapshot  
 │       │   ├── ApplicationDbContext.cs     # DbContext, Global Soft-Delete Filter & Audit Fields  
 │       │   └── DbSeeder.cs                 # Khởi tạo Roles, EIU domain, Topic categories & Bootstrap Admin  
 │       ├── DTOs/                           # Request/Response DTOs theo từng module & Validation Attributes  
 │       ├── Models/                         # Entities kế thừa BaseEntity (Guid Id, Audit, IsDeleted, RowVersion)  
 │       ├── Properties/  
 │       │   └── launchSettings.json         # Cấu hình cổng chạy local (HTTPS 7180 / HTTP 5180)  
 │       ├── Services/  
 │       │   ├── Helpers/                    # PdfDocumentBuilder.cs (QuestPDF)  
 │       │   ├── Interfaces/                 # Service Contracts phục vụ DI & Mocking  
 │       │   └── *.cs                        # Business Logic Services (Auth, Topic, Progress, Defense, Grading, Statistics...)  
 │       ├── Program.cs                      # DI Container, JWT Auth, CORS, Swagger & Middleware  
 │       ├── appsettings.json                # Cấu hình mặc định (không chứa secrets)  
 │       └── StudentProjectManagement.csproj  
 ├── tests/  
 │   └── StudentProjectManagement.UnitTests/ # Bộ kiểm thử xUnit + Moq + EF InMemory (228 test cases)  
 └── StudentProjectManagement.sln            # Solution chính  
   
**Quy ước nền tảng dữ liệu**  
- BaseEntity & Audit: Mọi entity đều kế thừa BaseEntity gồm Id (Guid), CreatedAt, CreatedBy, UpdatedAt, UpdatedBy và IsDeleted. ApplicationDbContext tự động điền thông tin audit khi lưu và chuyển thao tác xóa thành Soft Delete (IsDeleted = true) kèm Global Query Filter.  
- Optimistic Concurrency: Các bảng ProjectTasks và Milestones sử dụng cột RowVersion để chống ghi đè dữ liệu đồng thời.  
- Phân quyền (RBAC & Policies): Hệ thống có 3 vai trò chính là Admin (Academic Affairs Staff), Lecturer và Student, kết hợp với policy ApprovedAccount và TokenVersion để vô hiệu hóa token cũ ngay khi đổi mật khẩu, đăng xuất hoặc thay đổi trạng thái phê duyệt.  
![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAnEAAAACCAYAAAA3pIp+AAAABmJLR0QA/wD/AP+gvaeTAAAACXBIWXMAAA7EAAAOxAGVKw4bAAAANUlEQVR4nO3OYQ1AABSAwY9JoICqL4Z8Ikiggn9mu0twy8wc1RkAAH9xbdVa7V9PAAB47X4A9CgEJQFjJ/EAAAAASUVORK5CYII=)  
**4. Các chức năng chính theo Module**  
1. **Tài khoản & Xác thực (Account & Authentication):**  
  - Đăng ký tài khoản bằng email trường (@eiu.edu.vn) qua mã OTP 6 chữ số hoặc đăng nhập Google OAuth2.  
  - Giáo vụ (Admin) duyệt hoặc từ chối tài khoản mới kèm lý do; khóa/mở khóa tài khoản; cơ chế khóa tạm thời 5 phút nếu nhập sai OTP hoặc mật khẩu quá 5 lần.  
  - Quản lý thông tin cá nhân, đổi/đặt lại mật khẩu qua OTP, làm mới token (Refresh Token Rotation).  
2. **Quản lý đề tài & Nhóm (Topic & Group Management):**  
  - Duyệt danh mục đề tài có phân trang, tìm kiếm theo từ khóa, chuyên ngành, giảng viên hướng dẫn, trạng thái mở và lọc theo nhiều danh mục (OR logic).  
  - Giảng viên và Sinh viên đề xuất đề tài (Proposal); Giáo vụ duyệt hoặc yêu cầu chỉnh sửa.  
  - Sinh viên tạo nhóm, mời thành viên, chuyển quyền nhóm trưởng và đăng ký đề tài; khóa danh sách thành viên sau khi đăng ký được duyệt và giảng viên hướng dẫn xác nhận.  
3. **Quản lý tiến độ (Progress Management):**  
  - Chia dự án thành các cột mốc (Proposal, Midterm, Final) và danh sách công việc (ProjectTasks).  
  - Mỗi task chỉ có tối đa một người thực hiện tại một thời điểm; hỗ trợ cập nhật phần trăm hoàn thành, đính kèm link minh chứng (http/https), đánh dấu Completed, Uncomplete (kèm lý do), Blocked, theo dõi trễ hạn (Overdue) và phản hồi/trao đổi trên từng task.  
  - Nộp sản phẩm theo cột mốc (Submissions) để giảng viên hướng dẫn duyệt và ghi nhận lịch sử thay đổi (ProgressHistories).  
4. **Quản lý lịch bảo vệ (Defense Schedule Management):**  
  - Thành lập hội đồng bảo vệ gồm đúng 3 giảng viên khác nhau (Chủ tịch, Thư ký, Ủy viên/GVHD).  
  - Phân bổ khung giờ bảo vệ 20 phút/nhóm trong một giao dịch (Serializable Transaction) kiểm tra xung đột phòng, hội đồng, giảng viên và sinh viên.  
  - Quản lý điểm danh bảo vệ của sinh viên trước và trong buổi hội đồng.  
5. **Chấm điểm & Đánh giá (Grading & Evaluation):**  
  - Chấm điểm độc lập theo thang 100 từ 3 thành viên hội đồng (Chủ tịch, Thư ký, Ủy viên) cho từng sinh viên.  
  - Tự động xử lý trường hợp sinh viên vắng mặt nhận điểm 0 theo quy chế.  
  - Khóa bảng điểm cá nhân của từng giảng viên và khóa kết quả tổng hợp chung cuộc sau bảo vệ.  
6. **Thống kê & Báo cáo (Statistics & Reporting):**  
  - Dashboard tổng hợp số liệu theo vai trò (Giáo vụ, Giảng viên, Sinh viên) và quản lý học kỳ (AcademicPeriods).  
  - Xuất báo cáo chính thức ra các định dạng Excel (**.xlsx**), PDF và CSV, lưu lịch sử xuất báo cáo (ReportExportHistories) để tải lại, và cho phép sinh viên xuất phiếu kết quả cá nhân dạng PDF.  
![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAnEAAAACCAYAAAA3pIp+AAAABmJLR0QA/wD/AP+gvaeTAAAACXBIWXMAAA7EAAAOxAGVKw4bAAAANUlEQVR4nO3OQQmAABRAsSd4NIGRTPXNaQBrWMGbCFuCLTOzV2cAAPzFvVZbdXw9AQDgtesBhZQEOYZGgUEAAAAASUVORK5CYII=)  
**5. Hướng dẫn cài đặt và chạy dự án (Local Setup – Windows / PowerShell)**  
*Lưu ý quan trọng:* * Mỗi thành viên sử dụng một database LocalDB riêng trên máy cá nhân. Git chỉ lưu source code và EF Core migrations, không đồng bộ dữ liệu database, * *.NET User Secrets* * hay * *client/.env.local* *.*  
**5.1. Yêu cầu môi trường (Prerequisites)**  
| | | |  
|-|-|-|  
| *Công cụ* | *Yêu cầu phiên bản* | *Lệnh kiểm tra (PowerShell)* |   
| **Git** | Git for Windows | git --version |   
| **.NET SDK** | **.NET 8 SDK** (8.0.x, không chỉ Runtime) | dotnet --list-sdks |   
| **SQL Server** | SQL Server LocalDB hoặc SQL Server Express/Developer | sqllocaldb info |   
| **Node.js & npm** | **Node.js ** **20.19+** ** hoặc ** **22.12+** ** (hoặc ** **24+** **)** & npm đi kèm | node -v và npm -v |   
| **SSMS / IDE** | SSMS (khuyến nghị xem DB), Visual Studio / VS Code | — |   
   
- Nếu LocalDB chưa khởi động, chạy:  
- sqllocaldb info MSSQLLocalDB  
 sqllocaldb start MSSQLLocalDB  
   
**5.2. Clone repository & Build lần đầu**  
Clone vào thư mục có **đường dẫn ngắn** (khuyến nghị D:\CPMS hoặc C:\CPMS) để tránh lỗi Windows về độ dài đường dẫn (SNI.dll / path too long):  
git clone <REPOSITORY_URL> D:\CPMS  
 Set-Location D:\CPMS  
   
 # Chuyển sang đúng branch tích hợp của nhóm (không tự giả định là main)  
 git fetch origin  
 git switch <TEAM_BRANCH>  
 git pull  
   
Khai báo biến đường dẫn dùng lại trong phiên PowerShell hiện tại và kiểm tra build trước khi tạo database:  
$backend = ".\src\StudentProjectManagement\StudentProjectManagement.csproj"  
 $solution = ".\StudentProjectManagement.sln"  
   
 dotnet restore $solution  
 dotnet build $solution -c Release  
   
**5.3. Cấu hình Backend User Secrets**  
Backend không tự đọc file .env mà sử dụng .NET User Secrets (project đã khai báo sẵn UserSecretsId, không cần chạy dotnet user-secrets init).  
1. **Cấu hình Connection String riêng cho máy cá nhân** (thay YOUR_INITIALS bằng ký hiệu viết tắt của bạn):  
2. # Dùng SQL Server LocalDB (khuyến nghị):  
 $connection = "Server=(localdb)\MSSQLLocalDB;Database=StudentProjectManagementDb_Local_YOUR_INITIALS;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"  
 dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connection --project $backend  
   
 # Hoặc nếu dùng SQL Server Express:  
 # $connection = "Server=.\SQLEXPRESS;Database=StudentProjectManagementDb_Local_YOUR_INITIALS;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"  
   
3. **Sinh khóa bảo mật ** **Jwt:SecretKey** ** và ** **Otp:HashKey** (tối thiểu  **32 UTF-8 bytes** mỗi key; giữ Otp:HashKey ổn định, không tạo lại mỗi lần chạy):  
4. $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()  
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
   
5. **Cấu hình tài khoản Bootstrap Admin đầu tiên:**  
  - DbSeeder chỉ tạo Admin khi có đủ 3 giá trị FullName, Email (kết thúc chính xác bằng @eiu.edu.vn) và Password (tối thiểu 12 ký tự, gồm chữ hoa, chữ thường và số).  
  - Không có mật khẩu demo dùng chung tự tạo trên database mới (admin@spm.local và admin@cpms.local chỉ là ngoại lệ đăng nhập Development nếu bản ghi Admin đã tồn tại sẵn trong DB).  
6. dotnet user-secrets set "BootstrapAdmin:FullName" "CPMS Local Administrator" --project $backend  
 dotnet user-secrets set "BootstrapAdmin:Email" "YOUR_ADMIN_EMAIL@eiu.edu.vn" --project $backend  
 dotnet user-secrets set "BootstrapAdmin:Password" "REPLACE_WITH_A_STRONG_PASSWORD" --project $backend  
   
7. **Cấu hình tích hợp tùy chọn (SMTP & Google Sign-In):**  
  - *SMTP (gửi email OTP đăng ký và đặt lại mật khẩu – Backend vẫn chạy bình thường nếu bỏ qua bước này):*  
  - dotnet user-secrets set "Email:Smtp:Host" "YOUR_SMTP_HOST" --project $backend  
 dotnet user-secrets set "Email:Smtp:Port" "587" --project $backend  
 dotnet user-secrets set "Email:Smtp:EnableSsl" "true" --project $backend  
 dotnet user-secrets set "Email:Smtp:UserName" "YOUR_SMTP_USERNAME" --project $backend  
 dotnet user-secrets set "Email:Smtp:Password" "YOUR_SMTP_PASSWORD_OR_APP_PASSWORD" --project $backend  
 dotnet user-secrets set "Email:Smtp:FromEmail" "YOUR_VERIFIED_SENDER_EMAIL" --project $backend  
   
  - *Google OAuth2 (tùy chọn – yêu cầu Web Client ID cho origin * *http://localhost:5173* * và tài khoản Google * *@eiu.edu.vn* *):*  
  - dotnet user-secrets set "Google:ClientId" "YOUR_GOOGLE_WEB_CLIENT_ID" --project $backend  
   
8. Kiểm tra lại toàn bộ secrets đã lưu (không chia sẻ kết quả ra kênh công khai):  
9. dotnet user-secrets list --project $backend  
   
**5.4. Khởi tạo Database (EF Core Migrations)**  
Project hiện đặt Database:ApplyMigrationsOnStartup = false, vì vậy bắt buộc phải chạy migration thủ công trước khi khởi động API:  
# Cài đặt hoặc cập nhật dotnet-ef đúng phiên bản 8.0.32  
 dotnet tool install --global dotnet-ef --version 8.0.32  
 # (Nếu đã cài version khác: dotnet tool update --global dotnet-ef --version 8.0.32)  
   
 # Kiểm tra danh sách migrations và tạo database  
 dotnet ef migrations list --project $backend --startup-project $backend  
 dotnet ef database update --project $backend --startup-project $backend  
   
*(Kết quả mong đợi kết thúc bằng * *Done.* * và migration mới nhất không còn trạng thái * *Pending* *.)*  
**5.5. Cấu hình và chạy Frontend (Vite Proxy)**  
Từ thư mục gốc của repository, sao chép file cấu hình mẫu:  
Copy-Item .\client\.env.example .\client\.env.local  
   
Đảm bảo nội dung client/.env.local giữ cấu hình **Vite Proxy** chuẩn như sau:  
VITE_API_BASE_URL=  
 VITE_DEV_API_PROXY_TARGET=https://localhost:7180  
 VITE_GOOGLE_CLIENT_ID=  
   
*Cơ chế Vite Proxy:* * Để trống * *VITE_API_BASE_URL* * khi chạy local để Vite tự động chuyển tiếp các request * */api/v1/...* * từ * *http://localhost:5173* * sang ASP.NET Core tại * *https://localhost:7180* * mà không phát sinh lỗi CORS. (Trong DevTools → Network, URL request hiển thị * *localhost:5173* * là hành vi bình thường của proxy).*  
Cài đặt dependencies cho Frontend:  
Set-Location .\client  
 npm ci  
   
**5.6. Khởi động toàn bộ hệ thống**  
1. **Tin cậy chứng chỉ HTTPS local (chạy một lần trên máy phát triển nếu trình duyệt cảnh báo):**  
2. dotnet dev-certs https --trust  
   
3. **Terminal 1 – Chạy Backend API (tại thư mục gốc ** **D:\CPMS** **):**  
4. dotnet run --project .\src\StudentProjectManagement\StudentProjectManagement.csproj  
   
  - Swagger UI:https://localhost:7180/swagger  
  - Backend HTTP:http://localhost:5180  
5. **Terminal 2 – Chạy Frontend (tại ** **D:\CPMS\client** **):**  
6. npm run dev  
   
  - Giao diện Web:http://localhost:5173 (đăng nhập bằng tài khoản BootstrapAdmin đã cấu hình ở bước 5.3).  
**5.7. Build, Test & Cập nhật sau khi Pull**  
- Kiểm tra Backend (từ thư mục gốc):  
- dotnet restore $solution  
 dotnet build $solution -c Release  
 dotnet test $solution -c Release  
   
- Kiểm tra Frontend (từ thư mục **client**):  
- npm run lint  
 npm run test:contracts  
 npm run build  
   
- Khi pull code có migration mới từ Git (không cần xóa database cũ):  
- git pull  
 dotnet restore $solution  
 dotnet ef database update --project $backend --startup-project $backend  
   
![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAnEAAAACCAYAAAA3pIp+AAAABmJLR0QA/wD/AP+gvaeTAAAACXBIWXMAAA7EAAAOxAGVKw4bAAAANUlEQVR4nO3OYQ1AABSAwY9JoICqL4Z8Ikiggn9mu0twy8wc1RkAAH9xbdVa7V9PAAB47X4A9CgEJQFjJ/EAAAAASUVORK5CYII=)  
**6. Tổng quan API & Quy chuẩn phản hồi**  
Tất cả endpoint đều được đánh phiên bản dưới tiền tố /api/v1:  
| | | |  
|-|-|-|  
| *Nhóm chức năng* | *Base Route* | *Các endpoint tiêu biểu* |   
| **Auth & Account** | /api/v1/Auth, /api/v1/Account, /api/v1/AdminAccount | register/send-otp, register/verify, login, google, refresh, logout, password/reset, me, pending, {id}/approval |   
| **Topics & Groups** | /api/v1/Topic, /api/v1/Groups, /api/v1/SupervisorAssignments | Danh mục đề tài, đề xuất đề tài, tạo nhóm, lời mời, đăng ký đề tài, phân công & xác nhận GVHD |   
| **Progress & Submissions** | /api/v1/Milestones, /api/v1/Tasks, /api/v1/Submissions | Tạo milestone/task, nhận task, cập nhật tiến độ, Uncomplete, Blocked, feedback, nộp bài & duyệt bài |   
| **Defense & Grading** | /api/v1/DefenseSchedule, /api/v1/Grading | Tạo hội đồng 3 giảng viên, xếp slot 20 phút, điểm danh, nhập điểm, khóa điểm & khóa kết quả cuối |   
| **Statistics & System** | /api/v1/Statistics, /api/v1/Notifications | Dashboard theo vai trò, quản lý học kỳ, xuất báo cáo (xlsx/pdf/csv), lịch sử xuất báo cáo, thông báo |   
   
**Định dạng Response chuẩn (**ApiResponse<T> **)**  
Mọi phản hồi thành công hoặc thất bại đều sử dụng chung cấu trúc envelope để Frontend xử lý thống nhất:  
{  
   "success": true,  
   "code": "SUCCESS",  
   "message": "Operation completed successfully.",  
   "data": {},  
   "error": null,  
   "timestamp": "2026-11-23T08:00:00+07:00"  
 }  
   
- Các lỗi xác thực dữ liệu đầu vào trả về HTTP 400 với mã VALIDATION_ERROR.  
- Các xung đột trạng thái nghiệp vụ (trùng lịch bảo vệ, vượt quá slot đề tài, sửa điểm đã khóa...) trả về HTTP 409.  
![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAnEAAAACCAYAAAA3pIp+AAAABmJLR0QA/wD/AP+gvaeTAAAACXBIWXMAAA7EAAAOxAGVKw4bAAAANElEQVR4nO3OMQ0AIAwAwZIgBKn1gjJsdGLBABMhuZt+/JaZIyJmAADwi9VP1NMNAABu1AaU4gUeBSGW2wAAAABJRU5ErkJggg==)  
**7. Xử lý lỗi thường gặp (Troubleshooting)**  
| | | |  
|-|-|-|  
| *Hiện tượng / Thông báo lỗi* | *Nguyên nhân* | *Cách khắc phục* |   
| dotnet ef is not recognized | Chưa cài EF CLI hoặc PATH chưa cập nhật | Cài/cập nhật dotnet-ef --version 8.0.32 và mở lại cửa sổ PowerShell mới |   
| Jwt:SecretKey / Otp:HashKey< 32 UTF-8 bytes | Thiếu key hoặc chuỗi quá ngắn | Sinh key ngẫu nhiên ≥ 32 bytes qua PowerShell và lưu lại vào User Secrets |   
| Cannot connect to SQL Server / error 40 | Sai tên instance hoặc LocalDB chưa chạy | Chạy sqllocaldb start MSSQLLocalDB và kiểm tra lại ConnectionStrings:DefaultConnection |   
| SNI.dll / filename or extension is too long | Thư mục clone nằm quá sâu trên Windows | Di chuyển/clone lại project vào đường dẫn ngắn như D:\CPMS hoặc C:\CPMS |   
| Database does not exist / no tables | Chưa áp dụng migration vào database hiện tại | Chạy dotnet ef database update --project $backend --startup-project$backend |   
| BootstrapAdmin configuration error | Thiếu 1 trong 3 trường, sai đuôi @eiu.edu.vn hoặc mật khẩu yếu | Đặt đủ FullName, Email (@eiu.edu.vn) và Password (≥ 12 ký tự, hoa/thường/số) |   
| Frontend gọi API trả về 404 từ localhost:5173 | Vite proxy chưa cấu hình đúng hoặc chưa restart Vite | Để trống VITE_API_BASE_URL, đặt VITE_DEV_API_PROXY_TARGET=https://localhost:7180 và chạy lại npm run dev |   
| Lỗi CORS trên trình duyệt | Gọi thẳng cổng Backend thay vì qua Vite proxy | Sử dụng Vite proxy mặc định hoặc thêm origin vào Cors:AllowedOrigins |   
   
![](data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAnEAAAACCAYAAAA3pIp+AAAABmJLR0QA/wD/AP+gvaeTAAAACXBIWXMAAA7EAAAOxAGVKw4bAAAANUlEQVR4nO3OQQmAABRAsSdYxZ4/mJjEsxE8W8GbCFuCLTOzVXsAAPzFuVZ3dXw9AQDgtesBxPEF3bv7x0IAAAAASUVORK5CYII=)  
**8. Quy trình làm việc nhóm trên Git & Checklist**  
**Quy tắc Git**  
1. Không commit trực tiếp lên nhánh main hoặc nhánh tích hợp của nhóm (<TEAM_BRANCH>).  
2. Mỗi thành viên phát triển tính năng trên nhánh riêng (feature/<ten-module>).  
3. Mọi thay đổi cấu trúc database phải được đóng gói thành **EF Core Migration** và commit kèm code; tuyệt đối không sửa schema trực tiếp trên SSMS.  
4. Không commit các tệp nhạy cảm hoặc sinh ra khi build: User Secrets, client/.env.local, .env, node_modules/, client/dist/, bin/, obj/, hay file database .mdf/.ldf.  
5. Trước khi tạo Pull Request, đảm bảo toàn bộ dotnet build, dotnet test (Backend) và npm run lint, npm run test:contracts, npm run build (Frontend) đều thành công với exit code 0.  
**Checklist hoàn tất cài đặt cho thành viên mới**  
- Đã cài đủ Git, .NET 8 SDK, SQL Server LocalDB/Express và Node.js (20.19+ / 22.12+).  
- Đã clone đúng branch nhóm yêu cầu vào thư mục đường dẫn ngắn (VD: D:\CPMS) và dotnet build thành công.  
- Đã cấu hình ConnectionStrings:DefaultConnection riêng, Jwt:SecretKey, Otp:HashKey (≥ 32 bytes) và BootstrapAdmin (@eiu.edu.vn, mật khẩu ≥ 12 ký tự) trong User Secrets.  
- Đã chạy dotnet ef database update thành công (migration mới nhất không còn Pending).  
- Đã tạo client/.env.local với VITE_API_BASE_URL= (trống) và VITE_DEV_API_PROXY_TARGET=https://localhost:7180.  
- Đã chạy Backend (https://localhost:7180/swagger), Frontend (http://localhost:5173) và đăng nhập thành công bằng tài khoản Bootstrap Admin.  
   
