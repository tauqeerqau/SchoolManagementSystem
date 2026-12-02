namespace SchoolManagement.Application.Enrollments;

public interface IEnrollmentNotificationQueue
{
    ValueTask EnqueueAsync(
        EnrollmentNotificationTask notificationTask,
        CancellationToken cancellationToken);

    IAsyncEnumerable<EnrollmentNotificationTask> ReadAllAsync(
        CancellationToken cancellationToken);
}
