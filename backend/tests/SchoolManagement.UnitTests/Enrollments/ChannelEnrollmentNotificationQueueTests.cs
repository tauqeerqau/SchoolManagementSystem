using SchoolManagement.Application.Enrollments;
using SchoolManagement.Infrastructure.Background;

namespace SchoolManagement.UnitTests.Enrollments;

public sealed class ChannelEnrollmentNotificationQueueTests
{
    [Fact]
    public async Task EnqueueAsync_ThenReadAllAsync_ReturnsQueuedTask()
    {
        var queue = new ChannelEnrollmentNotificationQueue();
        var notificationTask = CreateTask(1);
        await queue.EnqueueAsync(notificationTask, CancellationToken.None);

        await using var reader = queue.ReadAllAsync(CancellationToken.None)
            .GetAsyncEnumerator();

        Assert.True(await reader.MoveNextAsync());
        Assert.Equal(notificationTask, reader.Current);
    }

    [Fact]
    public async Task ReadAllAsync_PreservesFifoOrdering()
    {
        var queue = new ChannelEnrollmentNotificationQueue();
        var tasks = new[] { CreateTask(1), CreateTask(2), CreateTask(3) };
        foreach (var task in tasks)
        {
            await queue.EnqueueAsync(task, CancellationToken.None);
        }

        await using var reader = queue.ReadAllAsync(CancellationToken.None)
            .GetAsyncEnumerator();

        foreach (var task in tasks)
        {
            Assert.True(await reader.MoveNextAsync());
            Assert.Equal(task, reader.Current);
        }
    }

    [Fact]
    public async Task ReadAllAsync_WaitsWhenQueueIsEmpty()
    {
        var queue = new ChannelEnrollmentNotificationQueue();
        await using var reader = queue.ReadAllAsync(CancellationToken.None)
            .GetAsyncEnumerator();

        var pendingRead = reader.MoveNextAsync();
        Assert.False(pendingRead.IsCompleted);

        var notificationTask = CreateTask(1);
        await queue.EnqueueAsync(notificationTask, CancellationToken.None);

        Assert.True(await pendingRead);
        Assert.Equal(notificationTask, reader.Current);
    }

    [Fact]
    public async Task ReadAllAsync_ConsumesMultipleQueuedTasks()
    {
        var queue = new ChannelEnrollmentNotificationQueue();
        var tasks = Enumerable.Range(1, 10).Select(CreateTask).ToArray();
        foreach (var task in tasks)
        {
            await queue.EnqueueAsync(task, CancellationToken.None);
        }

        await using var reader = queue.ReadAllAsync(CancellationToken.None)
            .GetAsyncEnumerator();
        var consumedTasks = new List<EnrollmentNotificationTask>();
        foreach (var _ in tasks)
        {
            Assert.True(await reader.MoveNextAsync());
            consumedTasks.Add(reader.Current);
        }

        Assert.Equal(tasks, consumedTasks);
    }

    [Fact]
    public async Task EnqueueAsync_WhenCanceledWhileQueueIsFull_ThrowsOperationCanceledException()
    {
        var queue = new ChannelEnrollmentNotificationQueue(capacity: 1);
        await queue.EnqueueAsync(CreateTask(1), CancellationToken.None);
        using var cancellation = new CancellationTokenSource();

        var pendingWrite = queue.EnqueueAsync(CreateTask(2), cancellation.Token);
        Assert.False(pendingWrite.IsCompleted);

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await pendingWrite);
    }

    [Fact]
    public async Task ReadAllAsync_WhenCanceledWhileQueueIsEmpty_ThrowsOperationCanceledException()
    {
        var queue = new ChannelEnrollmentNotificationQueue();
        using var cancellation = new CancellationTokenSource();
        await using var reader = queue.ReadAllAsync(cancellation.Token)
            .GetAsyncEnumerator();

        var pendingRead = reader.MoveNextAsync();
        Assert.False(pendingRead.IsCompleted);

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await pendingRead);
    }

    [Fact]
    public async Task EnqueueAsync_WhenCapacityIsReached_WaitsUntilAReaderConsumesATask()
    {
        var queue = new ChannelEnrollmentNotificationQueue(capacity: 1);
        var firstTask = CreateTask(1);
        var secondTask = CreateTask(2);
        await queue.EnqueueAsync(firstTask, CancellationToken.None);

        var pendingWrite = queue.EnqueueAsync(secondTask, CancellationToken.None);
        Assert.False(pendingWrite.IsCompleted);

        await using var reader = queue.ReadAllAsync(CancellationToken.None)
            .GetAsyncEnumerator();

        Assert.True(await reader.MoveNextAsync());
        Assert.Equal(firstTask, reader.Current);
        await pendingWrite;

        Assert.True(await reader.MoveNextAsync());
        Assert.Equal(secondTask, reader.Current);
    }

    [Fact]
    public void Constructor_WhenCapacityIsNotPositive_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new ChannelEnrollmentNotificationQueue(capacity: 0));
    }

    private static EnrollmentNotificationTask CreateTask(int enrollmentId) =>
        new(enrollmentId, enrollmentId + 100, enrollmentId + 200, 2026);
}
