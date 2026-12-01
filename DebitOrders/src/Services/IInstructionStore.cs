using DebitOrders.src.Models;


namespace DebitOrders.src.Services
{
    public sealed record InstructionStoreAddResult(Instruction Instruction, bool IsNew);

    public interface IInstructionStore
    {
        //if the idempotency key does not already exist, add the instruction and return true, otherwise return false
        //
        InstructionStoreAddResult AddIfNotExists(Instruction instruction);
        Instruction? GetById(Guid id);
    }
}

