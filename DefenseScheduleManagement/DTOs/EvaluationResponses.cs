namespace DefenseScheduleManagement.DTOs
{
    // Kết quả của 1 sinh viên trong 1 phiên bảo vệ
    public class StudentResultResponse
    {
        public int StudentId { get; set; }

        public string? StudentName { get; set; }

        public string? StudentEmail { get; set; }

        public List<LecturerScoreResponse> Scores { get; set; } = new List<LecturerScoreResponse>();

        public int ScoredCount { get; set; }

        // null khi chưa đủ 3 điểm (BR-EVA-04)
        public decimal? FinalScore { get; set; }

        public bool IsComplete { get; set; }
    }

    public class LecturerScoreResponse
    {
        public int? LecturerId { get; set; }

        public string? LecturerName { get; set; }

        public string? CommitteeRole { get; set; }

        public decimal? Score { get; set; }

        public string? Comment { get; set; }
    }
}
