namespace SchoolManagement.Application.Enrollments;

public sealed record EnrollmentNotificationTask(
    int EnrollmentId,
    int StudentId,
    int CourseId,
    int AcademicYear);
