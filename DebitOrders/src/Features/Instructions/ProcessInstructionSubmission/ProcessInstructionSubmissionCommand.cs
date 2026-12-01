using MediatR;

namespace DebitOrders.src.Features.Instructions.ProcessInstructionSubmission
{
    // used by the worker to send a debit order to the partner
    public sealed record ProcessInstructionSubmissionCommand(Guid InstructionId) : IRequest<Unit>;
}
