namespace StudentProjectManagement.Models;

public sealed class GoogleAuthOptions
{
    public const string SectionName = "Google";

    /// <summary>
    /// OAuth 2.0 Web application Client ID. This is a public identifier, not a client secret.
    /// </summary>
    public string ClientId { get; set; } = string.Empty;
}
