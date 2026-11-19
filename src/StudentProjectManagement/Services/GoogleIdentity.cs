namespace StudentProjectManagement.Services;

/// <summary>Only the verified identity claims required by the application are exposed to the auth layer.</summary>
public sealed record GoogleIdentity(
    string Subject,
    string Email,
    string FullName,
    bool EmailVerified);
