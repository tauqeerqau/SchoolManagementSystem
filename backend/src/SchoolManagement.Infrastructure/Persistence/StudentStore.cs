using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SchoolManagement.Application.Students;
using SchoolManagement.Domain;

namespace SchoolManagement.Infrastructure.Persistence;

public sealed class StudentStore(SchoolManagementDbContext dbContext) : IStudentStore
{
    public async Task<IReadOnlyList<StudentDto>> GetAllAsync(
        StudentListQuery query,
        CancellationToken cancellationToken)
    {
        var students = ApplyFilters(dbContext.Students.AsNoTracking(), query);
        return await ApplySorting(students, query.SortBy, query.SortDirection)
            .Select(StudentDto.Projection)
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentPage> SearchAsync(
        StudentSearchQuery query,
        CancellationToken cancellationToken)
    {
        var filteredStudents = ApplyFilters(
            dbContext.Students.AsNoTracking(),
            query.Criteria);
        var totalCount = await filteredStudents.CountAsync(cancellationToken);
        var orderedStudents = ApplySorting(
            filteredStudents,
            query.Criteria.SortBy,
            query.Criteria.SortDirection);
        var offset = ((long)query.PageNumber - 1) * query.PageSize;

        IReadOnlyList<StudentDto> items;
        if (offset > int.MaxValue)
        {
            // CountAsync returns an int, so a valid offset beyond Int32.MaxValue
            // cannot have any matching rows remaining.
            items = Array.Empty<StudentDto>();
        }
        else
        {
            items = await orderedStudents
                .Skip((int)offset)
                .Take(query.PageSize)
                .Select(StudentDto.Projection)
                .ToListAsync(cancellationToken);
        }

        return new StudentPage(items, query.PageNumber, query.PageSize, totalCount);
    }

    private static IQueryable<Student> ApplyFilters(
        IQueryable<Student> students,
        StudentListQuery query)
    {
        if (!string.IsNullOrWhiteSpace(query.Name))
        {
            var name = query.Name.Trim();
            students = students.Where(student =>
                student.FirstName.Contains(name) || student.LastName.Contains(name));
        }

        if (!string.IsNullOrWhiteSpace(query.Email))
        {
            var email = query.Email.Trim();
            students = students.Where(student => student.Email == email);
        }

        if (query.ClassId is int classId)
        {
            students = students.Where(student => student.ClassId == classId);
        }

        if (query.IsActive is bool isActive)
        {
            students = students.Where(student => student.IsActive == isActive);
        }

        return students;
    }

    private static IOrderedQueryable<Student> ApplySorting(
        IQueryable<Student> students,
        StudentSortField sortBy,
        StudentSortDirection sortDirection) =>
        (sortBy, sortDirection) switch
        {
            (StudentSortField.StudentId, StudentSortDirection.Ascending) =>
                students.OrderBy(student => student.StudentId),
            (StudentSortField.StudentId, StudentSortDirection.Descending) =>
                students.OrderByDescending(student => student.StudentId),
            (StudentSortField.FirstName, StudentSortDirection.Ascending) =>
                students.OrderBy(student => student.FirstName).ThenBy(student => student.StudentId),
            (StudentSortField.FirstName, StudentSortDirection.Descending) =>
                students.OrderByDescending(student => student.FirstName)
                    .ThenByDescending(student => student.StudentId),
            (StudentSortField.LastName, StudentSortDirection.Ascending) =>
                students.OrderBy(student => student.LastName).ThenBy(student => student.StudentId),
            (StudentSortField.LastName, StudentSortDirection.Descending) =>
                students.OrderByDescending(student => student.LastName)
                    .ThenByDescending(student => student.StudentId),
            (StudentSortField.Email, StudentSortDirection.Ascending) =>
                students.OrderBy(student => student.Email).ThenBy(student => student.StudentId),
            (StudentSortField.Email, StudentSortDirection.Descending) =>
                students.OrderByDescending(student => student.Email)
                    .ThenByDescending(student => student.StudentId),
            _ => throw new ArgumentOutOfRangeException(nameof(sortBy), "Unsupported student sort option.")
        };

    public Task<Student?> GetByIdAsync(int studentId, CancellationToken cancellationToken) =>
        dbContext.Students
            .AsNoTracking()
            .FirstOrDefaultAsync(student => student.StudentId == studentId, cancellationToken);

    public async Task<Student> CreateAsync(Student student, CancellationToken cancellationToken)
    {
        dbContext.Students.Add(student);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return student;
        }
        catch (DbUpdateException exception) when (IsStudentEmailUniqueViolation(exception))
        {
            throw new DuplicateStudentEmailException();
        }
    }

    public async Task<Student?> UpdateAsync(
        int studentId,
        Student updatedValues,
        CancellationToken cancellationToken)
    {
        var existingStudent = await dbContext.Students.FirstOrDefaultAsync(
            student => student.StudentId == studentId,
            cancellationToken);

        if (existingStudent is null)
        {
            return null;
        }

        existingStudent.FirstName = updatedValues.FirstName;
        existingStudent.LastName = updatedValues.LastName;
        existingStudent.Email = updatedValues.Email;
        existingStudent.DateOfBirth = updatedValues.DateOfBirth;
        existingStudent.EnrollmentDate = updatedValues.EnrollmentDate;
        existingStudent.IsActive = updatedValues.IsActive;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return existingStudent;
        }
        catch (DbUpdateException exception) when (IsStudentEmailUniqueViolation(exception))
        {
            throw new DuplicateStudentEmailException();
        }
    }

    public async Task<bool> DeleteAsync(int studentId, CancellationToken cancellationToken)
    {
        var student = await dbContext.Students.FirstOrDefaultAsync(
            item => item.StudentId == studentId,
            cancellationToken);

        if (student is null)
        {
            return false;
        }

        dbContext.Students.Remove(student);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static bool IsStudentEmailUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException sqlException
        && sqlException.Number is 2601 or 2627
        && sqlException.Message.Contains("IX_Students_Email", StringComparison.Ordinal);
}
