using System.Globalization;
using System.Text;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.DTOs;
using DefenseScheduleManagement.Helpers;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Controllers
{
    // Chấm điểm trực tiếp trong phiên bảo vệ (BR-EVA-01 .. BR-EVA-09)
    // 6 endpoint theo đặc tả DefenseSchedule.pdf - mục 4.
    // Mỗi giảng viên nhập 1 điểm (thang 100) cho từng sinh viên, không có tiêu chí.
    [ApiController]
    [Route("api")]
    [Authorize]
    public class DefenseEvaluationController : ControllerBase
    {
        private readonly DefenseDBContext _context;

        public DefenseEvaluationController(DefenseDBContext context)
        {
            _context = context;
        }

        // 1) GET: api/defense-schedules/5/students/10/evaluation
        // Xem thông tin chấm điểm của 1 sinh viên
        [Authorize(Roles = "Admin,Lecturer")]
        [HttpGet("defense-schedules/{id:int}/students/{studentId:int}/evaluation")]
        public async Task<IActionResult> GetEvaluation(int id, int studentId)
        {
            var schedule = await LoadScheduleAsync(id);

            if (schedule == null)
            {
                return NotFound();
            }

            var student = schedule.Students.FirstOrDefault(st => st.StudentId == studentId);

            if (student == null)
            {
                return BadRequest("Student is not in this defense schedule.");
            }

            var isAdmin = User.IsInRole("Admin");
            var userId = UserClaims.GetUserId(User);
            var myMember = FindMember(schedule, userId);

            if (!isAdmin && myMember == null)
            {
                return Forbid();
            }

            var scores = await _context.DefenseScores
                .Where(sc => sc.ScheduleId == id && sc.StudentId == studentId)
                .ToListAsync();

            var myScore = myMember == null
                ? null
                : scores.FirstOrDefault(sc => sc.LecturerId == myMember.LecturerId);

            var members = schedule.Committee?.Members ?? new List<CommitteeMember>();

            return Ok(new
            {
                schedule.ScheduleId,
                TopicTitle = schedule.Topic?.Title,
                DefenseDate = schedule.DefenseDay?.DefenseDate,
                Room = schedule.DefenseDay?.Room,
                schedule.StartTime,
                schedule.EndTime,
                schedule.IsResultLocked,
                Student = new
                {
                    student.StudentId,
                    StudentName = student.Student?.Fullname,
                    StudentEmail = student.Student?.Email
                },
                Committee = members.Select(m => new
                {
                    m.LecturerId,
                    LecturerName = m.Lecturer?.Fullname,
                    m.Role,
                    CanScore = DefenseRules.CanScore(m.Role),
                    CanAskQuestion = DefenseRules.CanAskQuestion(m.Role),
                    HasScored = scores.Any(sc => sc.LecturerId == m.LecturerId),
                    // BR-DEF-04: giảng viên chấm độc lập -> chỉ Admin hoặc chính giảng viên đó thấy điểm
                    Score = isAdmin || m.LecturerId == userId
                        ? scores.FirstOrDefault(sc => sc.LecturerId == m.LecturerId)?.Score
                        : null
                }).ToList(),
                MyRole = myMember?.Role,
                CanAskQuestion = DefenseRules.CanAskQuestion(myMember?.Role),
                MyScore = myScore == null ? null : new
                {
                    myScore.ScoreId,
                    myScore.Score,
                    myScore.Comment
                },
                ScoredCount = scores.Count,
                FinalScore = DefenseRules.CalculateFinalScore(scores.Select(sc => sc.Score))
            });
        }

        // 2) POST: api/defense-schedules/5/students/10/scores
        // Giảng viên nhập điểm trực tiếp
        [Authorize(Roles = "Lecturer")]
        [HttpPost("defense-schedules/{id:int}/students/{studentId:int}/scores")]
        public async Task<IActionResult> CreateScore(int id, int studentId, ScoreRequest request)
        {
            var lecturerId = UserClaims.GetUserId(User);

            if (lecturerId == null)
            {
                return Unauthorized();
            }

            var schedule = await LoadScheduleAsync(id);

            if (schedule == null)
            {
                return NotFound();
            }

            var scheduleError = CheckCanScore(schedule, studentId);

            if (scheduleError != null)
            {
                return BadRequest(scheduleError);
            }

            var member = FindMember(schedule, lecturerId);

            if (member == null || !DefenseRules.CanScore(member.Role))
            {
                return Forbid();
            }

            if (request.Score == null || !DefenseRules.IsValidScore(request.Score.Value))
            {
                return BadRequest("Score must be between 0 and 100.");
            }

            var exists = await _context.DefenseScores
                .AnyAsync(sc =>
                    sc.ScheduleId == id &&
                    sc.StudentId == studentId &&
                    sc.LecturerId == lecturerId);

            if (exists)
            {
                return BadRequest("You have already scored this student. Use PUT to update.");
            }

            var score = new DefenseScore
            {
                ScheduleId = id,
                StudentId = studentId,
                LecturerId = lecturerId,
                CommitteeRole = member.Role,
                Score = request.Score,
                Comment = request.Comment,
                CreatedDate = DateTime.Now
            };

            _context.DefenseScores.Add(score);
            await _context.SaveChangesAsync();

            var result = await BuildStudentResultAsync(schedule, studentId);

            return Ok(new
            {
                score.ScoreId,
                score.Score,
                score.Comment,
                // BR-EVA-06: đủ 3 điểm thì có kết quả ngay
                Result = result
            });
        }

        // 3) PUT: api/defense-schedules/5/students/10/scores
        // Giảng viên sửa điểm của CHÍNH MÌNH trước khi Admin khóa (BR-EVA-08)
        [Authorize(Roles = "Lecturer")]
        [HttpPut("defense-schedules/{id:int}/students/{studentId:int}/scores")]
        public async Task<IActionResult> UpdateScore(int id, int studentId, ScoreRequest request)
        {
            var lecturerId = UserClaims.GetUserId(User);

            if (lecturerId == null)
            {
                return Unauthorized();
            }

            var schedule = await LoadScheduleAsync(id);

            if (schedule == null)
            {
                return NotFound();
            }

            var scheduleError = CheckCanScore(schedule, studentId);

            if (scheduleError != null)
            {
                return BadRequest(scheduleError);
            }

            if (FindMember(schedule, lecturerId) == null)
            {
                return Forbid();
            }

            if (request.Score == null || !DefenseRules.IsValidScore(request.Score.Value))
            {
                return BadRequest("Score must be between 0 and 100.");
            }

            // Chỉ tìm điểm do chính giảng viên đang đăng nhập nhập -> không sửa được điểm người khác
            var score = await _context.DefenseScores
                .FirstOrDefaultAsync(sc =>
                    sc.ScheduleId == id &&
                    sc.StudentId == studentId &&
                    sc.LecturerId == lecturerId);

            if (score == null)
            {
                return NotFound("You have not scored this student yet. Use POST to create.");
            }

            score.Score = request.Score;
            score.Comment = request.Comment;
            score.UpdatedDate = DateTime.Now;

            await _context.SaveChangesAsync();

            var result = await BuildStudentResultAsync(schedule, studentId);

            return Ok(new
            {
                score.ScoreId,
                score.Score,
                score.Comment,
                Result = result
            });
        }

        // 4) GET: api/defense-schedules/5/results
        // Xem kết quả tổng hợp của phiên bảo vệ
        [Authorize(Roles = "Admin,Lecturer,Student")]
        [HttpGet("defense-schedules/{id:int}/results")]
        public async Task<IActionResult> GetResults(int id)
        {
            var schedule = await LoadScheduleAsync(id);

            if (schedule == null)
            {
                return NotFound();
            }

            var userId = UserClaims.GetUserId(User);
            var results = await BuildResultsAsync(schedule);

            if (User.IsInRole("Student"))
            {
                // Sinh viên chỉ xem kết quả của chính mình, trong lịch đã công bố
                if (!schedule.IsPublished || !schedule.Students.Any(st => st.StudentId == userId))
                {
                    return Forbid();
                }

                results = results.Where(r => r.StudentId == userId).ToList();
            }
            else if (User.IsInRole("Lecturer") && FindMember(schedule, userId) == null)
            {
                return Forbid();
            }

            return Ok(new
            {
                schedule.ScheduleId,
                TopicTitle = schedule.Topic?.Title,
                DefenseDate = schedule.DefenseDay?.DefenseDate,
                Room = schedule.DefenseDay?.Room,
                schedule.StartTime,
                schedule.EndTime,
                schedule.IsResultLocked,
                schedule.LockedDate,
                Students = results
            });
        }

        // 5) GET: api/defense-schedules/5/results/export
        // Xuất phiếu kết quả bảo vệ (file CSV, mở được bằng Excel)
        [Authorize(Roles = "Admin,Lecturer")]
        [HttpGet("defense-schedules/{id:int}/results/export")]
        public async Task<IActionResult> ExportResults(int id)
        {
            var schedule = await LoadScheduleAsync(id);

            if (schedule == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && FindMember(schedule, UserClaims.GetUserId(User)) == null)
            {
                return Forbid();
            }

            var results = await BuildResultsAsync(schedule);
            var csv = BuildCsv(schedule, results);

            // Thêm BOM để Excel hiển thị đúng tiếng Việt
            var encoding = new UTF8Encoding(true);
            var bytes = encoding.GetPreamble().Concat(encoding.GetBytes(csv)).ToArray();

            return File(bytes, "text/csv", $"defense-result-{id}.csv");
        }

        // 6) PATCH: api/admin/defense-schedules/5/results/lock
        // Admin khóa kết quả để hoàn tất việc chấm điểm chính thức (BR-EVA-09)
        [Authorize(Roles = "Admin")]
        [HttpPatch("admin/defense-schedules/{id:int}/results/lock")]
        public async Task<IActionResult> LockResults(int id)
        {
            var schedule = await LoadScheduleAsync(id);

            if (schedule == null)
            {
                return NotFound();
            }

            if (schedule.IsResultLocked)
            {
                return BadRequest("Results are already locked.");
            }

            if (!schedule.IsPublished)
            {
                return BadRequest("Schedule is not published.");
            }

            if (!schedule.Students.Any())
            {
                return BadRequest("Schedule has no students.");
            }

            var results = await BuildResultsAsync(schedule);
            var incomplete = results.Where(r => !r.IsComplete).ToList();

            // BR-EVA-04: phải đủ 3 điểm cho mọi sinh viên mới khóa được
            if (incomplete.Any())
            {
                return BadRequest(new
                {
                    Message = "All students must have 3 scores before locking. Move absent students to a make-up schedule (BR-DEF-13).",
                    IncompleteStudents = incomplete.Select(r => new { r.StudentId, r.StudentName, r.ScoredCount }).ToList()
                });
            }

            schedule.IsResultLocked = true;
            schedule.LockedDate = DateTime.Now;
            schedule.Status = DefenseRules.ScheduleCompleted;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                schedule.ScheduleId,
                schedule.IsResultLocked,
                schedule.LockedDate,
                Students = results
            });
        }

        // ================= Helpers =================

        private async Task<DefenseSchedule?> LoadScheduleAsync(int id)
        {
            return await _context.DefenseSchedules
                .Include(s => s.Topic)
                .Include(s => s.DefenseDay)
                .Include(s => s.Committee)
                    .ThenInclude(c => c!.Members)
                        .ThenInclude(m => m.Lecturer)
                .Include(s => s.Students)
                    .ThenInclude(st => st.Student)
                .FirstOrDefaultAsync(s => s.ScheduleId == id && !s.IsDeleted);
        }

        // Hội đồng chấm của nhóm (lịch bảo vệ)
        private static CommitteeMember? FindMember(DefenseSchedule schedule, int? userId)
        {
            var committee = schedule.Committee;

            if (userId == null || committee == null)
            {
                return null;
            }

            return committee.Members.FirstOrDefault(m => m.LecturerId == userId.Value);
        }

        // Điều kiện chung để nhập / sửa điểm
        private static string? CheckCanScore(DefenseSchedule schedule, int studentId)
        {
            if (schedule.IsResultLocked)
            {
                return "Results are locked. Scores can no longer be changed.";
            }

            if (!schedule.IsPublished || schedule.Status == DefenseRules.ScheduleCancelled)
            {
                return "Schedule is not published or has been cancelled.";
            }

            // BR-EVA-01: chấm trực tiếp trong phiên bảo vệ -> không chấm trước giờ bắt đầu
            if (schedule.StartTime.HasValue && DateTime.Now < schedule.StartTime.Value)
            {
                return "The defense session has not started yet.";
            }

            if (!schedule.Students.Any(st => st.StudentId == studentId))
            {
                return "Student is not in this defense schedule.";
            }

            return null;
        }

        private async Task<List<StudentResultResponse>> BuildResultsAsync(DefenseSchedule schedule)
        {
            var scores = await _context.DefenseScores
                .Include(sc => sc.Lecturer)
                .Where(sc => sc.ScheduleId == schedule.ScheduleId)
                .ToListAsync();

            return schedule.Students
                .OrderBy(st => st.Student?.Fullname)
                .Select(st =>
                {
                    var studentScores = scores
                        .Where(sc => sc.StudentId == st.StudentId)
                        .ToList();

                    // BR-EVA-04, BR-EVA-05: đủ 3 điểm -> điểm cuối = trung bình cộng
                    var finalScore = DefenseRules.CalculateFinalScore(
                        studentScores.Select(sc => sc.Score));

                    return new StudentResultResponse
                    {
                        StudentId = st.StudentId,
                        StudentName = st.Student?.Fullname,
                        StudentEmail = st.Student?.Email,
                        Scores = studentScores.Select(sc => new LecturerScoreResponse
                        {
                            LecturerId = sc.LecturerId,
                            LecturerName = sc.Lecturer?.Fullname,
                            CommitteeRole = sc.CommitteeRole,
                            Score = sc.Score,
                            Comment = sc.Comment
                        }).ToList(),
                        ScoredCount = studentScores.Count,
                        FinalScore = finalScore,
                        IsComplete = finalScore != null
                    };
                })
                .ToList();
        }

        private async Task<StudentResultResponse?> BuildStudentResultAsync(DefenseSchedule schedule, int studentId)
        {
            var results = await BuildResultsAsync(schedule);

            return results.FirstOrDefault(r => r.StudentId == studentId);
        }

        // Phiếu kết quả dạng CSV
        private static string BuildCsv(DefenseSchedule schedule, List<StudentResultResponse> results)
        {
            var sb = new StringBuilder();

            sb.AppendLine("PHIEU KET QUA BAO VE DO AN");
            sb.AppendLine($"De tai,{Csv(schedule.Topic?.Title)}");
            sb.AppendLine($"Ngay bao ve,{schedule.DefenseDay?.DefenseDate:dd/MM/yyyy}");
            sb.AppendLine($"Phong,{Csv(schedule.DefenseDay?.Room)}");
            sb.AppendLine($"Thoi gian,{schedule.StartTime:HH:mm} - {schedule.EndTime:HH:mm}");
            sb.AppendLine($"Trang thai,{(schedule.IsResultLocked ? "Da khoa" : "Chua khoa")}");
            sb.AppendLine();
            sb.AppendLine("STT,Ma SV,Ho ten,Email,Chairman,Reviewer,Supervisor,Diem cuoi,Ket qua");

            var index = 1;

            foreach (var r in results)
            {
                sb.AppendLine(string.Join(",",
                    index++,
                    r.StudentId,
                    Csv(r.StudentName),
                    Csv(r.StudentEmail),
                    FormatScore(r.Scores.FirstOrDefault(s => s.CommitteeRole == DefenseRules.Chairman)?.Score),
                    FormatScore(r.Scores.FirstOrDefault(s => s.CommitteeRole == DefenseRules.Reviewer)?.Score),
                    FormatScore(r.Scores.FirstOrDefault(s => s.CommitteeRole == DefenseRules.Supervisor)?.Score),
                    FormatScore(r.FinalScore),
                    r.IsComplete ? "Hoan tat" : "Chua du diem"));
            }

            return sb.ToString();
        }

        private static string Csv(string? value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }

        private static string FormatScore(decimal? score)
        {
            return score.HasValue
                ? score.Value.ToString("0.00", CultureInfo.InvariantCulture)
                : string.Empty;
        }
    }
}
