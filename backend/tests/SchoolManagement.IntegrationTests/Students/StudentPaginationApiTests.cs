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

public sealed class StudentPaginationApiTests
{
    [Fact]
    public async Task Search_ReturnsFirstSecondFinalAndOutOfRangePages()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SchoolManagementDbContext>();
        var marker = Guid.NewGuid().ToString("N");
        var students = Enumerable.Range(0, 5)
            .Select(index => CreateStudent($"Student{marker}", $"Last{index}", marker))
            .ToArray();

        try
        {
            dbContext.Students.AddRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);

            var firstPage = await GetPageAsync(client, $"?name={marker}&pageNumber=1&pageSize=2");
            var secondPage = await GetPageAsync(client, $"?name={marker}&pageNumber=2&pageSize=2");
            var finalPage = await GetPageAsync(client, $"?name={marker}&pageNumber=3&pageSize=2");
            var outOfRangePage = await GetPageAsync(client, $"?name={marker}&pageNumber=4&pageSize=2");
            var orderedIds = students.OrderBy(student => student.StudentId)
                .Select(student => student.StudentId)
                .ToArray();

            AssertPage(firstPage, 1, 2, 5, 3);
            Assert.Equal(orderedIds[..2], firstPage.Items.Select(student => student.StudentId));
            AssertPage(secondPage, 2, 2, 5, 3);
            Assert.Equal(orderedIds[2..4], secondPage.Items.Select(student => student.StudentId));
            AssertPage(finalPage, 3, 2, 5, 3);
            Assert.Equal(orderedIds[4..], finalPage.Items.Select(student => student.StudentId));
            AssertPage(outOfRangePage, 4, 2, 5, 3);
            Assert.Empty(outOfRangePage.Items);
        }
        finally
        {
            dbContext.Students.RemoveRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Search_UsesDefaultsAndAcceptsMaximumPageSize()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SchoolManagementDbContext>();
        var marker = Guid.NewGuid().ToString("N");
        var students = Enumerable.Range(0, 55)
            .Select(index => CreateStudent($"Student{marker}", $"Last{index:D2}", marker))
            .ToArray();

        try
        {
            dbContext.Students.AddRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);

            var defaultPage = await GetPageAsync(client, $"?name={marker}");
            var maximumPage = await GetPageAsync(
                client,
                $"?name={marker}&pageNumber=1&pageSize={StudentSearchQuery.MaximumPageSize}");
            var maximumFinalPage = await GetPageAsync(
                client,
                $"?name={marker}&pageNumber=2&pageSize={StudentSearchQuery.MaximumPageSize}");

            AssertPage(defaultPage, 1, 10, 55, 6);
            Assert.Equal(10, defaultPage.Items.Count);
            AssertPage(maximumPage, 1, 50, 55, 2);
            Assert.Equal(50, maximumPage.Items.Count);
            AssertPage(maximumFinalPage, 2, 50, 55, 2);
            Assert.Equal(5, maximumFinalPage.Items.Count);
        }
        finally
        {
            dbContext.Students.RemoveRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Search_FiltersBeforeCountingAndPagination()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SchoolManagementDbContext>();
        var marker = Guid.NewGuid().ToString("N");
        var schoolClass = new SchoolClass { Name = $"Pagination {marker}" };
        var students = new[]
        {
            CreateStudent($"Name{marker}", "Alpha", marker, true, schoolClass),
            CreateStudent($"Name{marker}", "Charlie", marker, true, schoolClass),
            CreateStudent($"Name{marker}", "Bravo", marker, false, schoolClass),
            CreateStudent($"Name{marker}", "Delta", marker, true)
        };

        try
        {
            dbContext.Classes.Add(schoolClass);
            dbContext.Students.AddRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);
            var query = $"?name={marker}&classId={schoolClass.ClassId}&isActive=true&pageSize=1&sortBy=lastName&sortDirection=desc";

            var first = await GetPageAsync(client, query + "&pageNumber=1");
            var second = await GetPageAsync(client, query + "&pageNumber=2");

            AssertPage(first, 1, 1, 2, 2);
            Assert.Equal(students[1].StudentId, Assert.Single(first.Items).StudentId);
            AssertPage(second, 2, 1, 2, 2);
            Assert.Equal(students[0].StudentId, Assert.Single(second.Items).StudentId);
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
    public async Task Search_AppliesStableAscendingAndDescendingSortingAcrossPages()
    {
        using var factory = new SchoolManagementApiFactory();
        await TestDatabaseInitializer.InitializeAsync(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SchoolManagementDbContext>();
        var marker = Guid.NewGuid().ToString("N");
        var students = new[]
        {
            CreateStudent($"Name{marker}", "Equal", marker),
            CreateStudent($"Name{marker}", "Alpha", marker),
            CreateStudent($"Name{marker}", "Equal", marker),
            CreateStudent($"Name{marker}", "Zulu", marker)
        };

        try
        {
            dbContext.Students.AddRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
            using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);
            var ascPage1 = await GetPageAsync(
                client,
                $"?name={marker}&pageSize=2&sortBy=lastName&sortDirection=asc&pageNumber=1");
            var ascPage2 = await GetPageAsync(
                client,
                $"?name={marker}&pageSize=2&sortBy=lastName&sortDirection=asc&pageNumber=2");
            var descPage1 = await GetPageAsync(
                client,
                $"?name={marker}&pageSize=2&sortBy=lastName&sortDirection=desc&pageNumber=1");
            var descPage2 = await GetPageAsync(
                client,
                $"?name={marker}&pageSize=2&sortBy=lastName&sortDirection=desc&pageNumber=2");

            var ascending = students.OrderBy(student => student.LastName)
                .ThenBy(student => student.StudentId)
                .Select(student => student.StudentId)
                .ToArray();
            var descending = students.OrderByDescending(student => student.LastName)
                .ThenByDescending(student => student.StudentId)
                .Select(student => student.StudentId)
                .ToArray();

            Assert.Equal(ascending[..2], ascPage1.Items.Select(student => student.StudentId));
            Assert.Equal(ascending[2..], ascPage2.Items.Select(student => student.StudentId));
            Assert.Equal(descending[..2], descPage1.Items.Select(student => student.StudentId));
            Assert.Equal(descending[2..], descPage2.Items.Select(student => student.StudentId));
        }
        finally
        {
            dbContext.Students.RemoveRange(students);
            EnsureSafe(dbContext);
            await dbContext.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Search_WhenThereAreNoMatches_ReturnsZeroPages()
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);

        var page = await GetPageAsync(client, $"?name={Guid.NewGuid():N}");

        AssertPage(page, 1, 10, 0, 0);
        Assert.Empty(page.Items);
    }

    [Theory]
    [InlineData("pageNumber=0")]
    [InlineData("pageNumber=-1")]
    [InlineData("pageNumber=invalid")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=51")]
    [InlineData("pageSize=invalid")]
    [InlineData("sortBy=unknown")]
    [InlineData("sortDirection=sideways")]
    public async Task Search_WhenQueryParametersAreInvalid_ReturnsBadRequest(string query)
    {
        using var factory = new SchoolManagementApiFactory();
        using var client = factory.CreateAuthenticatedClient(IdentityRoleNames.Admin);

        using var response = await client.GetAsync($"/api/v1/students/search?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static Student CreateStudent(
        string firstName,
        string lastName,
        string marker,
        bool isActive = true,
        SchoolClass? schoolClass = null) => new()
    {
        FirstName = firstName,
        LastName = lastName,
        Email = $"{Guid.NewGuid():N}.{marker}@example.com",
        DateOfBirth = new DateTime(2008, 6, 12),
        EnrollmentDate = new DateTime(2025, 9, 1),
        IsActive = isActive,
        SchoolClass = schoolClass
    };

    private static async Task<StudentPage> GetPageAsync(HttpClient client, string query)
    {
        using var response = await client.GetAsync($"/api/v1/students/search{query}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.Content.ReadFromJsonAsync<StudentPage>();
        Assert.NotNull(page);
        return page;
    }

    private static void AssertPage(
        StudentPage page,
        int pageNumber,
        int pageSize,
        int totalCount,
        int totalPages)
    {
        Assert.Equal(pageNumber, page.PageNumber);
        Assert.Equal(pageSize, page.PageSize);
        Assert.Equal(totalCount, page.TotalCount);
        Assert.Equal(totalPages, page.TotalPages);
    }

    private static void EnsureSafe(SchoolManagementDbContext dbContext) =>
        TestDatabaseSafety.EnsureSafeConnectionString(
            dbContext.Database.GetDbConnection().ConnectionString);
}
