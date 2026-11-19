using DefenseScheduleManagement.Helpers;

namespace DefenseScheduleManagement.Tests.Helpers
{
    // Unit test thuần cho các luật nghiệp vụ (không dùng DB) - mô hình AAA
    public class DefenseRulesTests
    {
        private static readonly DateTime Day = new DateTime(2026, 12, 1);

        [Fact]
        public void IsTimeOverlap_OverlappingRanges_ReturnsTrue()
        {
            // Arrange
            var start1 = Day.AddHours(8);
            var end1 = Day.AddHours(9);
            var start2 = Day.AddHours(8).AddMinutes(30);
            var end2 = Day.AddHours(9).AddMinutes(30);

            // Act
            var result = DefenseRules.IsTimeOverlap(start1, end1, start2, end2);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public void IsTimeOverlap_BackToBackSessions_ReturnsFalse()
        {
            var result = DefenseRules.IsTimeOverlap(
                Day.AddHours(8), Day.AddHours(9),
                Day.AddHours(9), Day.AddHours(10));

            Assert.False(result);
        }

        [Fact]
        public void ValidateScheduleTime_StartAfterEnd_ReturnsError()
        {
            var error = DefenseRules.ValidateScheduleTime(Day.AddHours(10), Day.AddHours(9), Day);

            Assert.NotNull(error);
        }

        [Fact]
        public void ValidateScheduleTime_NotOnDefenseDate_ReturnsError()
        {
            var otherDay = Day.AddDays(1);

            var error = DefenseRules.ValidateScheduleTime(otherDay.AddHours(8), otherDay.AddHours(9), Day);

            Assert.NotNull(error);
        }

        [Fact]
        public void ValidateScheduleTime_TwentyMinutes_ReturnsNull()
        {
            var error = DefenseRules.ValidateScheduleTime(Day.AddHours(8), Day.AddHours(8).AddMinutes(20), Day);

            Assert.Null(error);
        }

        [Fact]
        public void ValidateScheduleTime_NotTwentyMinutes_ReturnsError()
        {
            // BR-DEF-10: mỗi phiên 20 phút
            var error = DefenseRules.ValidateScheduleTime(Day.AddHours(8), Day.AddHours(9), Day);

            Assert.NotNull(error);
        }

        [Fact]
        public void ValidateCommitteeComposition_OnlyTwoMembers_ReturnsError()
        {
            var members = new List<(int, string?)>
            {
                (1, DefenseRules.Chairman),
                (2, DefenseRules.Supervisor)
            };

            var error = DefenseRules.ValidateCommitteeComposition(members, 2);

            Assert.NotNull(error);
        }

        [Fact]
        public void ValidateCommitteeComposition_DuplicateRole_ReturnsError()
        {
            var members = new List<(int, string?)>
            {
                (1, DefenseRules.Chairman),
                (3, DefenseRules.Chairman),
                (2, DefenseRules.Supervisor)
            };

            var error = DefenseRules.ValidateCommitteeComposition(members, 2);

            Assert.NotNull(error);
        }

        [Fact]
        public void ValidateCommitteeComposition_SameLecturerTwoRoles_ReturnsError()
        {
            var members = new List<(int, string?)>
            {
                (1, DefenseRules.Chairman),
                (1, DefenseRules.Reviewer),
                (2, DefenseRules.Supervisor)
            };

            var error = DefenseRules.ValidateCommitteeComposition(members, 2);

            Assert.NotNull(error);
        }

        [Fact]
        public void ValidateCommitteeComposition_SupervisorIsNotTopicSupervisor_ReturnsError()
        {
            var members = new List<(int, string?)>
            {
                (1, DefenseRules.Chairman),
                (3, DefenseRules.Reviewer),
                (4, DefenseRules.Supervisor)
            };

            var error = DefenseRules.ValidateCommitteeComposition(members, 2);

            Assert.NotNull(error);
        }

        [Fact]
        public void ValidateCommitteeComposition_ValidCommittee_ReturnsNull()
        {
            var members = new List<(int, string?)>
            {
                (1, DefenseRules.Chairman),
                (3, DefenseRules.Reviewer),
                (2, DefenseRules.Supervisor)
            };

            var error = DefenseRules.ValidateCommitteeComposition(members, 2);

            Assert.Null(error);
        }

        [Fact]
        public void ValidateMembersForTopic_PartialCommitteeWithCorrectSupervisor_ReturnsNull()
        {
            var members = new List<(int, string?)> { (2, DefenseRules.Supervisor) };

            var error = DefenseRules.ValidateMembersForTopic(members, 2);

            Assert.Null(error);
        }

        [Fact]
        public void ValidateMembersForTopic_TopicSupervisorAsReviewer_ReturnsError()
        {
            var members = new List<(int, string?)> { (2, DefenseRules.Reviewer) };

            var error = DefenseRules.ValidateMembersForTopic(members, 2);

            Assert.NotNull(error);
        }

        [Theory]
        [InlineData("Chairman", true)]
        [InlineData("Reviewer", true)]
        [InlineData("Supervisor", false)]
        public void CanAskQuestion_ByRole_ReturnsExpected(string role, bool expected)
        {
            Assert.Equal(expected, DefenseRules.CanAskQuestion(role));
        }

        [Theory]
        [InlineData("Chairman")]
        [InlineData("Reviewer")]
        [InlineData("Supervisor")]
        public void CanScore_AllCommitteeRoles_ReturnsTrue(string role)
        {
            Assert.True(DefenseRules.CanScore(role));
        }

        [Fact]
        public void CalculateFinalScore_LessThanThreeScores_ReturnsNull()
        {
            var final = DefenseRules.CalculateFinalScore(new decimal?[] { 8m, 9m });

            Assert.Null(final);
        }

        [Fact]
        public void CalculateFinalScore_ThreeScores_ReturnsRoundedAverage()
        {
            // (8.6 + 7.25 + 9) / 3 = 8.2833 -> 8.28
            var final = DefenseRules.CalculateFinalScore(new decimal?[] { 8.6m, 7.25m, 9m });

            Assert.Equal(8.28m, final);
        }

        [Theory]
        [InlineData(-1, false)]
        [InlineData(0, true)]
        [InlineData(10.5, true)]
        [InlineData(100, true)]
        [InlineData(100.5, false)]
        public void IsValidScore_Boundaries_ReturnsExpected(double score, bool expected)
        {
            Assert.Equal(expected, DefenseRules.IsValidScore((decimal)score));
        }
    }
}
