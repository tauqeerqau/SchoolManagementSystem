namespace SchoolManagement.Application.Enrollments;

public sealed class DuplicateEnrollmentException : Exception
{
    public DuplicateEnrollmentException()
        : base("The student is already enrolled in this course for the academic year.")
    {
    }
}
