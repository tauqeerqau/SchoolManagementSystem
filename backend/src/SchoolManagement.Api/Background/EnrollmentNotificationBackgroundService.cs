using SchoolManagement.Application.Enrollments;

namespace SchoolManagement.Api.Background;

public sealed class EnrollmentNotificationBackgroundService(
    IEnrollmentNotificationQueue notificationQueue,
    ILogger<EnrollmentNotificationBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notificationTask in notificationQueue.ReadAllAsync(stoppingToken))
        {
            try
            {
                ProcessNotification(notificationTask);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Failed to process enrollment notification for enrollment {EnrollmentId}, " +
                    "student {StudentId}, course {CourseId}, academic year {AcademicYear}.",
                    notificationTask.EnrollmentId,
                    notificationTask.StudentId,
                    notificationTask.CourseId,
                    notificationTask.AcademicYear);
            }
        }
    }

    private void ProcessNotification(EnrollmentNotificationTask notificationTask)
    {
        logger.LogInformation(
            "Processing enrollment notification for enrollment {EnrollmentId}, " +
            "student {StudentId}, course {CourseId}, academic year {AcademicYear}.",
            notificationTask.EnrollmentId,
            notificationTask.StudentId,
            notificationTask.CourseId,
            notificationTask.AcademicYear);

        logger.LogInformation(
            "Simulated enrollment notification processed successfully for enrollment " +
            "{EnrollmentId}, student {StudentId}, course {CourseId}, academic year {AcademicYear}.",
            notificationTask.EnrollmentId,
            notificationTask.StudentId,
            notificationTask.CourseId,
            notificationTask.AcademicYear);
    }
}
