using MediatR;

namespace DebitOrders.src.Features.Instructions.SubmitInstruction
{
    // create a new debit order
    public sealed record SubmitInstructionCommand(
        string? ClientReference,
        decimal Amount,
        DateOnly? CollectionDate,
        string? IdempotencyKey) : IRequest<SubmitInstructionResult>;
}
