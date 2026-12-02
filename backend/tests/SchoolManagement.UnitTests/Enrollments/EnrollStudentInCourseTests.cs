using SchoolManagement.Application.Enrollments;
using SchoolManagement.Domain;

namespace SchoolManagement.UnitTests.Enrollments;

public sealed class EnrollStudentInCourseTests
{
    [Fact]
    public async Task ExecuteAsync_WhenValid_PersistsThenQueuesAndReturnsEnrollment()
    {
        var store = new FakeEnrollmentStore { GeneratedEnrollmentId = 41 };
        var queue = new FakeEnrollmentNotificationQueue(store);
        var useCase = new EnrollStudentInCourse(store, queue);

        var result = await useCase.ExecuteAsync(7, 9, 2026, CancellationToken.None);

        Assert.Equal(EnrollStudentInCourseStatus.Succeeded, result.Status);
        Assert.Equal(41, result.EnrollmentId);
        Assert.Equal(7, result.StudentId);
        Assert.Equal(9, result.CourseId);
        Assert.Equal(2026, result.AcademicYear);
        Assert.NotNull(result.EnrolledOn);
        Assert.True(store.CreateCalled);
        Assert.True(queue.EnqueueCalled);
        Assert.Equal(
            new[] { "student-exists", "course-exists", "enrollment-exists", "persist", "enqueue" },
            store.Events);
        Assert.Equal(new EnrollmentNotificationTask(41, 7, 9, 2026), queue.QueuedTask);
    }

    [Fact]
    public async Task ExecuteAsync_WhenStudentDoesNotExist_ReturnsStudentNotFoundWithoutQueueing()
    {
        var store = new FakeEnrollmentStore { StudentExists = false };
        var queue = new FakeEnrollmentNotificationQueue(store);
        var useCase = new EnrollStudentInCourse(store, queue);

        var result = await useCase.ExecuteAsync(7, 9, 2026, CancellationToken.None);

        Assert.Equal(EnrollStudentInCourseStatus.StudentNotFound, result.Status);
        Assert.False(store.CreateCalled);
        Assert.False(queue.EnqueueCalled);
        Assert.Equal(new[] { "student-exists" }, store.Events);
    }

    [Fact]
    public async Task ExecuteAsync_WhenCourseDoesNotExist_ReturnsCourseNotFoundWithoutQueueing()
    {
        var store = new FakeEnrollmentStore { CourseExists = false };
        var queue = new FakeEnrollmentNotificationQueue(store);
        var useCase = new EnrollStudentInCourse(store, queue);

        var result = await useCase.ExecuteAsync(7, 9, 2026, CancellationToken.None);

        Assert.Equal(EnrollStudentInCourseStatus.CourseNotFound, result.Status);
        Assert.False(store.CreateCalled);
        Assert.False(queue.EnqueueCalled);
        Assert.Equal(new[] { "student-exists", "course-exists" }, store.Events);
    }

    [Fact]
    public async Task ExecuteAsync_WhenEnrollmentAlreadyExists_ReturnsDuplicateWithoutQueueing()
    {
        var store = new FakeEnrollmentStore { EnrollmentExists = true };
        var queue = new FakeEnrollmentNotificationQueue(store);
        var useCase = new EnrollStudentInCourse(store, queue);

        var result = await useCase.ExecuteAsync(7, 9, 2026, CancellationToken.None);

        Assert.Equal(EnrollStudentInCourseStatus.DuplicateEnrollment, result.Status);
        Assert.False(store.CreateCalled);
        Assert.False(queue.EnqueueCalled);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersistenceReportsConcurrentDuplicate_ReturnsDuplicateWithoutQueueing()
    {
        var store = new FakeEnrollmentStore { CreateException = new DuplicateEnrollmentException() };
        var queue = new FakeEnrollmentNotificationQueue(store);
        var useCase = new EnrollStudentInCourse(store, queue);

        var result = await useCase.ExecuteAsync(7, 9, 2026, CancellationToken.None);

        Assert.Equal(EnrollStudentInCourseStatus.DuplicateEnrollment, result.Status);
        Assert.True(store.CreateCalled);
        Assert.False(queue.EnqueueCalled);
    }

    [Fact]
    public async Task ExecuteAsync_WhenPersistenceFails_DoesNotQueueNotification()
    {
        var persistenceFailure = new InvalidOperationException("Database unavailable.");
        var store = new FakeEnrollmentStore { CreateException = persistenceFailure };
        var queue = new FakeEnrollmentNotificationQueue(store);
        var useCase = new EnrollStudentInCourse(store, queue);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => useCase.ExecuteAsync(7, 9, 2026, CancellationToken.None));

        Assert.Same(persistenceFailure, exception);
        Assert.True(store.CreateCalled);
        Assert.False(queue.EnqueueCalled);
        Assert.DoesNotContain("enqueue", store.Events);
    }

