namespace SchoolManagement.Api.Enrollments;

public sealed record EnrollmentResponse(
    int EnrollmentId,
    int StudentId,
    int CourseId,
    int AcademicYear,
    DateTime EnrolledOn);
