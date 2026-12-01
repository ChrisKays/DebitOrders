using DebitOrders.src;
using DebitOrders.src.Exceptions;
using DebitOrders.src.Models;

namespace DebitOrders.Tests.Models
{
    public class InstructionTests
    {
        private static Instruction NewReceived() =>
            new("CLIENT-1", 100m, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid().ToString());

        [Fact]
        public void New_instruction_starts_as_Received_with_one_history_entry()
        {
            var instruction = NewReceived();

            Assert.Equal(InstructionStatus.Received, instruction.Status);
            Assert.Single(instruction.History);
            Assert.Equal(InstructionStatus.Received, instruction.History[0].Status);
            Assert.False(instruction.IsTerminal);
        }

        [Theory]
        [InlineData(InstructionStatus.Received, InstructionStatus.Submitting, true)]
        [InlineData(InstructionStatus.Received, InstructionStatus.Accepted, false)]
        [InlineData(InstructionStatus.Received, InstructionStatus.Rejected, false)]
        [InlineData(InstructionStatus.Submitting, InstructionStatus.Accepted, true)]
        [InlineData(InstructionStatus.Submitting, InstructionStatus.Rejected, true)]
        [InlineData(InstructionStatus.Submitting, InstructionStatus.RetryPending, true)]
        [InlineData(InstructionStatus.Submitting, InstructionStatus.Failed, true)]
        [InlineData(InstructionStatus.RetryPending, InstructionStatus.Submitting, true)]
        [InlineData(InstructionStatus.RetryPending, InstructionStatus.Failed, false)]
        [InlineData(InstructionStatus.Accepted, InstructionStatus.Submitting, false)]
        [InlineData(InstructionStatus.Rejected, InstructionStatus.Submitting, false)]
        [InlineData(InstructionStatus.Failed, InstructionStatus.Submitting, false)]
        public void CanTransitionTo_matches_allowed_state_machine(InstructionStatus from, InstructionStatus to, bool expected)
        {
            var instruction = NewReceived();
            DriveToStatus(instruction, from);

            Assert.Equal(expected, instruction.CanTransitionTo(to));
        }

        [Fact]
        public void TransitionTo_disallowed_status_throws()
        {
            var instruction = NewReceived();

            var ex = Assert.Throws<InvalidInstructionTransitionException>(
                () => instruction.TransitionTo(InstructionStatus.Accepted));

            Assert.Equal(InstructionStatus.Received, ex.From);
            Assert.Equal(InstructionStatus.Accepted, ex.To);
            // The failed attempt must not have mutated state.
            Assert.Equal(InstructionStatus.Received, instruction.Status);
        }

        [Theory]
        [InlineData(InstructionStatus.Accepted)]
        [InlineData(InstructionStatus.Rejected)]
        [InlineData(InstructionStatus.Failed)]
        public void Terminal_statuses_allow_no_further_transitions(InstructionStatus terminalStatus)
        {
            var instruction = NewReceived();
            DriveToStatus(instruction, terminalStatus);

            Assert.True(instruction.IsTerminal);
            Assert.False(instruction.CanTransitionTo(InstructionStatus.Submitting));
            Assert.False(instruction.CanTransitionTo(InstructionStatus.RetryPending));
        }

        [Fact]
        public void TransitionTo_Submitting_increments_attempt_count_each_time()
        {
            var instruction = NewReceived();

            instruction.TransitionTo(InstructionStatus.Submitting);
            Assert.Equal(1, instruction.AttemptCount);

            instruction.TransitionTo(InstructionStatus.RetryPending);
            instruction.TransitionTo(InstructionStatus.Submitting);
            Assert.Equal(2, instruction.AttemptCount);
        }

        [Fact]
        public void TransitionTo_Accepted_records_partner_reference()
        {
            var instruction = NewReceived();
            instruction.TransitionTo(InstructionStatus.Submitting);

            instruction.TransitionTo(InstructionStatus.Accepted, partnerReference: "PARTNER-123");

            Assert.Equal("PARTNER-123", instruction.PartnerReference);
            Assert.Equal(3, instruction.History.Count);
        }

        // moves the instruction step by step until it reaches the target status
        private static void DriveToStatus(Instruction instruction, InstructionStatus target)
        {
            if (target == InstructionStatus.Received)
            {
                return;
            }

            instruction.TransitionTo(InstructionStatus.Submitting);
            if (target == InstructionStatus.Submitting)
            {
                return;
            }

            switch (target)
            {
                case InstructionStatus.Accepted:
                    instruction.TransitionTo(InstructionStatus.Accepted);
                    break;
                case InstructionStatus.Rejected:
                    instruction.TransitionTo(InstructionStatus.Rejected);
                    break;
                case InstructionStatus.RetryPending:
                    instruction.TransitionTo(InstructionStatus.RetryPending);
                    break;
                case InstructionStatus.Failed:
                    instruction.TransitionTo(InstructionStatus.Failed);
                    break;
            }
        }
    }
}
