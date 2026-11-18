# Ghi chú chuyển đổi cấu trúc

- Backend đã chuyển từ 4 project (`API`, `Application`, `Domain`, `Infrastructure`) thành một project Web SDK duy nhất.
- Thư mục backend mới theo phong cách Restaurant: `Controller`, `Data`, `DTOs`, `Models`, `Services`.
- DI registration đã được chuyển vào `Program.cs`; không còn extension `AddInfrastructure` ở project Infrastructure cũ.
- `StudentProjectManagement.UnitTests` giữ riêng và tham chiếu backend project mới.
- Frontend `client/` giữ nguyên mã nguồn.
- Các migration hiện tại được giữ trong `Data/Migrations` và namespace được cập nhật theo vị trí mới.
- Không bao gồm `.vs`, `bin`, `obj`, `node_modules` trong ZIP để tránh đóng gói cache/phụ thuộc sinh tự động.
