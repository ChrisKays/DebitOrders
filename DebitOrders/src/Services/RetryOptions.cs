namespace DebitOrders.src.Services
{
    /// <summary>
    /// This is my retry mechanism for the instruction submission queue. It stores instructions in memory and allows for retrying them later.
    /// </summary>
    public sealed class RetryOptions
    {
        public const string SectionName = "Retry";

        ///The maximum number of submission attempts before an instruction is marked Failed
        public int MaxAttempts { get; init; } = 3;

        ///The initial delay before the first retry attempt, in milliseconds
        public TimeSpan BaseDelay { get; init; } = TimeSpan.FromMilliseconds(300);

        ///The maximum delay between retry attempts, in milliseconds    
        public TimeSpan MaxDelay { get; init; } = TimeSpan.FromSeconds(10);

        ///Calculate how long to wait before the next retry attempt, based on the number of attempts already made
        public TimeSpan ComputeBackoff(int attemptCount)
        {
            var exponent = Math.Max(0, attemptCount - 1);
            var delayMs = BaseDelay.TotalMilliseconds * Math.Pow(2, exponent);
            var delay = TimeSpan.FromMilliseconds(delayMs);
            return delay > MaxDelay ? MaxDelay : delay;
        }
    }
}
