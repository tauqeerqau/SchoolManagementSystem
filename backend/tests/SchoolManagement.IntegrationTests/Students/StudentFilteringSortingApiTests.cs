using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SchoolManagement.Application.Students;
using SchoolManagement.Domain;
using SchoolManagement.Infrastructure.Identity;
using SchoolManagement.Infrastructure.Persistence;
using SchoolManagement.IntegrationTests.Infrastructure;

namespace SchoolManagement.IntegrationTests.Students;

public sealed class StudentFilteringSortingApiTests
{
    [Fact]
    public async Task GetAll_AppliesFiltersInTheDatabase()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SchoolManagementDbContext>();
        var token = Guid.NewGuid().ToString("N");
        var schoolClass = new SchoolClass { Name = $"Filter {token}" };
        var students = new[]
        {
            CreateStudent($"First{token}", "TargetLast", $"target.{token}@example.com", true, schoolClass),
            CreateStudent("Other", $"Last{token}", $"other.{token}@example.com", false, schoolClass),
            CreateStudent("Other", "Else", $"else.{token}@example.com", true, null)
        };

        try
        {
            dbContext.Classes.Add(schoolClass);
            dbContext.Students.AddRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();

            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);

            await AssertIdsAsync(client, $"?name={Uri.EscapeDataString($"irst{token}")}", students[0].StudentId);
            await AssertIdsAsync(client, $"?name={Uri.EscapeDataString("argetLas")}", students[0].StudentId);
            await AssertIdsAsync(
                client,
                $"?name={Uri.EscapeDataString($" irst{token} ")}",
                students[0].StudentId);
            await AssertIdsAsync(client, $"?email={Uri.EscapeDataString(students[0].Email)}", students[0].StudentId);
            await AssertIdsAsync(
                client,
                $"?email={Uri.EscapeDataString($" {students[0].Email} ")}",
                students[0].StudentId);
            await AssertIdsAsync(client, $"?email={Uri.EscapeDataString(token)}");
            await AssertIdsAsync(client, $"?classId={schoolClass.ClassId}", students[0].StudentId, students[1].StudentId);
            await AssertIdsAsync(client, $"?name={Uri.EscapeDataString(token)}&isActive=true", students[0].StudentId);
            await AssertIdsAsync(client, $"?name={Uri.EscapeDataString(token)}&isActive=false", students[1].StudentId);
            await AssertIdsAsync(
                client,
                $"?name={Uri.EscapeDataString($"irst{token}")}&classId={schoolClass.ClassId}&isActive=true&email={Uri.EscapeDataString(students[0].Email)}",
                students[0].StudentId);
            await AssertIdsAsync(client, $"?name=missing-{token}");
        }
        finally
        {
            dbContext.Students.RemoveRange(students);
            dbContext.Classes.Remove(schoolClass);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task GetAll_SortsAllSupportedFieldsAndUsesStudentIdForTies()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SchoolManagementDbContext>();
        var token = Guid.NewGuid().ToString("N");
        var students = new[]
        {
            CreateStudent($"Bravo{token}", $"Echo{token}", $"b.{token}@example.com", true, null),
            CreateStudent($"Alpha{token}", $"Zulu{token}", $"d.{token}@example.com", true, null),
            CreateStudent($"Bravo{token}", $"Echo{token}", $"a.{token}@example.com", true, null),
            CreateStudent($"Charlie{token}", $"Delta{token}", $"c.{token}@example.com", true, null)
        };

        try
        {
            dbContext.Students.AddRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();

            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);
            var defaultIds = await GetIdsAsync(client, string.Empty);
            var databaseDefaultIds = await dbContext.Students
                .AsNoTracking()
                .OrderBy(student => student.StudentId)
                .Select(student => student.StudentId)
                .ToArrayAsync();
            Assert.Equal(databaseDefaultIds, defaultIds);

            foreach (var direction in new[] { "asc", "desc" })
            {
                foreach (var field in new[] { "studentId", "firstName", "lastName", "email" })
                {
                    var actual = await GetIdsAsync(
                        client,
                        $"?name={Uri.EscapeDataString(token)}&sortBy={field}&sortDirection={direction}");
                    var ordered = field switch
                    {
                        "studentId" when direction == "asc" => students.OrderBy(student => student.StudentId),
                        "studentId" => students.OrderByDescending(student => student.StudentId),
                        "firstName" when direction == "asc" => students.OrderBy(student => student.FirstName).ThenBy(student => student.StudentId),
                        "firstName" => students.OrderByDescending(student => student.FirstName).ThenByDescending(student => student.StudentId),
                        "lastName" when direction == "asc" => students.OrderBy(student => student.LastName).ThenBy(student => student.StudentId),
                        "lastName" => students.OrderByDescending(student => student.LastName).ThenByDescending(student => student.StudentId),
                        "email" when direction == "asc" => students.OrderBy(student => student.Email).ThenBy(student => student.StudentId),
                        _ => students.OrderByDescending(student => student.Email).ThenByDescending(student => student.StudentId)
                    };

                    Assert.Equal(ordered.Select(student => student.StudentId), actual);
                }
            }
        }
        finally
        {
            dbContext.Students.RemoveRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
        }
    }

    [Theory]
    [InlineData("sortBy=unknown")]
    [InlineData("sortBy=999")]
    [InlineData("sortDirection=sideways")]
    [InlineData("sortDirection=999")]
    [InlineData("sortBy=")]
    [InlineData("sortDirection=")]
    public async Task GetAll_WhenSortParameterIsInvalid_ReturnsBadRequest(string query)
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);

        using var response = await client.GetAsync($"/api/v1/students?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static Student CreateStudent(
        string firstName,
        string lastName,
        string email,
        bool isActive,
        SchoolClass? schoolClass) => new()
    {
        FirstName = firstName,
        LastName = lastName,
        Email = email,
        DateOfBirth = new DateTime(2008, 6, 12),
        EnrollmentDate = new DateTime(2025, 9, 1),
        IsActive = isActive,
        SchoolClass = schoolClass
    };

    private static async Task AssertIdsAsync(
        HttpClient client,
        string query,
        params int[] expectedIds)
    {
        var actualIds = await GetIdsAsync(client, query);
        Assert.Equal(expectedIds.Order(), actualIds.Order());
    }

    private static async Task<int[]> GetIdsAsync(HttpClient client, string query)
    {
        using var response = await client.GetAsync($"/api/v1/students{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var students = await response.Content.ReadFromJsonAsync<StudentDto[]>();
        Assert.NotNull(students);
        return students.Select(student => student.StudentId).ToArray();
    }

    private static void EnsureSafe(SchoolManagementDbContext dbContext) =>
        TestDatabaseSafety.EnsureSafeConnectionString(
            dbContext.Database.GetDbConnection().ConnectionString);
}
