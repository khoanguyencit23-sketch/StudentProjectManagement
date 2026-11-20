# Danh mục Test Case – Defense Schedule & Evaluation

Tên test theo quy ước slide ch6: `Method_Condition_ExpectedResult`, viết theo mô hình AAA (Arrange – Act – Assert).

## Tổng quan

| Tầng | Mã | Thư mục | Cách test | Số test case |
|---|---|---|---|---|
| Unit test | UT | `Helpers/` | Hàm thuần trong Helpers, không dùng DB/HTTP | 29 |
| Unit test controller | CT | `Controllers/` | Gọi trực tiếp action của controller, DB EF InMemory, user giả lập bằng Claims | 80 |
| Integration test | IT | `Integration/` | WebApplicationFactory + HttpClient: JWT, [Authorize], routing, model validation, controller, EF InMemory | 35 |
| **Tổng** | | | | **144** |

Test có `[Theory]` được tính theo số bộ dữ liệu `[InlineData]`.

## Cách chạy

```bash
dotnet test DefenseScheduleManagement.Tests                                   # tất cả
dotnet test DefenseScheduleManagement.Tests --filter "FullyQualifiedName~Tests.Helpers"      # unit
dotnet test DefenseScheduleManagement.Tests --filter "FullyQualifiedName~Tests.Controllers"  # controller
dotnet test DefenseScheduleManagement.Tests --filter "FullyQualifiedName~Tests.Integration"  # integration
dotnet test DefenseScheduleManagement.Tests --collect:"XPlat Code Coverage"                  # độ phủ
```

Cột **Kết quả** để trống, điền Pass/Fail sau khi chạy để đưa vào report.

## Unit test (UT)

Hàm thuần trong Helpers, không dùng DB/HTTP.

| Mã | Lớp test | Đối tượng test | Điều kiện | Kết quả mong đợi | Số case | Luật | Ghi chú | Kết quả |
|---|---|---|---|---|---|---|---|---|
| UT-01 | DefenseRulesTests | Is Time Overlap | Overlapping Ranges | Returns True | 1 |  | Arrange | |
| UT-02 | DefenseRulesTests | Is Time Overlap | Back To Back Sessions | Returns False | 1 |  |  | |
| UT-03 | DefenseRulesTests | Validate Schedule Time | Start After End | Returns Error | 1 |  |  | |
| UT-04 | DefenseRulesTests | Validate Schedule Time | Not On Defense Date | Returns Error | 1 |  |  | |
| UT-05 | DefenseRulesTests | Validate Schedule Time | Twenty Minutes | Returns Null | 1 |  |  | |
| UT-06 | DefenseRulesTests | Validate Schedule Time | Not Twenty Minutes | Returns Error | 1 | BR-DEF-10 | BR-DEF-10: mỗi phiên 20 phút | |
| UT-07 | DefenseRulesTests | Validate Committee Composition | Only Two Members | Returns Error | 1 |  |  | |
| UT-08 | DefenseRulesTests | Validate Committee Composition | Duplicate Role | Returns Error | 1 |  |  | |
| UT-09 | DefenseRulesTests | Validate Committee Composition | Same Lecturer Two Roles | Returns Error | 1 |  |  | |
| UT-10 | DefenseRulesTests | Validate Committee Composition | Supervisor Is Not Topic Supervisor | Returns Error | 1 |  |  | |
| UT-11 | DefenseRulesTests | Validate Committee Composition | Valid Committee | Returns Null | 1 |  |  | |
| UT-12 | DefenseRulesTests | Validate Members For Topic | Partial Committee With Correct Supervisor | Returns Null | 1 |  |  | |
| UT-13 | DefenseRulesTests | Validate Members For Topic | Topic Supervisor As Reviewer | Returns Error | 1 |  |  | |
| UT-14 | DefenseRulesTests | Can Ask Question | By Role | Returns Expected | 3 |  |  | |
| UT-15 | DefenseRulesTests | Can Score | All Committee Roles | Returns True | 3 |  |  | |
| UT-16 | DefenseRulesTests | Calculate Final Score | Less Than Three Scores | Returns Null | 1 |  |  | |
| UT-17 | DefenseRulesTests | Calculate Final Score | Three Scores | Returns Rounded Average | 1 |  | (8.6 + 7.25 + 9) / 3 = 8.2833 -> 8.28 | |
| UT-18 | DefenseRulesTests | Is Valid Score | Boundaries | Returns Expected | 5 |  |  | |
| UT-19 | UserClaimsTests | Get User Id | Valid Name Identifier Claim | Returns Id | 1 |  | Arrange | |
| UT-20 | UserClaimsTests | Get User Id | No Claim | Returns Null | 1 |  |  | |
| UT-21 | UserClaimsTests | Get User Id | Non Numeric Claim | Returns Null | 1 |  |  | |

