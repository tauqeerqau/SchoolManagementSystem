namespace SchoolManagement.Application.Students;

public sealed record StudentSearchQuery
{
    public const int DefaultPageNumber = 1;

    public const int DefaultPageSize = 10;

    public const int MaximumPageSize = 50;

    public StudentListQuery Criteria { get; init; } = new();

    public int PageNumber { get; init; } = DefaultPageNumber;

    public int PageSize { get; init; } = DefaultPageSize;
}
