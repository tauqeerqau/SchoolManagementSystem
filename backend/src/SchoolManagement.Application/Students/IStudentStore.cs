using SchoolManagement.Domain;

namespace SchoolManagement.Application.Students;

public interface IStudentStore
{
    Task<IReadOnlyList<StudentDto>> GetAllAsync(
        StudentListQuery query,
        CancellationToken cancellationToken);

    Task<StudentPage> SearchAsync(
        StudentSearchQuery query,
        CancellationToken cancellationToken);

    Task<Student?> GetByIdAsync(int studentId, CancellationToken cancellationToken);

    Task<Student> CreateAsync(Student student, CancellationToken cancellationToken);

    Task<Student?> UpdateAsync(
        int studentId,
        Student updatedValues,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(int studentId, CancellationToken cancellationToken);
}
