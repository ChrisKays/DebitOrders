using MediatR;
using DebitOrders.src.Models;
using DebitOrders.src.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DebitOrders.src.Features.Instructions.ProcessInstructionSubmission
{
    /// <summary>
    /// Sends the debit order to the partner and updates the status based on the answer.
    /// If the partner is down we retry, after MaxAttempts it gets marked as Failed.
    /// </summary>
    public sealed class ProcessInstructionSubmissionCommandHandler : IRequestHandler<ProcessInstructionSubmissionCommand, Unit>
    {
        private readonly IInstructionStore _store;
        private readonly IPartnerGateway _gateway;
        private readonly IInstructionSubmissionQueue _queue;
        private readonly RetryOptions _retryOptions;
        private readonly ILogger<ProcessInstructionSubmissionCommandHandler> _logger;

        public ProcessInstructionSubmissionCommandHandler(
            IInstructionStore store,
            IPartnerGateway gateway,
            IInstructionSubmissionQueue queue,
            IOptions<RetryOptions> retryOptions,
            ILogger<ProcessInstructionSubmissionCommandHandler> logger)
        {
            _store = store;
            _gateway = gateway;
            _queue = queue;
            _retryOptions = retryOptions.Value;
            _logger = logger;
        }

        public async Task<Unit> Handle(ProcessInstructionSubmissionCommand request, CancellationToken cancellationToken)
        {
            var instruction = _store.GetById(request.InstructionId);
            if (instruction is null)
            {
                _logger.LogWarning("Instruction {InstructionId} not found; dropping queued work item.", request.InstructionId);
                return Unit.Value;
            }

            lock (instruction)
            {
                // already done or already being sent, so skip it
                if (instruction.IsTerminal || !instruction.CanTransitionTo(InstructionStatus.Submitting))
                {
                    return Unit.Value;
                }

                instruction.TransitionTo(InstructionStatus.Submitting, $"Worker claimed instruction (attempt {instruction.AttemptCount + 1}).");
            }

            PartnerOutcome outcome;
            try
            {
                outcome = await _gateway.SubmitAsync(instruction, cancellationToken);
            }
            catch (Exception ex)
            {
                // we don't know if it worked, so treat it as unavailable and retry
                _logger.LogError(ex, "Partner gateway threw while submitting instruction {InstructionId}.", instruction.Id);
                outcome = PartnerOutcome.Unavailable($"Unexpected partner gateway error: {ex.Message}");
            }

            ApplyOutcome(instruction, outcome);
            return Unit.Value;
        }

        private void ApplyOutcome(Instruction instruction, PartnerOutcome outcome)
        {
            lock (instruction)
            {
                switch (outcome.Type)
                {
                    case PartnerOutcomeType.Accepted:
                        instruction.TransitionTo(
                            InstructionStatus.Accepted,
                            "Partner accepted the instruction.",
                            partnerReference: outcome.PartnerReference);
                        return;

                    case PartnerOutcomeType.Rejected:
                        instruction.TransitionTo(
                            InstructionStatus.Rejected,
                            "Partner rejected the instruction.",
                            failureReason: outcome.Reason);
                        return;

                    case PartnerOutcomeType.Unavailable when instruction.AttemptCount >= _retryOptions.MaxAttempts:
                        instruction.TransitionTo(
                            InstructionStatus.Failed,
                            $"Retries exhausted after {instruction.AttemptCount} attempt(s).",
                            failureReason: outcome.Reason);
                        return;

                    case PartnerOutcomeType.Unavailable:
                        instruction.TransitionTo(
                            InstructionStatus.RetryPending,
                            "Partner temporarily unavailable; scheduling retry.",
                            failureReason: outcome.Reason);

                        var delay = _retryOptions.ComputeBackoff(instruction.AttemptCount);
                        _queue.ScheduleRetry(instruction.Id, delay);
                        return;
                }
            }
        }
    }
}
