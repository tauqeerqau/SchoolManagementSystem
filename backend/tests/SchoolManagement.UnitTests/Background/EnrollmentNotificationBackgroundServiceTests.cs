using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using SchoolManagement.Api.Background;
using SchoolManagement.Application.Enrollments;
using SchoolManagement.Infrastructure.Background;

namespace SchoolManagement.UnitTests.Background;

public sealed class EnrollmentNotificationBackgroundServiceTests
{
    [Fact]
    public async Task ExecuteAsync_ConsumesTaskAndLogsItsStructuredIdentifiers()
    {
        var queue = new ChannelEnrollmentNotificationQueue();
        var logger = new RecordingLogger();
        var notificationTask = new EnrollmentNotificationTask(13, 27, 39, 2026);
        var processingLogged = logger.WaitForCompletedProcessingAsync(notificationTask.EnrollmentId);
        using var service = new EnrollmentNotificationBackgroundService(queue, logger);

        await service.StartAsync(CancellationToken.None);
        await queue.EnqueueAsync(notificationTask, CancellationToken.None);
        await processingLogged.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        var taskLogs = logger.Entries
            .Where(entry => entry.Values.TryGetValue("EnrollmentId", out var value)
                && Equals(value, notificationTask.EnrollmentId))
            .ToArray();

        Assert.Equal(2, taskLogs.Length);
        Assert.All(taskLogs, entry =>
        {
            Assert.Equal(notificationTask.StudentId, entry.Values["StudentId"]);
            Assert.Equal(notificationTask.CourseId, entry.Values["CourseId"]);
            Assert.Equal(notificationTask.AcademicYear, entry.Values["AcademicYear"]);
        });
    }

    [Fact]
    public async Task ExecuteAsync_WhenOneTaskFails_ContinuesToProcessNextTask()
    {
        var queue = new ChannelEnrollmentNotificationQueue();
        var logger = new RecordingLogger(failFirstInformationLog: true);
        var failedTask = new EnrollmentNotificationTask(13, 27, 39, 2026);
        var followingTask = new EnrollmentNotificationTask(14, 28, 40, 2026);
        var followingTaskLogged = logger.WaitForCompletedProcessingAsync(
            followingTask.EnrollmentId);
        using var service = new EnrollmentNotificationBackgroundService(queue, logger);

        await service.StartAsync(CancellationToken.None);
        await queue.EnqueueAsync(failedTask, CancellationToken.None);
        await queue.EnqueueAsync(followingTask, CancellationToken.None);
        await followingTaskLogged.WaitAsync(TimeSpan.FromSeconds(5));
        await service.StopAsync(CancellationToken.None);

        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Error);
        Assert.Equal(
            2,
            logger.Entries.Count(entry =>
                entry.Level == LogLevel.Information
                && entry.Values.TryGetValue("EnrollmentId", out var value)
                && Equals(value, followingTask.EnrollmentId)));
    }

    [Fact]
    public async Task StopAsync_WhenWorkerIsWaitingForTasks_CancelsWorkerCleanly()
    {
        var queue = new ChannelEnrollmentNotificationQueue();
        using var service = new EnrollmentNotificationBackgroundService(
            queue,
            new RecordingLogger());

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        Assert.NotNull(service.ExecuteTask);
        Assert.True(service.ExecuteTask.IsCompleted);
    }

    private sealed class RecordingLogger(bool failFirstInformationLog = false)
        : ILogger<EnrollmentNotificationBackgroundService>
    {
        private readonly ConcurrentDictionary<int, int> informationCounts = new();
        private readonly ConcurrentDictionary<int, TaskCompletionSource> processedSignals = new();
        private readonly ConcurrentQueue<ObservedLog> entries = new();
        private int shouldFailFirstInformationLog = failFirstInformationLog ? 1 : 0;

        public IReadOnlyCollection<ObservedLog> Entries => entries.ToArray();

        public Task WaitForCompletedProcessingAsync(int enrollmentId)
        {
            var signal = processedSignals.GetOrAdd(
                enrollmentId,
                _ => new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously));

            if (informationCounts.TryGetValue(enrollmentId, out var count) && count >= 2)
            {
                signal.TrySetResult();
            }

            return signal.Task;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Information
                && Interlocked.Exchange(ref shouldFailFirstInformationLog, 0) == 1)
            {
                throw new InvalidOperationException("Simulated task processing failure.");
            }

            var values = state is IEnumerable<KeyValuePair<string, object?>> structuredState
                ? structuredState.ToDictionary(pair => pair.Key, pair => pair.Value)
                : new Dictionary<string, object?>();
            entries.Enqueue(new ObservedLog(logLevel, values, exception));

            if (logLevel == LogLevel.Information
                && values.TryGetValue("EnrollmentId", out var value)
                && value is int enrollmentId)
            {
                var count = informationCounts.AddOrUpdate(enrollmentId, 1, (_, current) => current + 1);
                if (count >= 2
                    && processedSignals.TryGetValue(enrollmentId, out var signal))
                {
                    signal.TrySetResult();
                }
            }
        }
    }

    private sealed record ObservedLog(
        LogLevel Level,
        IReadOnlyDictionary<string, object?> Values,
        Exception? Exception);
}
