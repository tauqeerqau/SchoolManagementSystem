using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagement.Api.Enrollments;
using SchoolManagement.Domain;
using SchoolManagement.Infrastructure.Persistence;
using SchoolManagement.Infrastructure.Identity;
using SchoolManagement.IntegrationTests.Infrastructure;

namespace SchoolManagement.IntegrationTests.Enrollments;

public sealed class EnrollmentsApiTests
{
    [Fact]
    public async Task Create_WhenCalledByAdmin_ReturnsCreated()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        var data = await SeedAsync(factory, includeStudent: true, includeCourse: true);

        try
        {
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);
            using var response = await client.PostAsJsonAsync(
                "/api/v1/enrollments",
                CreateRequest(data));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        finally
        {
            await CleanupAsync(factory, data);
        }
    }

    [Fact]
    public async Task Create_WhenCalledByTeacher_ReturnsCreated()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        var data = await SeedAsync(factory, includeStudent: true, includeCourse: true);

        try
        {
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Teacher);
            using var response = await client.PostAsJsonAsync(
                "/api/v1/enrollments",
                CreateRequest(data));

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }
        finally
        {
            await CleanupAsync(factory, data);
        }
    }

    [Fact]
    public async Task Create_WhenCalledByStudent_ReturnsForbidden()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Student);

        using var response = await client.PostAsJsonAsync(
            "/api/v1/enrollments",
            new { StudentId = 1, CourseId = 1, AcademicYear = 2026 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenAnonymous_ReturnsUnauthorized()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/v1/enrollments",
            new { StudentId = 1, CourseId = 1, AcademicYear = 2026 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_WhenRequestIsInvalid_ReturnsBadRequest()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);

        using var response = await client.PostAsJsonAsync(
            "/api/v1/enrollments",
            new { StudentId = 0, CourseId = 1, AcademicYear = 2026 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("StudentId", out _));
    }

    [Fact]
    public async Task Create_WhenStudentDoesNotExist_ReturnsNotFound()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        var data = await SeedAsync(factory, includeStudent: false, includeCourse: true);

        try
        {
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);
            using var response = await client.PostAsJsonAsync(
                "/api/v1/enrollments",
                new { StudentId = int.MaxValue, CourseId = data.CourseId, AcademicYear = 2026 });

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await CleanupAsync(factory, data);
        }
    }

    [Fact]
    public async Task Create_WhenCourseDoesNotExist_ReturnsNotFound()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        var data = await SeedAsync(factory, includeStudent: true, includeCourse: false);

        try
        {
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);
            using var response = await client.PostAsJsonAsync(
                "/api/v1/enrollments",
                new { StudentId = data.StudentId, CourseId = int.MaxValue, AcademicYear = 2026 });

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await CleanupAsync(factory, data);
        }
    }

    [Fact]
    public async Task Create_WhenEnrollmentAlreadyExists_ReturnsConflict()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        var data = await SeedAsync(factory, includeStudent: true, includeCourse: true);

        try
        {
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);
            var request = CreateRequest(data);
            using var firstResponse = await client.PostAsJsonAsync("/api/v1/enrollments", request);
            Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

            using var duplicateResponse = await client.PostAsJsonAsync("/api/v1/enrollments", request);
            Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        }
        finally
        {
            await CleanupAsync(factory, data);
        }
    }

    [Fact]
    public async Task Create_WhenSuccessful_ReturnsCreatedEnrollmentDetails()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        var data = await SeedAsync(factory, includeStudent: true, includeCourse: true);
        var request = CreateRequest(data);

        try
        {
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Teacher);
            using var response = await client.PostAsJsonAsync("/api/v1/enrollments", request);

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var enrollment = await response.Content.ReadFromJsonAsync<EnrollmentResponse>();

            Assert.NotNull(enrollment);
            Assert.True(enrollment.EnrollmentId > 0);
            Assert.Equal(data.StudentId, enrollment.StudentId);
            Assert.Equal(data.CourseId, enrollment.CourseId);
            Assert.Equal(request.AcademicYear, enrollment.AcademicYear);
            Assert.NotEqual(default, enrollment.EnrolledOn);
        }
        finally
        {
            await CleanupAsync(factory, data);
        }
    }

    private static EnrollmentCreateRequest CreateRequest(TestEnrollmentData data) => new()
    {
        StudentId = data.StudentId!.Value,
        CourseId = data.CourseId!.Value,
        AcademicYear = 2026
    };

    private static async Task<TestEnrollmentData> SeedAsync(
        SchoolManagementApiFactory factory,
        bool includeStudent,
        bool includeCourse)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SchoolManagementDbContext>();
        var student = includeStudent
            ? new Student
            {
                FirstName = "Enrollment",
                LastName = "Test",
                Email = $"enrollment.{Guid.NewGuid():N}@example.com",
                DateOfBirth = new DateTime(2008, 6, 12),
                EnrollmentDate = new DateTime(2025, 9, 1),
                IsActive = true
            }
            : null;
        var course = includeCourse
            ? new Course { Name = $"Course {Guid.NewGuid():N}" }
            : null;

        if (student is not null)
        {
            dbContext.Students.Add(student);
        }

        if (course is not null)
        {
            dbContext.Courses.Add(course);
        }

        TestDatabaseSafety.EnsureSafeConnectionString(
            dbContext.Database.GetDbConnection().ConnectionString);
        await dbContext.SaveChangesAsync();

        return new TestEnrollmentData(student?.StudentId, course?.CourseId);
    }

    private static async Task CleanupAsync(
        SchoolManagementApiFactory factory,
        TestEnrollmentData data)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SchoolManagementDbContext>();

        var enrollments = dbContext.Enrollments.Where(enrollment =>
            (data.StudentId.HasValue && enrollment.StudentId == data.StudentId.Value)
            || (data.CourseId.HasValue && enrollment.CourseId == data.CourseId.Value));
        dbContext.Enrollments.RemoveRange(enrollments);

        if (data.StudentId.HasValue)
        {
            var student = await dbContext.Students.FindAsync(data.StudentId.Value);
            if (student is not null)
            {
                dbContext.Students.Remove(student);
            }
        }

        if (data.CourseId.HasValue)
        {
            var course = await dbContext.Courses.FindAsync(data.CourseId.Value);
            if (course is not null)
            {
                dbContext.Courses.Remove(course);
            }
        }

        TestDatabaseSafety.EnsureSafeConnectionString(
            dbContext.Database.GetDbConnection().ConnectionString);
        await dbContext.SaveChangesAsync();
    }

    private sealed record TestEnrollmentData(int? StudentId, int? CourseId);
}
