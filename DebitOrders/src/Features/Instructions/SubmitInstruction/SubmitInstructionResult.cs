using DebitOrders.src.Dtos;

namespace DebitOrders.src.Features.Instructions.SubmitInstruction
{
    // IsDuplicate is true if this Idempotency-Key was already used
    public sealed record SubmitInstructionResult(InstructionResponse Instruction, bool IsDuplicate);
}
