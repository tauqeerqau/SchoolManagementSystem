using Microsoft.AspNetCore.Identity;
using SchoolManagement.Application.Authentication;

namespace SchoolManagement.Infrastructure.Identity;

public sealed record AdminBootstrapCredentials(
    string FirstName,
    string LastName,
    string Email,
    string Password);

public enum AdminBootstrapStatus
{
    Created,
    AlreadyConfigured
}

public sealed class AdminAccountBootstrapper(
    UserManager<ApplicationUser> userManager,
    IAdminAccountRegistration registration)
{
    public async Task<AdminBootstrapStatus> BootstrapAsync(
        AdminBootstrapCredentials credentials,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var existingAdmins = await userManager.GetUsersInRoleAsync(IdentityRoleNames.Admin);
        if (existingAdmins.Count > 0)
        {
            return AdminBootstrapStatus.AlreadyConfigured;
        }

        var result = await registration.CreateAdminAccountAsync(
            credentials.FirstName,
            credentials.LastName,
            credentials.Email,
            credentials.Password,
            cancellationToken);

        if (result.Status == AdminAccountRegistrationStatus.Created)
        {
            return AdminBootstrapStatus.Created;
        }

        throw new InvalidOperationException(
            result.Status == AdminAccountRegistrationStatus.DuplicateEmail
                ? "The configured bootstrap email already belongs to an account, and no Admin exists."
                : "Admin bootstrap failed. Check the supplied profile and password against Identity requirements.");
    }
}
