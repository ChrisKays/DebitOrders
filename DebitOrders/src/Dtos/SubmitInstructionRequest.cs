namespace DebitOrders.src.Dtos
{
    public sealed class SubmitInstructionRequest
    {
        public string? ClientReference { get; set; }
        public decimal Amount { get; set; }
        public DateOnly? CollectionDate { get; set; }
    }
}
