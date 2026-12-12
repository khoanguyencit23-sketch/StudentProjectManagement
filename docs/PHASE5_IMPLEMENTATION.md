# Phase 5 – Statistics & Reporting (tích hợp vào nền Phase 1–4)

## Phạm vi đã tích hợp
- Dashboard thống kê toàn hệ thống dành cho Admin.
- Dashboard thống kê Lecturer theo Supervisor đang đăng nhập; không nhận ID Lecturer tuỳ ý từ frontend.
- Dashboard và PDF kết quả cá nhân cho Student qua `/students/me/...`.
- Export PDF, XLSX, CSV; lịch sử lưu và tải lại báo cáo.
- Quản lý Academic Period, lọc theo năm học, học kỳ, ngày bảo vệ, Supervisor và Topic.
- Completed Milestones được tính từ trạng thái Milestone đã hoàn tất, không suy ra từ Submission Approved.

## Tích hợp database
- Thêm `AcademicPeriods` và `ReportExportHistories`.
- EF migration mới `20261121130000_Phase5StatisticsAndReporting`, được đặt sau migration Phase 1–4 (`20261121120000_AddApprovedGroupMembershipLock`).
- Snapshot/target model được hợp nhất trên schema Phase 1–4 để giữ các trường Authentication Lockout và Progress Management.

## Phạm vi không tích hợp
- Không nhập API/quản trị nhiều University từ ZIP Phase 5; Authentication v1 chỉ hỗ trợ EIU và `eiu.edu.vn`.
- Không ghi đè Models/Services/DbContext/Migrations của Phase 1–4; chỉ thêm entity/cấu hình cần thiết cho Statistics.

## Giới hạn còn lại so với Statistics & Reporting v1.1
Mã Phase 5 được cung cấp chưa bao phủ toàn bộ các chỉ số bắt buộc trong tài liệu: phân loại Official Topic/Student Proposal và tỷ lệ trạng thái Proposal; thống kê Task theo từng trạng thái và Overdue; số liệu Defense theo trạng thái, sinh viên tham gia/vắng mặt; min/max và phân bố điểm. Những chỉ số này cần bổ sung sau, không được coi là đã hoàn tất chỉ vì dashboard/export đã có.
