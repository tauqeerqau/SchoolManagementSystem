using SchoolManagement.Domain;

namespace SchoolManagement.Application.Enrollments;

public sealed class EnrollStudentInCourse(
    IEnrollmentStore enrollmentStore,
    IEnrollmentNotificationQueue notificationQueue)
{
    public async Task<EnrollStudentInCourseResult> ExecuteAsync(
        int studentId,
        int courseId,
        int academicYear,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (studentId <= 0 || courseId <= 0 || academicYear <= 0)
        {
            return EnrollStudentInCourseResult.InvalidRequest(
                studentId,
                courseId,
                academicYear);
        }

        if (!await enrollmentStore.StudentExistsAsync(studentId, cancellationToken))
        {
            return EnrollStudentInCourseResult.StudentNotFound(
                studentId,
                courseId,
                academicYear);
        }

        if (!await enrollmentStore.CourseExistsAsync(courseId, cancellationToken))
        {
            return EnrollStudentInCourseResult.CourseNotFound(
                studentId,
                courseId,
                academicYear);
        }

        if (await enrollmentStore.EnrollmentExistsAsync(
                studentId,
                courseId,
                academicYear,
                cancellationToken))
        {
            return EnrollStudentInCourseResult.DuplicateEnrollment(
                studentId,
                courseId,
                academicYear);
        }

        var enrollment = new Enrollment
        {
            StudentId = studentId,
            CourseId = courseId,
            AcademicYear = academicYear,
            EnrolledOn = DateTime.UtcNow
        };

        Enrollment persistedEnrollment;
        try
        {
            persistedEnrollment = await enrollmentStore.CreateAsync(
                enrollment,
                cancellationToken);
        }
        catch (DuplicateEnrollmentException)
        {
            // The unique database index protects against concurrent duplicate requests.
            return EnrollStudentInCourseResult.DuplicateEnrollment(
                studentId,
                courseId,
                academicYear);
        }

        var notificationTask = new EnrollmentNotificationTask(
            persistedEnrollment.EnrollmentId,
            persistedEnrollment.StudentId,
            persistedEnrollment.CourseId,
            persistedEnrollment.AcademicYear);

        await notificationQueue.EnqueueAsync(notificationTask, cancellationToken);

        return EnrollStudentInCourseResult.Succeeded(
            persistedEnrollment.EnrollmentId,
            persistedEnrollment.StudentId,
            persistedEnrollment.CourseId,
            persistedEnrollment.AcademicYear,
            persistedEnrollment.EnrolledOn);
    }
}
