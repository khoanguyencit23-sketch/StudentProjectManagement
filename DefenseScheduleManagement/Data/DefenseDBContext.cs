using DefenseScheduleManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace DefenseScheduleManagement.Data
{
    public class DefenseDBContext : DbContext
    {
        public DefenseDBContext(DbContextOptions<DefenseDBContext> options)
            : base(options)
        {
        }

        // TẠM (phần của bạn cùng nhóm)
        public DbSet<User> Users { get; set; }

        public DbSet<Topic> Topics { get; set; }

        public DbSet<TopicRegistration> TopicRegistrations { get; set; }

        // Phần của bạn
        public DbSet<DefenseCommittee> DefenseCommittees { get; set; }

        public DbSet<DefenseDay> DefenseDays { get; set; }

        public DbSet<CommitteeMember> CommitteeMembers { get; set; }

        public DbSet<DefenseSchedule> DefenseSchedules { get; set; }

        public DbSet<DefenseScheduleStudent> DefenseScheduleStudents { get; set; }

        // Phần chấm điểm (Defense Evaluation)
        public DbSet<DefenseScore> DefenseScores { get; set; }
    }
}
