using DebitOrders.src;
using DebitOrders.src.Models;
using DebitOrders.src.Services;

namespace DebitOrders.Tests.Services
{
    public class SimulatedPartnerGatewayTests
    {
        private readonly SimulatedPartnerGateway _gateway = new();

        private static Instruction NewInstruction(string clientReference) =>
            new(clientReference, 100m, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid().ToString());

        [Fact]
        public async Task Default_reference_is_accepted_with_a_partner_reference()
        {
            var instruction = NewInstruction("CLIENT-1");

            var outcome = await _gateway.SubmitAsync(instruction, CancellationToken.None);

            Assert.Equal(PartnerOutcomeType.Accepted, outcome.Type);
            Assert.False(string.IsNullOrWhiteSpace(outcome.PartnerReference));
        }

        [Fact]
        public async Task REJECT_prefix_is_always_rejected()
        {
            var instruction = NewInstruction("REJECT-CLIENT");

            var outcome = await _gateway.SubmitAsync(instruction, CancellationToken.None);

            Assert.Equal(PartnerOutcomeType.Rejected, outcome.Type);
            Assert.NotNull(outcome.Reason);
        }

        [Fact]
        public async Task UNAVAILABLE_prefix_is_always_unavailable()
        {
            var instruction = NewInstruction("UNAVAILABLE-CLIENT");

            var outcome = await _gateway.SubmitAsync(instruction, CancellationToken.None);

            Assert.Equal(PartnerOutcomeType.Unavailable, outcome.Type);
        }

        [Fact]
        public async Task FLAKY_prefix_fails_first_attempt_then_succeeds_on_retry()
        {
            var instruction = NewInstruction("FLAKY-CLIENT");
            instruction.TransitionTo(InstructionStatus.Submitting); // attempt 1

            var firstOutcome = await _gateway.SubmitAsync(instruction, CancellationToken.None);
            Assert.Equal(PartnerOutcomeType.Unavailable, firstOutcome.Type);

            instruction.TransitionTo(InstructionStatus.RetryPending);
            instruction.TransitionTo(InstructionStatus.Submitting); // attempt 2

            var secondOutcome = await _gateway.SubmitAsync(instruction, CancellationToken.None);
            Assert.Equal(PartnerOutcomeType.Accepted, secondOutcome.Type);
        }
    }
}
