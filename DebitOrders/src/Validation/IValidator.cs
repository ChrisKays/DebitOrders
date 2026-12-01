namespace DebitOrders.src.Validation
{
    // returns a list of errors, empty list means it's valid
    public interface IValidator<in TRequest>
    {
        IReadOnlyList<string> Validate(TRequest request);
    }
}
