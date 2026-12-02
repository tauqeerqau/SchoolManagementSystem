namespace SchoolManagement.Application.Authentication;

public interface IAdminAccountRegistration
{
    Task<AdminAccountRegistrationResult> CreateAdminAccountAsync(
        string firstName,
        string lastName,
        string email,
        string password,
        CancellationToken cancellationToken);
}
