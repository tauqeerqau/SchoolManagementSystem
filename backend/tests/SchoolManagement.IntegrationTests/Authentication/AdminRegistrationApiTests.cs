using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SchoolManagement.Api.Authentication;
using SchoolManagement.Application.Authentication;
using SchoolManagement.IntegrationTests.Infrastructure;

namespace SchoolManagement.IntegrationTests.Authentication;

public sealed class AdminRegistrationApiTests
{
    [Fact]
    public async Task PostRegister_AdminCanCreateAdminAndReceivesSafeResponse()
    {
        var registration = new FakeAdminAccountRegistration(
            AdminAccountRegistrationResult.Created("admin-user-42"));
        using var factory = CreateFactory(registration);
        using var client = CreateAuthenticatedClient(factory, "Admin");

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", ValidRequest());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<AdminRegistrationResponse>();
        Assert.Equal(
            new AdminRegistrationResponse("admin-user-42", "Ava", "Patel", "ava.patel@example.com"),
            body);
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Password", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Role", json, StringComparison.OrdinalIgnoreCase);
        Assert.True(registration.Called);
    }

    [Fact]
    public async Task PostRegister_UnauthenticatedRequestReturns401()
    {
        var registration = new FakeAdminAccountRegistration(AdminAccountRegistrationResult.Failed());
        using var factory = CreateFactory(registration);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", ValidRequest());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(registration.Called);
    }

    [Theory]
    [InlineData("Teacher")]
    [InlineData("Student")]
    public async Task PostRegister_NonAdminRequestReturns403(string role)
    {
        var registration = new FakeAdminAccountRegistration(AdminAccountRegistrationResult.Failed());
        using var factory = CreateFactory(registration);
        using var client = CreateAuthenticatedClient(factory, role);

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", ValidRequest());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(registration.Called);
    }

    [Fact]
    public async Task PostRegister_CannotChooseRoleFromRequest()
    {
        var registration = new FakeAdminAccountRegistration(
            AdminAccountRegistrationResult.Created("admin-user-42"));
        using var factory = CreateFactory(registration);
        using var client = CreateAuthenticatedClient(factory, "Admin");
        var request = ValidRequest();
        request["Role"] = "Student";

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Null(typeof(AdminRegistrationRequest).GetProperty("Role"));
        Assert.True(registration.Called);
    }

    [Fact]
    public async Task PostRegister_PasswordMismatchReturns400()
    {
        var registration = new FakeAdminAccountRegistration(AdminAccountRegistrationResult.Failed());
        using var factory = CreateFactory(registration);
        using var client = CreateAuthenticatedClient(factory, "Admin");
        var request = ValidRequest();
        request["ConfirmPassword"] = "Different!Pass1";

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(registration.Called);
    }

    [Fact]
    public async Task PostRegister_DuplicateEmailReturns409()
    {
        var registration = new FakeAdminAccountRegistration(
            AdminAccountRegistrationResult.DuplicateEmail());
        using var factory = CreateFactory(registration);
        using var client = CreateAuthenticatedClient(factory, "Admin");

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", ValidRequest());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("ava.patel@example.com", json, StringComparison.OrdinalIgnoreCase);
    }

    private static WebApplicationFactory<global::Program> CreateFactory(
        FakeAdminAccountRegistration registration) =>
        new SchoolManagementApiFactory().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAdminAccountRegistration>();
                services.AddSingleton<IAdminAccountRegistration>(registration);
            }));

    private static HttpClient CreateAuthenticatedClient(
        WebApplicationFactory<global::Program> factory,
        string role)
    {
        var client = factory.CreateClient();
        var token = factory.Services.GetRequiredService<IAccessTokenGenerator>().Generate(
            "registration-test-user",
            "admin@example.com",
            "Registration",
            "Test",
            [role]);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token.Token);
        return client;
    }

    private static Dictionary<string, string> ValidRequest() => new()
    {
        ["FirstName"] = "Ava",
        ["LastName"] = "Patel",
        ["Email"] = "ava.patel@example.com",
        ["Password"] = "V3ryStr0ng!Pass",
        ["ConfirmPassword"] = "V3ryStr0ng!Pass"
    };

    private sealed class FakeAdminAccountRegistration(
        AdminAccountRegistrationResult result) : IAdminAccountRegistration
    {
        public bool Called { get; private set; }

        public Task<AdminAccountRegistrationResult> CreateAdminAccountAsync(
            string firstName,
            string lastName,
            string email,
            string password,
            CancellationToken cancellationToken)
        {
            Called = true;
            return Task.FromResult(result);
        }
    }
}
