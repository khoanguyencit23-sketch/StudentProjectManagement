using System.Security.Claims;

namespace DefenseScheduleManagement.Helpers
{
    // Lấy thông tin người dùng hiện tại từ JWT (slide ch4: User.FindFirstValue(ClaimTypes.NameIdentifier))
    public static class UserClaims
    {
        public static int? GetUserId(ClaimsPrincipal user)
        {
            var value = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (int.TryParse(value, out var userId))
            {
                return userId;
            }

            return null;
        }
    }
}
