namespace SchoolManagement.Application.Enrollments;

public enum EnrollStudentInCourseStatus
{
    Succeeded,
    InvalidRequest,
    StudentNotFound,
    CourseNotFound,
    DuplicateEnrollment
}

public sealed record EnrollStudentInCourseResult(
    EnrollStudentInCourseStatus Status,
    int? EnrollmentId,
    int StudentId,
    int CourseId,
    int AcademicYear,
    DateTime? EnrolledOn)
{
    public static EnrollStudentInCourseResult InvalidRequest(
        int studentId,
        int courseId,
        int academicYear) =>
        new(EnrollStudentInCourseStatus.InvalidRequest, null, studentId, courseId, academicYear, null);

    public static EnrollStudentInCourseResult StudentNotFound(
        int studentId,
        int courseId,
        int academicYear) =>
        new(EnrollStudentInCourseStatus.StudentNotFound, null, studentId, courseId, academicYear, null);

    public static EnrollStudentInCourseResult CourseNotFound(
        int studentId,
        int courseId,
        int academicYear) =>
        new(EnrollStudentInCourseStatus.CourseNotFound, null, studentId, courseId, academicYear, null);

    public static EnrollStudentInCourseResult DuplicateEnrollment(
        int studentId,
        int courseId,
        int academicYear) =>
        new(EnrollStudentInCourseStatus.DuplicateEnrollment, null, studentId, courseId, academicYear, null);

    public static EnrollStudentInCourseResult Succeeded(
        int enrollmentId,
        int studentId,
        int courseId,
        int academicYear,
        DateTime enrolledOn) =>
        new(EnrollStudentInCourseStatus.Succeeded, enrollmentId, studentId, courseId, academicYear, enrolledOn);
}
