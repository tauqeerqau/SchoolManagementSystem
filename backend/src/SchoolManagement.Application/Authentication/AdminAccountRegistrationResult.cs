namespace SchoolManagement.Application.Authentication;

public enum AdminAccountRegistrationStatus
{
    Created,
    DuplicateEmail,
    ValidationFailed,
    Failed
}

public sealed record AdminAccountRegistrationResult(
    AdminAccountRegistrationStatus Status,
    string? UserId,
    IReadOnlyDictionary<string, string[]> ValidationErrors)
{
    public static AdminAccountRegistrationResult Created(string userId) =>
        new(AdminAccountRegistrationStatus.Created, userId, EmptyErrors);

    public static AdminAccountRegistrationResult DuplicateEmail() =>
        new(AdminAccountRegistrationStatus.DuplicateEmail, null, EmptyErrors);

    public static AdminAccountRegistrationResult ValidationFailed(
        IReadOnlyDictionary<string, string[]> errors) =>
        new(AdminAccountRegistrationStatus.ValidationFailed, null, errors);

    public static AdminAccountRegistrationResult Failed() =>
        new(AdminAccountRegistrationStatus.Failed, null, EmptyErrors);

    private static IReadOnlyDictionary<string, string[]> EmptyErrors { get; } =
        new Dictionary<string, string[]>();
}
