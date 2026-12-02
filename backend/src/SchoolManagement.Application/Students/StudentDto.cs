using System.Linq.Expressions;
using SchoolManagement.Domain;

namespace SchoolManagement.Application.Students;

public sealed record StudentDto(
    int StudentId,
    string FirstName,
    string LastName,
    string Email,
    DateTime DateOfBirth,
    DateTime EnrollmentDate,
    bool IsActive)
{
    public static Expression<Func<Student, StudentDto>> Projection { get; } = student =>
        new StudentDto(
            student.StudentId,
            student.FirstName,
            student.LastName,
            student.Email,
            student.DateOfBirth,
            student.EnrollmentDate,
            student.IsActive);

    private static readonly Func<Student, StudentDto> FromStudentMapper = Projection.Compile();

    public static StudentDto FromStudent(Student student) => FromStudentMapper(student);
}
