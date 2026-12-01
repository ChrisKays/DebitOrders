using DebitOrders.src.Services;

namespace DebitOrders.Tests.TestDoubles
{
    /// <summary>
    /// Fake queue for tests. It just keeps a list of what was added.
    /// </summary>
    public sealed class RecordingSubmissionQueue : IInstructionSubmissionQueue
    {
        public List<Guid> Enqueued { get; } = new();
        public List<(Guid InstructionId, TimeSpan Delay)> ScheduledRetries { get; } = new();

        public Task EnqueueAsync(Guid instructionId, CancellationToken cancellationToken = default)
        {
            Enqueued.Add(instructionId);
            return Task.CompletedTask;
        }

        public void ScheduleRetry(Guid instructionId, TimeSpan delay)
        {
            ScheduledRetries.Add((instructionId, delay));
        }

        public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException("Not used by handler unit tests.");
    }
}
