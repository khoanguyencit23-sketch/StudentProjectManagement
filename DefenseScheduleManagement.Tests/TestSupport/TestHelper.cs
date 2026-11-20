using System.Security.Claims;
using DefenseScheduleManagement.Data;
using DefenseScheduleManagement.DTOs;
using DefenseScheduleManagement.Helpers;
using DefenseScheduleManagement.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Tests.TestSupport
{
    public static class TestHelper
    {
        // Mỗi test dùng 1 database InMemory riêng
        public static DefenseDBContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<DefenseDBContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new DefenseDBContext(options);
        }

        // Giả lập người dùng đã đăng nhập (claims giống JWT thật)
        public static void SetUser(ControllerBase controller, int userId, string role)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, role)
            };

            var identity = new ClaimsIdentity(claims, "TestAuth");

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            };
        }

        // Đọc property của object ẩn danh trả về từ controller
        public static T? GetValue<T>(object? obj, string propertyName)
        {
            var property = obj!.GetType().GetProperty(propertyName);

            return (T?)property!.GetValue(obj);
        }
    }

    public static class TestData
    {
        public const int AdminId = 1;
        public const int SupervisorId = 2;      // GVHD của Topic1
        public const int ChairmanId = 3;        // GVHD của TopicNoStudents
        public const int ReviewerId = 4;        // GVHD của TopicOtherSupervisor
        public const int OtherLecturerId = 5;

        public const int Student1Id = 10;       // Approved - Topic1
        public const int Student2Id = 11;       // Approved - Topic1
        public const int Student3Id = 12;       // Approved - Topic2
        public const int PendingStudentId = 13; // Pending  - Topic1
        public const int Student5Id = 14;       // Approved - TopicOtherSupervisor

        public const int Topic1Id = 100;
        public const int Topic2Id = 101;
        public const int TopicNoStudentsId = 102;
        public const int TopicOtherSupervisorId = 103;

        public const int DefenseDayId = 1;
        public const int ScheduleId = 1;
        public const int CommitteeId = 1;

        // Ngày bảo vệ là hôm qua -> phiên đã bắt đầu, được phép chấm điểm (BR-EVA-01)
        public static readonly DateTime DefenseDate = DateTime.Today.AddDays(-1);

        public static void SeedBasic(DefenseDBContext db)
        {
            db.Users.AddRange(
                NewUser(AdminId, "System Admin", "Admin"),
                NewUser(SupervisorId, "GV Huong Dan", "Lecturer"),
                NewUser(ChairmanId, "GV Chu Tich", "Lecturer"),
                NewUser(ReviewerId, "GV Phan Bien", "Lecturer"),
                NewUser(OtherLecturerId, "GV Khac", "Lecturer"),
                NewUser(Student1Id, "Nguyen Van A", "Student"),
                NewUser(Student2Id, "Tran Thi B", "Student"),
                NewUser(Student3Id, "Le Van C", "Student"),
                NewUser(PendingStudentId, "Pham Van D", "Student"),
                NewUser(Student5Id, "Vo Thi E", "Student"));

            db.Topics.AddRange(
                new Topic { TopicId = Topic1Id, Title = "AI Chatbot", SupervisorId = SupervisorId, Status = 1 },
                // Topic1, Topic2 cùng GVHD -> bảo vệ được trong cùng 1 ngày (cùng hội đồng)
                new Topic { TopicId = Topic2Id, Title = "IoT Smart Home", SupervisorId = SupervisorId, Status = 1 },
                new Topic { TopicId = TopicNoStudentsId, Title = "Cloud Backup", SupervisorId = ChairmanId, Status = 0 },
                new Topic { TopicId = TopicOtherSupervisorId, Title = "Web Portal", SupervisorId = ReviewerId, Status = 1 });

            db.TopicRegistrations.AddRange(
                new TopicRegistration { RegistrationId = 1, TopicId = Topic1Id, StudentId = Student1Id, Status = 1 },
                new TopicRegistration { RegistrationId = 2, TopicId = Topic1Id, StudentId = Student2Id, Status = 1 },
                new TopicRegistration { RegistrationId = 3, TopicId = Topic2Id, StudentId = Student3Id, Status = 1 },
                new TopicRegistration { RegistrationId = 4, TopicId = Topic1Id, StudentId = PendingStudentId, Status = 0 },
                new TopicRegistration { RegistrationId = 5, TopicId = TopicOtherSupervisorId, StudentId = Student5Id, Status = 1 });

            // Hội đồng 1 (thành viên thêm ở SeedSchedule)
            db.DefenseCommittees.Add(new DefenseCommittee
            {
                CommitteeId = CommitteeId,
                Name = "Hoi dong 1"
            });

            db.DefenseDays.Add(new DefenseDay
            {
                DefenseDayId = DefenseDayId,
                DefenseDate = DefenseDate,
                Room = "A.101"
            });


            db.SaveChanges();
        }

        // memberCount thành viên cho hội đồng 1 (Chairman, Reviewer, Supervisor) + lịch của Topic1, 08:00 - 08:20
        public static void SeedSchedule(DefenseDBContext db, int memberCount = 3, bool publish = true, bool withStudents = true)
        {
            var members = new List<CommitteeMember>
            {
                new CommitteeMember { CommitteeMemberId = 1, CommitteeId = CommitteeId, LecturerId = ChairmanId, Role = DefenseRules.Chairman },
                new CommitteeMember { CommitteeMemberId = 2, CommitteeId = CommitteeId, LecturerId = ReviewerId, Role = DefenseRules.Reviewer },
                new CommitteeMember { CommitteeMemberId = 3, CommitteeId = CommitteeId, LecturerId = SupervisorId, Role = DefenseRules.Supervisor }
            };

            db.CommitteeMembers.AddRange(members.Take(memberCount));

            db.DefenseSchedules.Add(new DefenseSchedule
            {
                ScheduleId = ScheduleId,
                TopicId = Topic1Id,
                DefenseDayId = DefenseDayId,
                CommitteeId = CommitteeId,
                StartTime = DefenseDate.AddHours(8),
                EndTime = DefenseDate.AddHours(8).AddMinutes(20),
                Location = "A.101",
                Status = DefenseRules.ScheduleScheduled,
                IsPublished = publish
            });

            if (withStudents)
            {
                db.DefenseScheduleStudents.AddRange(
                    new DefenseScheduleStudent { DefenseScheduleStudentId = 1, ScheduleId = ScheduleId, StudentId = Student1Id },
                    new DefenseScheduleStudent { DefenseScheduleStudentId = 2, ScheduleId = ScheduleId, StudentId = Student2Id });
            }

            db.SaveChanges();
        }

        public static ScoreRequest Score(decimal score)
        {
            return new ScoreRequest { Score = score, Comment = "Good" };
        }

        private static User NewUser(int id, string name, string role)
        {
            return new User
            {
                UserId = id,
                Fullname = name,
                Email = $"user{id}@eiu.edu.vn",
                Role = role,
                IsActive = true,
                IsDeleted = false
            };
        }
    }
}
