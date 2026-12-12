namespace StudentProjectManagement.Models;

public sealed class OtpOptions
{
    public const string SectionName = "Otp";

    public int Length { get; set; } = 6;
    public int ExpirationMinutes { get; set; } = 5;
    public int MaxAttempts { get; set; } = 5;
    public int ResendIntervalSeconds { get; set; } = 60;
    public int LockoutMinutes { get; set; } = 5;
    public string HashKey { get; set; } = string.Empty;
}
