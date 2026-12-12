# Phase 6 – Frontend Integration & Session/API Reliability (tích hợp vào Phase 1–5)

## Source nền
Phase 6 trong gói hợp nhất được áp dụng chọn lọc lên candidate Phase 1–4 đã sửa lỗi ProgressService và Phase 5 Statistics. Không dùng nguyên ZIP Phase 5/6 làm nền vì các ZIP đó được phát triển trên nhánh Phase 2 + Phase 4 và không giữ đầy đủ Phase 1 + Phase 3.

## Thay đổi được tích hợp
- Thêm `SessionExpiryHandler` tại App để nhận `cpms:auth-expired` và chuyển người dùng về Login.
- Chuẩn hóa refresh-token interceptor: loại trừ Auth endpoints; reject toàn bộ request đang xếp hàng khi refresh lỗi; xóa access/refresh token và thông tin user khi session không thể khôi phục.
- Giới hạn Lecturer portal bằng role `Lecturer`; Admin sử dụng Admin portal riêng.
- Lecturer Defense là màn hình chỉ đọc; navigation bổ sung Defense Schedule.
- Giữ nguyên các API client của Phase 1–4 cho Group, Topic, Progress, Milestone, Submission, Grading và Defense; chỉ thay thế Stats API bằng các endpoint theo phạm vi role của Phase 5.
- Thêm `client/scripts/verify-api-contract.mjs` và lệnh `npm run test:contracts`.

## Điều không nhập từ ZIP Phase 5/6
- Không nhập `UniversitiesController`, University management UI/API hoặc `universityApi` vì Account & Authentication v1 chỉ dùng EIU và domain `eiu.edu.vn`.
- Không ghi đè các API Group/Progress được bổ sung trong Phase 1–4.
- Không đưa file `.env` từ các ZIP giai đoạn vào gói hợp nhất.

## Kiểm tra contract trong gói hợp nhất
- 120 client API calls khớp 124 backend routes.
- 34 internal navigation links resolve tới 42 route đã đăng ký trong App.
- Portal route uniqueness, role separation, read-only Lecturer Defense và refresh-session checks đều pass.

## Giới hạn kiểm thử
- Không thể chạy `dotnet build`/`dotnet test` trong môi trường đóng gói vì không có .NET SDK.
- Vite build/ESLint chưa được thực hiện vì npm dependencies chưa sẵn sàng ở môi trường offline. Contract checker chỉ kiểm tra tĩnh API/navigation; không thay thế build hoặc runtime integration tests.
