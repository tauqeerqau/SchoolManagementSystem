using SchoolManagement.Domain;

namespace SchoolManagement.Application.Enrollments;

public interface IEnrollmentStore
{
    Task<bool> StudentExistsAsync(int studentId, CancellationToken cancellationToken);

    Task<bool> CourseExistsAsync(int courseId, CancellationToken cancellationToken);

    Task<bool> EnrollmentExistsAsync(
        int studentId,
        int courseId,
        int academicYear,
        CancellationToken cancellationToken);

    Task<Enrollment> CreateAsync(
        Enrollment enrollment,
        CancellationToken cancellationToken);
}
