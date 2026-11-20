using System.Security.Claims;
using DefenseScheduleManagement.Helpers;

namespace DefenseScheduleManagement.Tests.Helpers
{
    public class UserClaimsTests
    {
        [Fact]
        public void GetUserId_ValidNameIdentifierClaim_ReturnsId()
        {
            // Arrange
            var user = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "42") }, "Test"));

            // Act
            var userId = UserClaims.GetUserId(user);

            // Assert
            Assert.Equal(42, userId);
        }

        [Fact]
        public void GetUserId_NoClaim_ReturnsNull()
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity());

            Assert.Null(UserClaims.GetUserId(user));
        }

        [Fact]
        public void GetUserId_NonNumericClaim_ReturnsNull()
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "abc") }, "Test"));

            Assert.Null(UserClaims.GetUserId(user));
        }
    }
}
