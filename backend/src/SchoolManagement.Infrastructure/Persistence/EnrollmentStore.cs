using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Application.Enrollments;
using SchoolManagement.Domain;

namespace SchoolManagement.Infrastructure.Persistence;

public sealed class EnrollmentStore(SchoolManagementDbContext dbContext) : IEnrollmentStore
{
    public Task<bool> StudentExistsAsync(int studentId, CancellationToken cancellationToken) =>
        dbContext.Students.AnyAsync(
            student => student.StudentId == studentId,
            cancellationToken);

    public Task<bool> CourseExistsAsync(int courseId, CancellationToken cancellationToken) =>
        dbContext.Courses.AnyAsync(
            course => course.CourseId == courseId,
            cancellationToken);

    public Task<bool> EnrollmentExistsAsync(
        int studentId,
        int courseId,
        int academicYear,
        CancellationToken cancellationToken) =>
        dbContext.Enrollments.AnyAsync(
            enrollment => enrollment.StudentId == studentId
                && enrollment.CourseId == courseId
                && enrollment.AcademicYear == academicYear,
            cancellationToken);

    public async Task<Enrollment> CreateAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken)
    {
        dbContext.Enrollments.Add(enrollment);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return enrollment;
        }
        catch (DbUpdateException exception) when (IsDuplicateEnrollmentViolation(exception))
        {
            throw new DuplicateEnrollmentException();
        }
    }

    private static bool IsDuplicateEnrollmentViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException sqlException
        && sqlException.Number is 2601 or 2627
        && sqlException.Message.Contains(
            "IX_Enrollments_StudentId_CourseId_AcademicYear",
            StringComparison.Ordinal);
}
