namespace SchoolManagement.Application.Authentication;

public sealed class RegisterAdmin(IAdminAccountRegistration accountRegistration)
{
    public async Task<AdminRegistrationResult> ExecuteAsync(
        AdminRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
        {
            return AdminRegistrationResult.ValidationFailed(
                new Dictionary<string, string[]>
                {
                    [nameof(request.ConfirmPassword)] = ["The passwords do not match."]
                });
        }

        cancellationToken.ThrowIfCancellationRequested();
        var result = await accountRegistration.CreateAdminAccountAsync(
            request.FirstName, request.LastName, request.Email, request.Password, cancellationToken);

        return result.Status switch
        {
            AdminAccountRegistrationStatus.Created => AdminRegistrationResult.Succeeded(
                new AdminRegistrationResponse(result.UserId!, request.FirstName, request.LastName, request.Email)),
            AdminAccountRegistrationStatus.DuplicateEmail => AdminRegistrationResult.DuplicateEmail(),
            AdminAccountRegistrationStatus.ValidationFailed =>
                AdminRegistrationResult.ValidationFailed(result.ValidationErrors),
            _ => AdminRegistrationResult.Failed()
        };
    }
}
