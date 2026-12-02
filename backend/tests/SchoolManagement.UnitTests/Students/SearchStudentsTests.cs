using SchoolManagement.Application.Students;
using SchoolManagement.UnitTests.Fakes;

namespace SchoolManagement.UnitTests.Students;

public sealed class SearchStudentsTests
{
    [Fact]
    public void StudentSearchQuery_UsesExpectedDefaults()
    {
        var query = new StudentSearchQuery();

        Assert.Equal(1, query.PageNumber);
        Assert.Equal(10, query.PageSize);
        Assert.Equal(50, StudentSearchQuery.MaximumPageSize);
        Assert.Equal(StudentSortField.StudentId, query.Criteria.SortBy);
        Assert.Equal(StudentSortDirection.Ascending, query.Criteria.SortDirection);
    }

    [Fact]
    public async Task SearchAsync_PassesQueryAndCancellationAndReturnsStoreResult()
    {
        var readStore = new FakeStudentReadStore([]);
        var service = FakeStudentServiceFactory.Create(readStore: readStore);
        var page = new StudentPage([], 2, 5, 6);
        readStore.SearchResult = page;
        var query = new StudentSearchQuery
        {
            Criteria = new StudentListQuery { Name = "Taylor" },
            PageNumber = 2,
            PageSize = 5
        };
        using var cancellationSource = new CancellationTokenSource();

        var result = await service.SearchAsync(query, cancellationSource.Token);

        Assert.Same(page, result);
        Assert.Same(query, readStore.LastSearchQuery);
        Assert.Equal(cancellationSource.Token, readStore.LastSearchCancellationToken);
    }

    [Theory]
    [InlineData(0, 10, 0)]
    [InlineData(1, 10, 1)]
    [InlineData(10, 10, 1)]
    [InlineData(11, 10, 2)]
    [InlineData(45, 10, 5)]
    [InlineData(100, 50, 2)]
    public void StudentPage_CalculatesTotalPagesWithoutRoundingErrors(
        int totalCount,
        int pageSize,
        int expectedTotalPages)
    {
        var page = new StudentPage([], 1, pageSize, totalCount);

        Assert.Equal(expectedTotalPages, page.TotalPages);
    }
}
