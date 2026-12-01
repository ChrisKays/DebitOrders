using Microsoft.Extensions.Logging;
using System.Collections;
using System.Drawing;
using System.Threading.Channels;

namespace DebitOrders.src.Services
{

    public sealed class InstructionSubmissionQueue : IInstructionSubmissionQueue
    {
        private readonly Channel<Guid> _channel;
        private readonly ILogger<InstructionSubmissionQueue> _logger;

        public InstructionSubmissionQueue(ILogger<InstructionSubmissionQueue> logger)
        {
            _logger = logger;
            _channel = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions
                {
                    SingleReader = true
                });
        }

        public Task EnqueueAsync(Guid instructionId, CancellationToken cancellationToken = default)
        {
            return _channel.Writer.WriteAsync(instructionId, cancellationToken).AsTask();
        }

        public void ScheduleRetry(Guid instructionId, TimeSpan delay)
        {
            var queue = AddToQueueAfterDelayAsync(instructionId, delay);
        }

        private async Task AddToQueueAfterDelayAsync(Guid instructionId, TimeSpan delay)
        {
            try
            {
                await Task.Delay(delay);
                await EnqueueAsync(instructionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not schedule retry for instruction {InstructionId}", instructionId);
            }
        }

        public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken)
        {
            return _channel.Reader.ReadAllAsync(cancellationToken);
        }
    }

}