## Unit test controller (CT)

Gọi trực tiếp action của controller, DB EF InMemory, user giả lập bằng Claims.

| Mã | Lớp test | Đối tượng test | Điều kiện | Kết quả mong đợi | Số case | Luật | Ghi chú | Kết quả |
|---|---|---|---|---|---|---|---|---|
| CT-01 | AuthControllerTests | Login | Valid Credentials | Returns Token With Role Claim | 1 |  |  | |
| CT-02 | AuthControllerTests | Login | Wrong Password | Returns Unauthorized | 1 |  |  | |
| CT-03 | AuthControllerTests | Register | New Email | Creates Student With Hashed Password | 1 |  |  | |
| CT-04 | AuthControllerTests | Register | Duplicate Email | Returns Bad Request | 1 |  |  | |
| CT-05 | CommitteeMemberControllerTests | Create | Topic Supervisor As Supervisor | Returns Ok | 1 |  |  | |
| CT-06 | CommitteeMemberControllerTests | Create | Invalid Role | Returns Bad Request | 1 |  |  | |
| CT-07 | CommitteeMemberControllerTests | Create | Supervisor Is Not Topic Supervisor | Returns Bad Request | 1 | BR-DEF-03 | BR-DEF-03 | |
| CT-08 | CommitteeMemberControllerTests | Create | Topic Supervisor As Chairman | Returns Bad Request | 1 |  | GVHD của nhóm phải giữ vai trò Supervisor, không làm Chairman nhóm mình | |
| CT-09 | CommitteeMemberControllerTests | Create | Same Lecturer Second Position | Returns Bad Request | 1 | BR-DEF-06 | BR-DEF-06: 1 giảng viên không giữ 2 vị trí trong cùng hội đồng | |
| CT-10 | CommitteeMemberControllerTests | Create | Role Already Taken | Returns Bad Request | 1 |  |  | |
| CT-11 | CommitteeMemberControllerTests | Create | Fourth Member | Returns Bad Request | 1 | BR-DEF-01 | BR-DEF-01: đúng 3 giảng viên | |
| CT-12 | CommitteeMemberControllerTests | Create | Supervisor Of One Group As Chairman Of Another Group | Returns Ok | 1 | BR-DEF-06 | BR-DEF-06: GV là Supervisor nhóm này vẫn được làm Chairman nhóm khác (khác hội đồng, khác giờ) | |
| CT-13 | CommitteeMemberControllerTests | Replace | Absent Reviewer On Published Schedule | Returns Ok | 1 | BR-DEF-14 | BR-DEF-14: GV vắng mặt -> Admin thay GV khác, giữ nguyên vai trò | |
| CT-14 | CommitteeMemberControllerTests | Replace | Absent Supervisor | Allows Replacement As Supervisor | 1 | BR-DEF-03, BR-DEF-14 | BR-DEF-14: GVHD vắng -> người thay giữ vị trí Supervisor (ngoại lệ BR-DEF-03) | |
| CT-15 | CommitteeMemberControllerTests | Replace | Lecturer Already Scored | Returns Bad Request | 1 |  |  | |
| CT-16 | CommitteeMemberControllerTests | Replace | With Member Of Same Committee | Returns Bad Request | 1 |  |  | |
| CT-17 | CommitteeMemberControllerTests | Delete | Schedule Published | Returns Bad Request | 1 |  |  | |
| CT-18 | DefenseCommitteeControllerTests | Create | New Committee | Sets Created Date And Not Deleted | 1 |  |  | |
| CT-19 | DefenseCommitteeControllerTests | Update | Id Mismatch | Returns Bad Request | 1 |  |  | |
| CT-20 | DefenseCommitteeControllerTests | Delete | Assigned To Schedule | Returns Bad Request | 1 |  |  | |
| CT-21 | DefenseCommitteeControllerTests | Delete | Not Assigned | Soft Deletes | 1 |  |  | |
| CT-22 | DefenseCommitteeControllerTests | Get By Id | Deleted Committee | Returns Not Found | 1 |  |  | |
| CT-23 | DefenseDayControllerTests | Create | Valid Day | Returns Ok | 1 |  | Arrange | |
| CT-24 | DefenseDayControllerTests | Create | Missing Room | Returns Bad Request | 1 |  |  | |
| CT-25 | DefenseDayControllerTests | Create | Date Already Exists | Returns Bad Request | 1 | BR-DEF-07 | BR-DEF-07/08: 1 ngày chỉ 1 phòng -> không tạo ngày trùng | |
| CT-26 | DefenseDayControllerTests | Update | Change Room | Updates Schedule Location | 1 |  |  | |
| CT-27 | DefenseDayControllerTests | Delete | Day Has Schedules | Returns Bad Request | 1 |  |  | |
| CT-28 | DefenseDayControllerTests | Delete | Empty Day | Returns Ok | 1 |  |  | |
| CT-29 | DefenseEvaluationControllerTests | Create Score | Valid Committee Member | Saves Score | 1 |  |  | |
| CT-30 | DefenseEvaluationControllerTests | Create Score | Lecturer Not In Committee | Returns Forbid | 1 |  |  | |
| CT-31 | DefenseEvaluationControllerTests | Create Score | Missing Score | Returns Bad Request | 1 |  |  | |
| CT-32 | DefenseEvaluationControllerTests | Create Score | Score Out Of Range | Returns Bad Request | 1 |  |  | |
| CT-33 | DefenseEvaluationControllerTests | Create Score | Scored Twice | Returns Bad Request | 1 |  |  | |
| CT-34 | DefenseEvaluationControllerTests | Create Score | Schedule Not Published | Returns Bad Request | 1 |  |  | |
| CT-35 | DefenseEvaluationControllerTests | Create Score | Third Score | Returns Final Average Immediately | 1 | BR-EVA-04 | BR-EVA-04, 05, 06: đủ 3 điểm -> tự tính trung bình và trả kết quả ngay | |
| CT-36 | DefenseEvaluationControllerTests | Create Score | Two Scores | Final Score Is Null | 1 |  |  | |
| CT-37 | DefenseEvaluationControllerTests | Update Score | Own Score Before Lock | Updates Total | 1 | BR-EVA-08 | BR-EVA-08 | |
| CT-38 | DefenseEvaluationControllerTests | Update Score | Lecturer Has No Own Score | Returns Not Found | 1 | BR-DEF-04 | BR-DEF-04: không ai sửa được điểm của người khác | |
| CT-39 | DefenseEvaluationControllerTests | Update Score | After Lock | Returns Bad Request | 1 |  |  | |
| CT-40 | DefenseEvaluationControllerTests | Lock Results | Missing Scores | Returns Bad Request | 1 |  |  | |
| CT-41 | DefenseEvaluationControllerTests | Lock Results | All Students Have Three Scores | Locks Schedule | 1 |  |  | |
| CT-42 | DefenseEvaluationControllerTests | Get Evaluation | Lecturer Not In Committee | Returns Forbid | 1 |  |  | |
| CT-43 | DefenseEvaluationControllerTests | Get Evaluation | Supervisor | Cannot Ask Question | 1 | BR-DEF-05 | BR-DEF-05 | |
| CT-44 | DefenseEvaluationControllerTests | Get Results | Student | Sees Only Own Result | 1 |  |  | |
| CT-45 | DefenseEvaluationControllerTests | Export Results | Admin | Returns Csv File | 1 |  |  | |
| CT-46 | DefenseEvaluationControllerTests | Lock Results | Schedule Not Published | Returns Bad Request | 1 |  |  | |
| CT-47 | DefenseEvaluationControllerTests | Lock Results | Already Locked | Returns Bad Request | 1 |  |  | |
| CT-48 | DefenseEvaluationControllerTests | Get Evaluation | Admin | Sees Every Lecturer Score | 1 |  |  | |
| CT-49 | DefenseEvaluationControllerTests | Get Evaluation | Lecturer | Cannot See Other Lecturers Scores | 1 | BR-DEF-04 | BR-DEF-04: chấm độc lập | |
| CT-50 | DefenseEvaluationControllerTests | Export Results | Lecturer Not In Committee | Returns Forbid | 1 |  |  | |
| CT-51 | DefenseScheduleControllerTests | Create | Valid Schedule | Returns Ok And Copies Room | 1 |  |  | |
| CT-52 | DefenseScheduleControllerTests | Create | Topic Without Approved Students | Returns Bad Request | 1 |  |  | |
| CT-53 | DefenseScheduleControllerTests | Create | Make Up Schedule For Same Topic | Returns Ok | 1 | BR-DEF-13 | BR-DEF-13: sinh viên vắng mặt được dời sang lịch bù của cùng đề tài | |
| CT-54 | DefenseScheduleControllerTests | Create | Session Not Twenty Minutes | Returns Bad Request | 1 | BR-DEF-10 | BR-DEF-10 | |
| CT-55 | DefenseScheduleControllerTests | Create | Without End Time | Adds Twenty Minutes | 1 |  |  | |
| CT-56 | DefenseScheduleControllerTests | Create | Overlaps Another Group Same Day | Returns Bad Request | 1 | BR-DEF-08 | BR-DEF-08: 1 phòng / ngày -> 2 nhóm không được chồng giờ | |
| CT-57 | DefenseScheduleControllerTests | Create | Back To Back With Another Group | Returns Ok | 1 |  |  | |
| CT-58 | DefenseScheduleControllerTests | Create | End Before Start | Returns Bad Request | 1 |  |  | |
| CT-59 | DefenseScheduleControllerTests | Create | Committee Supervisor Is Not Topic Supervisor | Returns Bad Request | 1 | BR-DEF-03 | BR-DEF-03: hội đồng 1 có Supervisor = GVHD của Topic1, không dùng làm hội đồng cho nhóm của GVHD khác | |
| CT-60 | DefenseScheduleControllerTests | Create | Two Groups Share Committee Same Supervisor | Returns Ok | 1 |  | Nhiều nhóm có thể dùng chung 1 hội đồng (cùng GVHD), do Admin sắp xếp | |
| CT-61 | DefenseScheduleControllerTests | Update | Published Schedule After Supervisor Replaced | Returns Ok | 1 | BR-DEF-14 | BR-DEF-14: đã thay GVHD vắng mặt -> Admin vẫn dời giờ lịch được | |
| CT-62 | DefenseScheduleControllerTests | Publish | Committee Has Only Two Members | Returns Bad Request | 1 |  |  | |
| CT-63 | DefenseScheduleControllerTests | Publish | Valid Committee And Students | Sets Published | 1 |  |  | |
| CT-64 | DefenseScheduleControllerTests | Get My Schedules | Student Published Schedule | Shows Topic Supervisor And Committee | 1 | BR-DEF-11 | BR-DEF-11 | |
| CT-65 | DefenseScheduleControllerTests | Get My Schedules | Schedule Not Published | Shows Topic Without Schedule | 1 |  |  | |
| CT-66 | DefenseScheduleControllerTests | Get My Schedules | Student Registration Not Approved | Returns Empty | 1 |  |  | |
| CT-67 | DefenseScheduleControllerTests | Get My Schedules | Lecturer | Returns Session With Own Role | 1 | BR-DEF-12 | BR-DEF-12: GV chủ tịch hội đồng của nhóm khác thấy vai trò của mình | |
| CT-68 | DefenseScheduleControllerTests | Get My Schedules | Supervisor | Sees Own Groups With Defense Time | 1 | BR-DEF-12 | BR-DEF-12: GVHD xem danh sách nhóm mình hướng dẫn, ngày và giờ bảo vệ từng nhóm | |
| CT-69 | DefenseScheduleControllerTests | Get My Schedules | Supervisor Also Chairman Of Other Group | Sees Both Roles | 1 | BR-DEF-06, BR-DEF-12 | BR-DEF-06 + BR-DEF-12: Supervisor nhóm mình, Chairman nhóm khác | |
| CT-70 | DefenseScheduleControllerTests | Get By Id | Student Not In Schedule | Returns Forbid | 1 |  |  | |
| CT-71 | DefenseScheduleControllerTests | Unpublish | Schedule With Scores | Returns Bad Request | 1 |  |  | |
| CT-72 | DefenseScheduleControllerTests | Delete | Schedule With Students | Returns Bad Request | 1 |  |  | |
| CT-73 | DefenseScheduleControllerTests | Delete | Empty Schedule | Soft Deletes | 1 |  |  | |
| CT-74 | DefenseScheduleStudentControllerTests | Create | Approved Student | Returns Ok | 1 |  |  | |
| CT-75 | DefenseScheduleStudentControllerTests | Create | Pending Registration | Returns Bad Request | 1 |  |  | |
| CT-76 | DefenseScheduleStudentControllerTests | Create | Student Of Another Topic | Returns Bad Request | 1 |  |  | |
| CT-77 | DefenseScheduleStudentControllerTests | Create | Student Already In Schedule | Returns Bad Request | 1 |  |  | |
| CT-78 | DefenseScheduleStudentControllerTests | Update | Move Absent Student To Make Up Schedule | Returns Ok | 1 | BR-DEF-13 | BR-DEF-13: sinh viên vắng mặt -> dời sang lịch bù của cùng đề tài | |
| CT-79 | DefenseScheduleStudentControllerTests | Delete | Student With Scores | Returns Bad Request | 1 |  |  | |
| CT-80 | DefenseScheduleStudentControllerTests | Delete | Student Without Scores | Returns Ok | 1 |  |  | |

