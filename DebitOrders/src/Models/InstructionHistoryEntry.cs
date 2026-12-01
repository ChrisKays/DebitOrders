namespace DebitOrders.src.Models
{
    /// <summary>
    /// This class keep record of the history of a single debit order instructio.
    /// </summary>
    /// <param name="Status"></param>
    /// <param name="Timestamp"></param>
    /// <param name="Note"></param>
    public sealed record InstructionHistoryEntry(InstructionStatus Status, DateTimeOffset Timestamp, string? Note);
}
