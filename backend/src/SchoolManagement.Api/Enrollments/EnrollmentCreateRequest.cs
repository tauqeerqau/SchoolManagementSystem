using System.ComponentModel.DataAnnotations;

namespace SchoolManagement.Api.Enrollments;

public sealed class EnrollmentCreateRequest
{
    [Range(1, int.MaxValue)]
    public int StudentId { get; init; }

    [Range(1, int.MaxValue)]
    public int CourseId { get; init; }

    [Range(1, int.MaxValue)]
    public int AcademicYear { get; init; }
}
