using SchoolManagement.Application.Students;
using SchoolManagement.Domain;

namespace SchoolManagement.UnitTests.Fakes;

internal sealed class FakeStudentReadStore(
    IReadOnlyList<Student> students,
    StudentPage? searchResult = null)
{
    private readonly IReadOnlyList<StudentDto> _studentDtos =
        students.Select(StudentDto.FromStudent).ToArray();

    public CancellationToken? LastGetAllCancellationToken { get; private set; }

    public StudentListQuery? LastGetAllQuery { get; private set; }

    public StudentSearchQuery? LastSearchQuery { get; private set; }

    public CancellationToken? LastSearchCancellationToken { get; private set; }

    public StudentPage? SearchResult { get; set; } = searchResult;

    public Task<IReadOnlyList<StudentDto>> GetAllAsync(
        StudentListQuery query,
        CancellationToken cancellationToken)
    {
        LastGetAllQuery = query;
        LastGetAllCancellationToken = cancellationToken;
        return Task.FromResult(_studentDtos);
    }

    public Task<StudentPage> SearchAsync(
        StudentSearchQuery query,
        CancellationToken cancellationToken)
    {
        LastSearchQuery = query;
        LastSearchCancellationToken = cancellationToken;
        return Task.FromResult(SearchResult ?? new StudentPage(
            _studentDtos,
            query.PageNumber,
            query.PageSize,
            _studentDtos.Count));
    }

    public Task<Student?> GetByIdAsync(
        int studentId,
        CancellationToken cancellationToken)
    {
        var student = students.FirstOrDefault(item => item.StudentId == studentId);
        return Task.FromResult(student);
    }
}
