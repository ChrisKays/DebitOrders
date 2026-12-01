namespace DebitOrders.src.Exceptions
{
    /// <summary>
    /// Thrown when we try to move a debit order to a status that is not allowed.
    /// </summary>
    public sealed class InvalidInstructionTransitionException : Exception
    {
        public InstructionStatus From { get; }
        public InstructionStatus To { get; }

        public InvalidInstructionTransitionException(InstructionStatus from, InstructionStatus to)
            : base($"Cannot transition instruction from '{from}' to '{to}'.")
        {
            From = from;
            To = to;
        }
    }
}
