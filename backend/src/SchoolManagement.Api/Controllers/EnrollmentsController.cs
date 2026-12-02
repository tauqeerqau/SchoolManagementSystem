using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using Microsoft.AspNetCore.RateLimiting;
using SchoolManagement.Api.Enrollments;
using SchoolManagement.Application.Enrollments;
using SchoolManagement.Infrastructure.Identity;

namespace SchoolManagement.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/enrollments")]
[Authorize(Roles = $"{IdentityRoleNames.Admin},{IdentityRoleNames.Teacher}")]
public sealed class EnrollmentsController(
    EnrollStudentInCourse enrollStudentInCourse) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("EnrollmentPolicy")]
    public async Task<ActionResult<EnrollmentResponse>> Create(
        EnrollmentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var result = await enrollStudentInCourse.ExecuteAsync(
            request.StudentId,
            request.CourseId,
            request.AcademicYear,
            cancellationToken);

        return result.Status switch
        {
            EnrollStudentInCourseStatus.Succeeded => StatusCode(
                StatusCodes.Status201Created,
                new EnrollmentResponse(
                    result.EnrollmentId!.Value,
                    result.StudentId,
                    result.CourseId,
                    result.AcademicYear,
                    result.EnrolledOn!.Value)),
            EnrollStudentInCourseStatus.InvalidRequest => BadRequest(new ProblemDetails
            {
                Title = "Invalid enrollment request.",
                Detail = "Student ID, course ID, and academic year must be positive values."
            }),
            EnrollStudentInCourseStatus.StudentNotFound => NotFound(new ProblemDetails
            {
                Title = "Student not found.",
                Detail = $"Student {result.StudentId} does not exist."
            }),
            EnrollStudentInCourseStatus.CourseNotFound => NotFound(new ProblemDetails
            {
                Title = "Course not found.",
                Detail = $"Course {result.CourseId} does not exist."
            }),
            EnrollStudentInCourseStatus.DuplicateEnrollment => Conflict(new ProblemDetails
            {
                Title = "Duplicate enrollment.",
                Detail = "The student is already enrolled in this course for the academic year."
            }),
            _ => throw new InvalidOperationException(
                $"Unexpected enrollment result status '{result.Status}'.")
        };
    }
}
