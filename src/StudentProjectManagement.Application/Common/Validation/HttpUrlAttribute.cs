using System.ComponentModel.DataAnnotations;

namespace StudentProjectManagement.Application.Common.Validation;

/// <summary>Quy tắc nộp bài: chỉ chấp nhận đường dẫn http/https tuyệt đối.</summary>
public static class SubmissionUrlRules
{
    public const int MaxLength = 1000;

    public static bool IsValid(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var trimmed = url.Trim();
        return trimmed.Length <= MaxLength
               && Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class HttpUrlAttribute : ValidationAttribute
{
    public HttpUrlAttribute() : base("{0} must be a valid http or https URL.")
    {
    }

    /// <summary>null được xem là hợp lệ (dùng [Required] nếu bắt buộc); chuỗi khác null phải là URL http/https.</summary>
    public override bool IsValid(object? value) => value is null || (value is string text && SubmissionUrlRules.IsValid(text));
}
