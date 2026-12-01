namespace DebitOrders.src.Dtos
{
    public sealed record ValidationErrorResponse(string Title, IReadOnlyList<string> Errors);
}
