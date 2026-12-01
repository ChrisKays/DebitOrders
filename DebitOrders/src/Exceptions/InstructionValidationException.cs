namespace DebitOrders.src.Exceptions
{
    /// <summary>
    /// Thrown when the request has invalid data, like a missing reference or a zero amount.
    /// </summary>
    public sealed class InstructionValidationException : Exception
    {
        public IReadOnlyList<string> Errors { get; }

        public InstructionValidationException(IReadOnlyList<string> errors)
            : base("Instruction failed validation: " + string.Join("; ", errors))
        {
            Errors = errors;
        }
    }
}
