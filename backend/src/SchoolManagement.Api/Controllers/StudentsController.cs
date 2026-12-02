using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using Microsoft.AspNetCore.RateLimiting;
using SchoolManagement.Application.Students;

namespace SchoolManagement.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/students")]
public sealed class StudentsController(
    IStudentService studentService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin,Teacher")]
    [EnableRateLimiting("StudentReadPolicy")]
    public async Task<ActionResult<IReadOnlyList<StudentDto>>> GetAll(
        [FromQuery] string? name,
        [FromQuery] string? email,
        [FromQuery] int? classId,
        [FromQuery] bool? isActive,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortDirection,
        CancellationToken cancellationToken)
    {
        if (!TryCreateListQuery(
                name,
                email,
                classId,
                isActive,
                sortBy,
                sortDirection,
                out var query))
        {
            return ValidationProblem(ModelState);
        }

        var students = await studentService.GetAllAsync(query, cancellationToken);
        return Ok(students);
    }

    [HttpGet("search")]
    [Authorize(Roles = "Admin,Teacher")]
    [EnableRateLimiting("StudentReadPolicy")]
    public async Task<ActionResult<StudentPage>> Search(
        [FromQuery] string? name,
        [FromQuery] string? email,
        [FromQuery] int? classId,
        [FromQuery] bool? isActive,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortDirection,
        CancellationToken cancellationToken,
        [FromQuery, Range(1, int.MaxValue)] int pageNumber = StudentSearchQuery.DefaultPageNumber,
        [FromQuery, Range(1, StudentSearchQuery.MaximumPageSize)] int pageSize = StudentSearchQuery.DefaultPageSize)
    {
        if (!TryCreateListQuery(
                name,
                email,
                classId,
                isActive,
                sortBy,
                sortDirection,
                out var criteria))
        {
            return ValidationProblem(ModelState);
        }

        var query = new StudentSearchQuery
        {
            Criteria = criteria,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
        var page = await studentService.SearchAsync(query, cancellationToken);
        return Ok(page);
    }

    private bool TryCreateListQuery(
        string? name,
        string? email,
        int? classId,
        bool? isActive,
        string? sortBy,
        string? sortDirection,
        out StudentListQuery query)
    {
        var validSortBy = TryParseSortField(
            sortBy,
            Request.Query.ContainsKey(nameof(sortBy)),
            out var sortField);
        if (!validSortBy)
        {
            ModelState.AddModelError(
                nameof(sortBy),
                "Supported values are studentId, firstName, lastName, and email.");
        }

        var validDirection = TryParseSortDirection(
            sortDirection,
            Request.Query.ContainsKey(nameof(sortDirection)),
            out var direction);
        if (!validDirection)
        {
            ModelState.AddModelError(nameof(sortDirection), "Supported values are asc and desc.");
        }

        query = new StudentListQuery
        {
            Name = name,
            Email = email,
            ClassId = classId,
            IsActive = isActive,
            SortBy = sortField,
            SortDirection = direction
        };

        return validSortBy && validDirection;
    }

    private static bool TryParseSortField(
        string? value,
        bool wasSpecified,
        out StudentSortField sortField)
    {
        sortField = value?.Trim().ToLowerInvariant() switch
        {
            null when !wasSpecified => StudentSortField.StudentId,
            "studentid" => StudentSortField.StudentId,
            "firstname" => StudentSortField.FirstName,
            "lastname" => StudentSortField.LastName,
            "email" => StudentSortField.Email,
            _ => (StudentSortField)(-1)
        };

        return Enum.IsDefined(sortField);
    }

    private static bool TryParseSortDirection(
        string? value,
        bool wasSpecified,
        out StudentSortDirection direction)
    {
        direction = value?.Trim().ToLowerInvariant() switch
        {
            null when !wasSpecified => StudentSortDirection.Ascending,
            "asc" => StudentSortDirection.Ascending,
            "desc" => StudentSortDirection.Descending,
            _ => (StudentSortDirection)(-1)
        };

        return Enum.IsDefined(direction);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Admin,Teacher")]
    [EnableRateLimiting("StudentReadPolicy")]
    public async Task<ActionResult<StudentDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid student ID.",
                Detail = "The ID must be a positive integer."
            });
        }

        var student = await studentService.GetByIdAsync(id, cancellationToken);

        return student is null ? NotFound() : Ok(student);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<StudentDto>> Create(
        StudentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var student = await studentService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = student.StudentId },
            student);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<StudentDto>> Update(
        int id,
        StudentUpdateRequest request,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid student ID.",
                Detail = "The ID must be a positive integer."
            });
        }

        var student = await studentService.UpdateAsync(
            id,
            request,
            cancellationToken);

        return student is null ? NotFound() : Ok(student);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid student ID.",
                Detail = "The ID must be a positive integer."
            });
        }

        var deleted = await studentService.DeleteAsync(id, cancellationToken);

        return deleted ? NoContent() : NotFound();
    }
}
