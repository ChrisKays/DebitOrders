using DebitOrders.src.Features.Instructions.SubmitInstruction;

namespace DebitOrders.Tests.Validation
{
    public class SubmitInstructionCommandValidatorTests
    {
        private readonly SubmitInstructionCommandValidator _validator = new();

        private static SubmitInstructionCommand ValidCommand() => new(
            "CLIENT-1",
            100m,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            "idem-key-1");

        [Fact]
        public void Valid_command_has_no_errors()
        {
            Assert.Empty(_validator.Validate(ValidCommand()));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Missing_ClientReference_is_rejected(string? clientReference)
        {
            var command = ValidCommand() with { ClientReference = clientReference };

            var errors = _validator.Validate(command);

            Assert.Contains(errors, e => e.Contains("ClientReference"));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100.5)]
        public void Zero_or_negative_amount_is_rejected(decimal amount)
        {
            var command = ValidCommand() with { Amount = amount };

            var errors = _validator.Validate(command);

            Assert.Contains(errors, e => e.Contains("Amount"));
        }

        [Fact]
        public void Missing_CollectionDate_is_rejected()
        {
            var command = ValidCommand() with { CollectionDate = null };

            var errors = _validator.Validate(command);

            Assert.Contains(errors, e => e.Contains("CollectionDate"));
        }

        [Fact]
        public void Past_CollectionDate_is_rejected()
        {
            var command = ValidCommand() with { CollectionDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)) };

            var errors = _validator.Validate(command);

            Assert.Contains(errors, e => e.Contains("past"));
        }

        [Fact]
        public void Far_future_CollectionDate_is_rejected()
        {
            var command = ValidCommand() with { CollectionDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(5)) };

            var errors = _validator.Validate(command);

            Assert.Contains(errors, e => e.Contains("future"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void Missing_IdempotencyKey_is_rejected(string? idempotencyKey)
        {
            var command = ValidCommand() with { IdempotencyKey = idempotencyKey };

            var errors = _validator.Validate(command);

            Assert.Contains(errors, e => e.Contains("Idempotency-Key"));
        }

        [Fact]
        public void Multiple_violations_are_all_reported()
        {
            var command = new SubmitInstructionCommand(null, -5m, null, null);

            var errors = _validator.Validate(command);

            Assert.Equal(4, errors.Count);
        }
    }
}
