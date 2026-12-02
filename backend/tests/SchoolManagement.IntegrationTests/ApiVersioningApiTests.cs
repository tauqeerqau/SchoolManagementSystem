using System.Net;
using System.Text.Json;
using SchoolManagement.IntegrationTests.Infrastructure;

namespace SchoolManagement.IntegrationTests;

public sealed class ApiVersioningApiTests
{
    [Fact]
    public async Task UnsupportedVersion_ReturnsNotFound()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateAuthenticatedClient("Admin");

        using var response = await client.GetAsync("/api/v2/students");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SwaggerDocument_ListsVersionedRoutes()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");

        Assert.True(paths.TryGetProperty("/api/v1/students", out _));
        Assert.True(paths.TryGetProperty("/api/v1/students/{id}", out _));
        Assert.True(paths.TryGetProperty("/api/v1/auth/login", out _));
        Assert.True(paths.TryGetProperty("/api/v1/enrollments", out _));
    }
}
