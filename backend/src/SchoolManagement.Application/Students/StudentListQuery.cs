namespace SchoolManagement.Application.Students;

public sealed record StudentListQuery
{
    public string? Name { get; init; }

    public string? Email { get; init; }

    public int? ClassId { get; init; }

    public bool? IsActive { get; init; }

    public StudentSortField SortBy { get; init; } = StudentSortField.StudentId;

    public StudentSortDirection SortDirection { get; init; } = StudentSortDirection.Ascending;
}

public enum StudentSortField
{
    StudentId,
    FirstName,
    LastName,
    Email
}

public enum StudentSortDirection
{
    Ascending,
    Descending
}
