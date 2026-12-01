using DebitOrders.src.Validation;

namespace DebitOrders.src.Features.Instructions.SubmitInstruction
{
    public sealed class SubmitInstructionCommandValidator : IValidator<SubmitInstructionCommand>
    {
        // stops dates that are way too far ahead, like a wrong year
        private static readonly int MaxDaysInFuture = 365;

        public IReadOnlyList<string> Validate(SubmitInstructionCommand request)
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(request.ClientReference))
            {
                errors.Add("ClientReference is required.");
            }

            if (request.Amount <= 0)
            {
                errors.Add("Amount must be greater than zero.");
            }
                       
            if (request.CollectionDate is null)
            {
                errors.Add("CollectionDate is required.");
            }
            else
            {
                var today = DateOnly.FromDateTime(DateTime.UtcNow);
                if (request.CollectionDate.Value < today)
                {
                    errors.Add("CollectionDate cannot be in the past.");
                }
                else if (request.CollectionDate.Value > today.AddDays(MaxDaysInFuture))
                {
                    errors.Add($"CollectionDate cannot be more than {MaxDaysInFuture} days in the future.");
                }
            }

            if (string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                errors.Add("The 'Idempotency-Key' header is required.");
            }

            return errors;
        }
    }
}
