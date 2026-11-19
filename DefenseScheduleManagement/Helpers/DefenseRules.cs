namespace DefenseScheduleManagement.Helpers
{
    // Gom các luật nghiệp vụ "thuần" (không đụng DB) vào 1 chỗ để controller dùng chung
    // và để viết Unit Test dễ dàng (xUnit).
    public static class DefenseRules
    {
        // ===== Vai trò trong hội đồng (BR-DEF-01) =====
        public const string Chairman = "Chairman";
        public const string Reviewer = "Reviewer";
        public const string Supervisor = "Supervisor";

        public static readonly string[] CommitteeRoles = { Chairman, Reviewer, Supervisor };

        public const int CommitteeSize = 3;

        // BR-DEF-10: mỗi phiên bảo vệ của 1 nhóm kéo dài 20 phút
        public const int DefenseDurationMinutes = 20;

        // ===== Trạng thái =====
        // DefenseSchedule.Status
        public const int ScheduleScheduled = 0;
        public const int ScheduleCompleted = 1;
        public const int ScheduleCancelled = 2;

        // TopicRegistration.Status (0 = Pending, 1 = Approved, 2 = Rejected)
        public const int RegistrationApproved = 1;

        // ===== Thang điểm (BR-EVA-03: nhập 1 điểm, thang 100) =====
        public const decimal MinScore = 0;
        public const decimal MaxScore = 100;

        public static bool IsValidRole(string? role)
        {
            return role != null && CommitteeRoles.Contains(role);
        }

        // BR-DEF-04: cả 3 vai trò đều được chấm điểm
        public static bool CanScore(string? role)
        {
            return IsValidRole(role);
        }

        // BR-DEF-05: chỉ Chairman và Reviewer được đặt câu hỏi
        public static bool CanAskQuestion(string? role)
        {
            return role == Chairman || role == Reviewer;
        }

        // Hai khoảng thời gian [start1, end1) và [start2, end2) có chồng nhau không
        public static bool IsTimeOverlap(DateTime start1, DateTime end1, DateTime start2, DateTime end2)
        {
            return start1 < end2 && start2 < end1;
        }

        // BR-DEF-09, BR-DEF-10: lịch nằm trong ngày bảo vệ và kéo dài đúng 20 phút
        public static string? ValidateScheduleTime(DateTime? startTime, DateTime? endTime, DateTime defenseDate)
        {
            if (startTime == null || endTime == null)
            {
                return "StartTime and EndTime are required.";
            }

            if (startTime.Value >= endTime.Value)
            {
                return "StartTime must be earlier than EndTime.";
            }

            if (startTime.Value.Date != defenseDate.Date || endTime.Value.Date != defenseDate.Date)
            {
                return "StartTime and EndTime must be on the defense date.";
            }

            if (endTime.Value - startTime.Value != TimeSpan.FromMinutes(DefenseDurationMinutes))
            {
                return $"Each defense session lasts {DefenseDurationMinutes} minutes.";
            }

            return null;
        }

        // BR-DEF-01, BR-DEF-03, BR-DEF-06: kiểm tra hội đồng đã đầy đủ và hợp lệ chưa
        public static string? ValidateCommitteeComposition(
            IEnumerable<(int LecturerId, string? Role)> members,
            int? topicSupervisorId)
        {
            var list = members.ToList();

            if (list.Count != CommitteeSize)
            {
                return "Committee must have exactly 3 lecturers.";
            }

            if (list.Any(m => !IsValidRole(m.Role)))
            {
                return "Committee role must be Chairman, Reviewer or Supervisor.";
            }

            if (list.Select(m => m.Role).Distinct().Count() != CommitteeSize)
            {
                return "Committee must have 1 Chairman, 1 Reviewer and 1 Supervisor.";
            }

            if (list.Select(m => m.LecturerId).Distinct().Count() != CommitteeSize)
            {
                return "The three positions must be held by three different lecturers.";
            }

            var supervisor = list.First(m => m.Role == Supervisor);

            if (topicSupervisorId == null || supervisor.LecturerId != topicSupervisorId.Value)
            {
                return "Supervisor must be the supervisor of the topic.";
            }

            return null;
        }

        // BR-DEF-03: dùng khi hội đồng có thể chưa đủ người.
        // Supervisor (nếu đã có) phải là GVHD của đề tài; GVHD không được giữ vai trò khác.
        public static string? ValidateMembersForTopic(
            IEnumerable<(int LecturerId, string? Role)> members,
            int? topicSupervisorId)
        {
            foreach (var member in members)
            {
                if (member.Role == Supervisor && member.LecturerId != topicSupervisorId)
                {
                    return "Supervisor of the committee must be the supervisor of the topic.";
                }

                if (member.Role != Supervisor && member.LecturerId == topicSupervisorId)
                {
                    return "The topic supervisor must take the Supervisor role.";
                }
            }

            return null;
        }

        public static bool IsValidScore(decimal score)
        {
            return score >= MinScore && score <= MaxScore;
        }

        // BR-EVA-04, BR-EVA-05: đủ 3 điểm mới tính, điểm cuối = trung bình cộng 3 điểm
        public static decimal? CalculateFinalScore(IEnumerable<decimal?> lecturerScores)
        {
            var list = lecturerScores
                .Where(s => s.HasValue)
                .Select(s => s!.Value)
                .ToList();

            if (list.Count != CommitteeSize)
            {
                return null;
            }

            return Math.Round(list.Average(), 2);
        }
    }
}