    [Fact]
    public async Task ExecuteAsync_PropagatesCancellationTokenToStoreAndQueue()
    {
        using var cancellation = new CancellationTokenSource();
        var store = new FakeEnrollmentStore { GeneratedEnrollmentId = 41 };
        var queue = new FakeEnrollmentNotificationQueue(store);
        var useCase = new EnrollStudentInCourse(store, queue);

        await useCase.ExecuteAsync(7, 9, 2026, cancellation.Token);

        Assert.Equal(cancellation.Token, store.LastCancellationToken);
        Assert.Equal(cancellation.Token, queue.CancellationToken);
    }

    [Fact]
    public async Task ExecuteAsync_WhenEnqueueFails_PropagatesFailureAndKeepsPersistedEnrollment()
    {
        var enqueueFailure = new InvalidOperationException("Queue unavailable.");
        var store = new FakeEnrollmentStore { GeneratedEnrollmentId = 41 };
        var queue = new FakeEnrollmentNotificationQueue(store)
        {
            EnqueueException = enqueueFailure
        };
        var useCase = new EnrollStudentInCourse(store, queue);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => useCase.ExecuteAsync(7, 9, 2026, CancellationToken.None));

        Assert.Same(enqueueFailure, exception);
        Assert.NotNull(store.PersistedEnrollment);
        Assert.Equal(41, store.PersistedEnrollment.EnrollmentId);
        Assert.Equal(
            new[] { "student-exists", "course-exists", "enrollment-exists", "persist", "enqueue" },
            store.Events);
    }

    [Fact]
    public async Task ExecuteAsync_WhenInputIsInvalid_ReturnsInvalidRequestWithoutStoreOrQueueCalls()
    {
        var store = new FakeEnrollmentStore();
        var queue = new FakeEnrollmentNotificationQueue(store);
        var useCase = new EnrollStudentInCourse(store, queue);

        var result = await useCase.ExecuteAsync(0, 9, 2026, CancellationToken.None);

        Assert.Equal(EnrollStudentInCourseStatus.InvalidRequest, result.Status);
        Assert.Empty(store.Events);
        Assert.False(queue.EnqueueCalled);
    }

    private sealed class FakeEnrollmentStore : IEnrollmentStore
    {
        public bool StudentExists { get; init; } = true;

        public bool CourseExists { get; init; } = true;

        public bool EnrollmentExists { get; init; }

        public int GeneratedEnrollmentId { get; init; } = 41;

        public Exception? CreateException { get; init; }

        public bool CreateCalled { get; private set; }

        public Enrollment? PersistedEnrollment { get; private set; }

        public CancellationToken LastCancellationToken { get; private set; }

        public List<string> Events { get; } = [];

        public Task<bool> StudentExistsAsync(int studentId, CancellationToken cancellationToken)
        {
            LastCancellationToken = cancellationToken;
            Events.Add("student-exists");
            return Task.FromResult(StudentExists);
        }

        public Task<bool> CourseExistsAsync(int courseId, CancellationToken cancellationToken)
        {
            LastCancellationToken = cancellationToken;
            Events.Add("course-exists");
            return Task.FromResult(CourseExists);
        }

        public Task<bool> EnrollmentExistsAsync(
            int studentId,
            int courseId,
            int academicYear,
            CancellationToken cancellationToken)
        {
            LastCancellationToken = cancellationToken;
            Events.Add("enrollment-exists");
            return Task.FromResult(EnrollmentExists);
        }

        public Task<Enrollment> CreateAsync(
            Enrollment enrollment,
            CancellationToken cancellationToken)
        {
            LastCancellationToken = cancellationToken;
            CreateCalled = true;
            Events.Add("persist");
            if (CreateException is not null)
            {
                return Task.FromException<Enrollment>(CreateException);
            }

            enrollment.EnrollmentId = GeneratedEnrollmentId;
            PersistedEnrollment = enrollment;
            return Task.FromResult(enrollment);
        }
    }

    private sealed class FakeEnrollmentNotificationQueue(FakeEnrollmentStore store)
        : IEnrollmentNotificationQueue
    {
        public bool EnqueueCalled { get; private set; }

        public EnrollmentNotificationTask? QueuedTask { get; private set; }

        public CancellationToken CancellationToken { get; private set; }

        public Exception? EnqueueException { get; init; }

        public ValueTask EnqueueAsync(
            EnrollmentNotificationTask notificationTask,
            CancellationToken cancellationToken)
        {
            EnqueueCalled = true;
            QueuedTask = notificationTask;
            CancellationToken = cancellationToken;
            store.Events.Add("enqueue");

            return EnqueueException is null
                ? ValueTask.CompletedTask
                : ValueTask.FromException(EnqueueException);
        }

        public IAsyncEnumerable<EnrollmentNotificationTask> ReadAllAsync(
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
