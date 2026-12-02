using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SchoolManagement.Application.Authentication;
using SchoolManagement.Infrastructure.Identity;
using SchoolManagement.UnitTests.Fakes;

namespace SchoolManagement.UnitTests.Identity;

public sealed class AdminAccountRegistrationTests
{
    [Fact]
    public async Task CreateAdminAccountAsync_CreatesHashedPasswordAndAssignsOnlyAdminRole()
    {
        var store = new InMemoryIdentityUserStore();
        var userManager = CreateUserManager(store);
        var registration = new AdminAccountRegistration(userManager);

        var result = await registration.CreateAdminAccountAsync(
            "Ava",
            "Patel",
            "ava.patel@example.com",
            "V3ryStr0ng!Pass",
            CancellationToken.None);

        var user = Assert.Single(store.Users);
        Assert.Equal(AdminAccountRegistrationStatus.Created, result.Status);
        Assert.Equal(user.Id, result.UserId);
        Assert.Equal("Ava", user.FirstName);
        Assert.Equal("Patel", user.LastName);
        Assert.Equal("ava.patel@example.com", user.UserName);
        Assert.Equal("ava.patel@example.com", user.Email);
        Assert.NotEqual("V3ryStr0ng!Pass", user.PasswordHash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            new PasswordHasher<ApplicationUser>().VerifyHashedPassword(
                user,
                user.PasswordHash!,
                "V3ryStr0ng!Pass"));
        Assert.True(await userManager.IsInRoleAsync(user, IdentityRoleNames.Admin));
        Assert.False(await userManager.IsInRoleAsync(user, IdentityRoleNames.Student));
        Assert.False(await userManager.IsInRoleAsync(user, IdentityRoleNames.Teacher));
        Assert.Null(typeof(AdminRegistrationRequest).GetProperty("Role"));
    }

    [Fact]
    public async Task CreateAdminAccountAsync_WeakPasswordReturnsSafeValidationFailure()
    {
        var store = new InMemoryIdentityUserStore();
        var registration = new AdminAccountRegistration(CreateUserManager(store));

        var result = await registration.CreateAdminAccountAsync(
            "Ava",
            "Patel",
            "ava.patel@example.com",
            "weak",
            CancellationToken.None);

        Assert.Equal(AdminAccountRegistrationStatus.ValidationFailed, result.Status);
        Assert.Contains("Password", result.ValidationErrors.Keys);
        Assert.All(
            result.ValidationErrors.Values.SelectMany(messages => messages),
            message => Assert.Equal(
                "The password does not meet the security requirements.",
                message));
        Assert.Empty(store.Users);
    }

    [Fact]
    public async Task CreateAdminAccountAsync_DuplicateEmailReturnsGenericDuplicateOutcome()
    {
        var store = new InMemoryIdentityUserStore();
        var registration = new AdminAccountRegistration(CreateUserManager(store));

        var firstResult = await registration.CreateAdminAccountAsync(
            "Ava",
            "Patel",
            "ava.patel@example.com",
            "V3ryStr0ng!Pass",
            CancellationToken.None);
        var duplicateResult = await registration.CreateAdminAccountAsync(
            "Another",
            "Person",
            "AVA.PATEL@example.com",
            "V3ryStr0ng!Pass",
            CancellationToken.None);

        Assert.Equal(AdminAccountRegistrationStatus.Created, firstResult.Status);
        Assert.Equal(AdminAccountRegistrationStatus.DuplicateEmail, duplicateResult.Status);
        Assert.Empty(duplicateResult.ValidationErrors);
        Assert.Single(store.Users);
    }

    [Fact]
    public async Task CreateAdminAccountAsync_RoleAssignmentFailureRemovesCreatedUser()
    {
        var store = new InMemoryIdentityUserStore { FailRoleAssignment = true };
        var registration = new AdminAccountRegistration(CreateUserManager(store));

        var result = await registration.CreateAdminAccountAsync(
            "Ava",
            "Patel",
            "ava.patel@example.com",
            "V3ryStr0ng!Pass",
            CancellationToken.None);

        Assert.Equal(AdminAccountRegistrationStatus.Failed, result.Status);
        Assert.Empty(store.Users);
    }

    [Fact]
    public async Task BootstrapAsync_CreatesFirstAdminAndDoesNotCreateAnotherOnRepeat()
    {
        var store = new InMemoryIdentityUserStore();
        var userManager = CreateUserManager(store);
        var bootstrapper = new AdminAccountBootstrapper(
            userManager,
            new AdminAccountRegistration(userManager));
        var credentials = new AdminBootstrapCredentials(
            "Ava", "Patel", "ava.patel@example.com", "V3ryStr0ng!Pass");

        var firstResult = await bootstrapper.BootstrapAsync(credentials);
        var secondResult = await bootstrapper.BootstrapAsync(credentials);

        var user = Assert.Single(store.Users);
        Assert.Equal(AdminBootstrapStatus.Created, firstResult);
        Assert.Equal(AdminBootstrapStatus.AlreadyConfigured, secondResult);
        Assert.True(await userManager.IsInRoleAsync(user, IdentityRoleNames.Admin));
        Assert.NotEqual(credentials.Password, user.PasswordHash);

        var login = await new AuthenticateUser(new IdentityUserAuthenticator(userManager)).ExecuteAsync(
            new LoginRequest(credentials.Email, credentials.Password),
            CancellationToken.None);
        Assert.Equal(LoginStatus.Succeeded, login.Status);
        Assert.Contains(
            login.Response!.Roles,
            role => string.Equals(role, IdentityRoleNames.Admin, StringComparison.OrdinalIgnoreCase));
    }

    private static UserManager<ApplicationUser> CreateUserManager(
        InMemoryIdentityUserStore store)
    {
        var options = new IdentityOptions();
        options.User.RequireUniqueEmail = true;

        return new UserManager<ApplicationUser>(
            store,
            Options.Create(options),
            new PasswordHasher<ApplicationUser>(),
            [new UserValidator<ApplicationUser>()],
            [new PasswordValidator<ApplicationUser>()],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }
}
