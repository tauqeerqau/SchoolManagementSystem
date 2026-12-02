using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SchoolManagement.IntegrationTests.Infrastructure;

namespace SchoolManagement.IntegrationTests;

public sealed class RateLimitingApiTests
{
    [Fact]
    public async Task LoginPolicy_AllowsFiveRequests_ThenReturnsProblemDetails429()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateClient();

        for (var request = 0; request < 5; request++)
        {
            using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { });
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }

        using var limitedResponse = await client.PostAsJsonAsync("/api/v1/auth/login", new { });

        await AssertRateLimitedProblemAsync(limitedResponse);
        Assert.True(limitedResponse.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task RegistrationPolicy_AllowsThreeRequests_ThenReturns429()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateClient();

        for (var request = 0; request < 3; request++)
        {
            using var response = await client.PostAsJsonAsync("/api/v1/auth/register", new { });
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }

        using var limitedResponse = await client.PostAsJsonAsync("/api/v1/auth/register", new { });

        await AssertRateLimitedProblemAsync(limitedResponse);
    }

    [Fact]
    public async Task StudentReadPolicy_AllowsThirtyRequests_ThenReturns429()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateClient();

        for (var request = 0; request < 30; request++)
        {
            using var response = await client.GetAsync("/api/v1/students");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var limitedResponse = await client.GetAsync("/api/v1/students/1");

        await AssertRateLimitedProblemAsync(limitedResponse);
    }

    [Fact]
    public async Task EnrollmentPolicy_AllowsTenRequests_ThenReturns429()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateClient();

        for (var request = 0; request < 10; request++)
        {
            using var response = await client.PostAsJsonAsync(
                "/api/v1/enrollments",
                new { StudentId = 1, CourseId = 1, AcademicYear = 2026 });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        using var limitedResponse = await client.PostAsJsonAsync(
            "/api/v1/enrollments",
            new { StudentId = 1, CourseId = 1, AcademicYear = 2026 });

        await AssertRateLimitedProblemAsync(limitedResponse);
    }

    [Fact]
    public async Task NamedPolicies_HaveIndependentLimits()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateClient();

        for (var request = 0; request < 5; request++)
        {
            using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { });
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
        }

        using var registrationResponse = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { });

        Assert.NotEqual(HttpStatusCode.TooManyRequests, registrationResponse.StatusCode);
    }

    private static async Task AssertRateLimitedProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(429, document.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("detail").GetString()));
    }
}
