namespace SchoolManagement.Application.Authentication;

public enum AdminRegistrationStatus
{
    Succeeded,
    DuplicateEmail,
    ValidationFailed,
    Failed
}

public sealed record AdminRegistrationResult(
    AdminRegistrationStatus Status,
    AdminRegistrationResponse? Response,
    IReadOnlyDictionary<string, string[]> ValidationErrors)
{
    public static AdminRegistrationResult Succeeded(
        AdminRegistrationResponse response) =>
        new(AdminRegistrationStatus.Succeeded, response, EmptyErrors);

    public static AdminRegistrationResult DuplicateEmail() =>
        new(AdminRegistrationStatus.DuplicateEmail, null, EmptyErrors);

    public static AdminRegistrationResult ValidationFailed(
        IReadOnlyDictionary<string, string[]> errors) =>
        new(AdminRegistrationStatus.ValidationFailed, null, errors);

    public static AdminRegistrationResult Failed() =>
        new(AdminRegistrationStatus.Failed, null, EmptyErrors);

    private static IReadOnlyDictionary<string, string[]> EmptyErrors { get; } =
        new Dictionary<string, string[]>();
}
