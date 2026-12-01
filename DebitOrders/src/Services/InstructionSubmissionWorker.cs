using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DebitOrders.src.Services
{
    /// <summary>
    /// This class is a background worker that processes instruction submissions from a queue.
    /// </summary>
    public sealed class InstructionSubmissionWorker : BackgroundService
    {
        private readonly IInstructionSubmissionQueue _queue;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<InstructionSubmissionWorker> _logger;

        public InstructionSubmissionWorker(IInstructionSubmissionQueue queue, IServiceScopeFactory scopeFactory, ILogger<InstructionSubmissionWorker> logger)
        {
            _queue = queue;
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await foreach (var instructionId in _queue.DequeueAllAsync(stoppingToken))
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
                    await mediator.Send(new Features.Instructions.ProcessInstructionSubmission.ProcessInstructionSubmissionCommand(instructionId), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unhandled error processing instruction {InstructionId}", instructionId);
                }
            }
        }
    }
}
