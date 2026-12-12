namespace StudentProjectManagement.Services.Interfaces;

public interface IEmailSender
{
    Task SendEmailAsync(
        string recipient,
        string subject,
        string plainTextBody,
        CancellationToken cancellationToken = default);
}