## Integration test (IT)

WebApplicationFactory + HttpClient: JWT, [Authorize], routing, model validation, controller, EF InMemory.

| Mã | Lớp test | Đối tượng test | Điều kiện | Kết quả mong đợi | Số case | Luật | Ghi chú | Kết quả |
|---|---|---|---|---|---|---|---|---|
| IT-01 | AuthApiTests | Login | Seed Admin | Returns Token | 1 |  |  | |
| IT-02 | AuthApiTests | Login | Wrong Password | Returns401 | 1 |  |  | |
| IT-03 | AuthApiTests | Register | New Student | Can Login With Student Role | 1 |  |  | |
| IT-04 | AuthApiTests | Register | Invalid Email | Returns400 | 1 |  | [ApiController] tự kiểm tra Data Annotations ([EmailAddress]) -> 400 | |
| IT-05 | AuthApiTests | Protected Endpoint | Without Token | Returns401 | 1 |  |  | |
| IT-06 | AuthApiTests | Admin Endpoint | With Student Token | Returns403 | 1 |  |  | |
| IT-07 | AuthApiTests | Create User | By Lecturer | Returns403 | 1 |  |  | |
| IT-08 | AuthApiTests | Get Committee Members |  | Response Never Contains Password | 1 |  |  | |
| IT-09 | DefenseEvaluationApiTests | Full Flow | Score All Students | Lock And Export | 1 |  | Luồng đầy đủ: công bố -> 3 GV chấm -> tự tính TB -> khóa -> xuất phiếu -> không sửa được nữa | |
| IT-10 | DefenseEvaluationApiTests | Score | Out Of Range | Returns400 | 1 | BR-EVA-03 | BR-EVA-03: thang 100 (Data Annotations trên ScoreRequest) | |
| IT-11 | DefenseEvaluationApiTests | Score | Lecturer Not In Committee | Returns403 | 1 | BR-DEF-04 | BR-DEF-04: chỉ thành viên hội đồng được chấm | |
| IT-12 | DefenseEvaluationApiTests | Score | By Student | Returns403 | 1 |  |  | |
| IT-13 | DefenseEvaluationApiTests | Score | Before Publish | Returns400 | 1 |  |  | |
| IT-14 | DefenseEvaluationApiTests | Update Score | Own Score Before Lock | Returns New Value | 1 | BR-EVA-08 | BR-EVA-08 | |
| IT-15 | DefenseEvaluationApiTests | Evaluation | Reviewer Can Ask Question | Supervisor Cannot | 1 | BR-DEF-05 | BR-DEF-05 | |
| IT-16 | DefenseEvaluationApiTests | Results | Student | Sees Only Own Result | 1 |  |  | |
| IT-17 | DefenseEvaluationApiTests | Lock | Missing Scores | Returns400 | 1 | BR-EVA-04 | BR-EVA-04: phải đủ 3 điểm | |
| IT-18 | DefenseEvaluationApiTests | Absent Student | Moved To Make Up Schedule | Then Lock Succeeds | 1 | BR-DEF-13 | BR-DEF-13: Student2 vắng -> dời sang lịch bù 09:00, phiên đầu khóa được | |
| IT-19 | DefenseEvaluationApiTests | Absent Student With Score |  | Cannot Be Moved | 1 |  |  | |
| IT-20 | DefenseEvaluationApiTests | Absent Lecturer | Replaced New Lecturer Can Score | Old Cannot | 1 | BR-DEF-14 | BR-DEF-14 | |
| IT-21 | DefenseEvaluationApiTests | Replace Lecturer | Who Already Scored | Returns400 | 1 |  |  | |
| IT-22 | DefenseScheduleApiTests | Create Defense Day | Duplicate Date | Returns400 | 1 | BR-DEF-07 | BR-DEF-07, 08: 1 ngày chỉ 1 phòng | |
| IT-23 | DefenseScheduleApiTests | Create Schedule | Without End Time | Ends After Twenty Minutes And Copies Room | 1 | BR-DEF-08, BR-DEF-10 | BR-DEF-10, BR-DEF-08 | |
| IT-24 | DefenseScheduleApiTests | Create Schedule | Overlaps Another Group | Returns400 | 1 | BR-DEF-08 | BR-DEF-08: cùng 1 phòng trong ngày -> không chồng giờ | |
| IT-25 | DefenseScheduleApiTests | Create Schedule | Not Twenty Minutes | Returns400 | 1 | BR-DEF-10 | BR-DEF-10 | |
| IT-26 | DefenseScheduleApiTests | Create Schedule | Committee Supervisor Not Topic Supervisor | Returns400 | 1 | BR-DEF-03 | BR-DEF-03 | |
| IT-27 | DefenseScheduleApiTests | Add Committee Member | Fourth Member | Returns400 | 1 | BR-DEF-01 | BR-DEF-01: đúng 3 giảng viên | |
| IT-28 | DefenseScheduleApiTests | Add Student | Not Approved For Topic | Returns400 | 1 | BR-DEF-09 | BR-DEF-09: sinh viên phải thuộc nhóm đã được duyệt đề tài | |
| IT-29 | DefenseScheduleApiTests | Publish | Committee Missing Member | Returns400 | 1 |  |  | |
| IT-30 | DefenseScheduleApiTests | Change Committee | After Publish | Returns400 | 1 |  |  | |
| IT-31 | DefenseScheduleApiTests | Student My | After Publish | Shows Topic Supervisor Time Room And Committee | 1 | BR-DEF-11 | BR-DEF-11 | |
| IT-32 | DefenseScheduleApiTests | Student My | Before Publish | Shows Topic Without Schedule | 1 |  |  | |
| IT-33 | DefenseScheduleApiTests | Supervisor My |  | Shows Own Groups And Role | 1 | BR-DEF-12 | BR-DEF-12 | |
| IT-34 | DefenseScheduleApiTests | Chairman My |  | Sees Role In Other Group | 1 | BR-DEF-12 | BR-DEF-12: giảng viên thấy vai trò của mình trong hội đồng nhóm khác | |
| IT-35 | DefenseScheduleApiTests | Get Schedule | Student Of Another Group | Returns403 | 1 |  |  | |
