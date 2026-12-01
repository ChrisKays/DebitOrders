using DebitOrders.src.Models;

namespace DebitOrders.src.Dtos
{
    public sealed record InstructionHistoryEntryResponse(string Status, DateTimeOffset Timestamp, string? Note);

    public sealed record InstructionResponse(Guid Id, string ClientReference, decimal Amount, DateOnly CollectionDate, string Status, int AttemptCount, string? PartnerReference,
        string? FailureReason,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        IReadOnlyList<InstructionHistoryEntryResponse> History)
    {

        public static InstructionResponse FromDomain(Instruction instruction)
        {
            var history = instruction.History
                .Select(h => new InstructionHistoryEntryResponse(
                    h.Status.ToString(),
                    h.Timestamp,
                    h.Note))
                .ToList();

            return new InstructionResponse(
                instruction.Id,
                instruction.ClientReference,
                instruction.Amount,
                instruction.CollectionDate,
                instruction.Status.ToString(),
                instruction.AttemptCount,
                instruction.PartnerReference,
                instruction.FailureReason,
                instruction.CreatedAt,
                instruction.UpdatedAt,
                history);
        }
    }
}
