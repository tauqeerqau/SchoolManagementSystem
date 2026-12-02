using System.Threading.Channels;
using SchoolManagement.Application.Enrollments;

namespace SchoolManagement.Infrastructure.Background;

public sealed class ChannelEnrollmentNotificationQueue : IEnrollmentNotificationQueue
{
    public const int DefaultCapacity = 100;

    private readonly Channel<EnrollmentNotificationTask> channel;

    public ChannelEnrollmentNotificationQueue(int capacity = DefaultCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        channel = Channel.CreateBounded<EnrollmentNotificationTask>(
            new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = false,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            });
    }

    public ValueTask EnqueueAsync(
        EnrollmentNotificationTask notificationTask,
        CancellationToken cancellationToken) =>
        channel.Writer.WriteAsync(notificationTask, cancellationToken);

    public IAsyncEnumerable<EnrollmentNotificationTask> ReadAllAsync(
        CancellationToken cancellationToken) =>
        channel.Reader.ReadAllAsync(cancellationToken);
}
