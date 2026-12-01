using DebitOrders.src;
using DebitOrders.src.Features.Instructions.ProcessInstructionSubmission;
using DebitOrders.src.Models;
using DebitOrders.src.Services;
using DebitOrders.Tests.TestDoubles;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace DebitOrders.Tests.Features
{
    public class ProcessInstructionSubmissionCommandHandlerTests
    {
        private static Instruction StoredReceivedInstruction(IInstructionStore store, string clientReference, string? idempotencyKey = null)
        {
            var instruction = new Instruction(
                clientReference,
                100m,
                DateOnly.FromDateTime(DateTime.UtcNow),
                idempotencyKey ?? Guid.NewGuid().ToString());
            return store.AddIfNotExists(instruction).Instruction;
        }

        private static ProcessInstructionSubmissionCommandHandler CreateHandler(
            IInstructionStore store,
            RecordingSubmissionQueue queue,
            int maxAttempts = 3)
        {
            var retryOptions = Options.Create(new RetryOptions
            {
                MaxAttempts = maxAttempts,
                BaseDelay = TimeSpan.FromMilliseconds(1),
                MaxDelay = TimeSpan.FromMilliseconds(5)
            });

            return new ProcessInstructionSubmissionCommandHandler(
                store,
                new SimulatedPartnerGateway(),
                queue,
                retryOptions,
                NullLogger<ProcessInstructionSubmissionCommandHandler>.Instance);
        }

        [Fact]
        public async Task Acceptance_path_moves_instruction_to_Accepted_with_partner_reference()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var instruction = StoredReceivedInstruction(store, "CLIENT-1");
            var handler = CreateHandler(store, queue);

            await handler.Handle(new ProcessInstructionSubmissionCommand(instruction.Id), CancellationToken.None);

            Assert.Equal(InstructionStatus.Accepted, instruction.Status);
            Assert.NotNull(instruction.PartnerReference);
            Assert.Equal(1, instruction.AttemptCount);
            Assert.Empty(queue.ScheduledRetries);
        }

        [Fact]
        public async Task Rejection_path_moves_instruction_to_Rejected_and_is_terminal()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var instruction = StoredReceivedInstruction(store, "REJECT-CLIENT");
            var handler = CreateHandler(store, queue);

            await handler.Handle(new ProcessInstructionSubmissionCommand(instruction.Id), CancellationToken.None);

            Assert.Equal(InstructionStatus.Rejected, instruction.Status);
            Assert.True(instruction.IsTerminal);
            Assert.NotNull(instruction.FailureReason);
            Assert.Empty(queue.ScheduledRetries);
        }

        [Fact]
        public async Task Temporary_unavailability_moves_to_RetryPending_and_schedules_a_retry()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var instruction = StoredReceivedInstruction(store, "UNAVAILABLE-CLIENT");
            var handler = CreateHandler(store, queue, maxAttempts: 3);

            await handler.Handle(new ProcessInstructionSubmissionCommand(instruction.Id), CancellationToken.None);

            Assert.Equal(InstructionStatus.RetryPending, instruction.Status);
            Assert.False(instruction.IsTerminal);
            Assert.Single(queue.ScheduledRetries, r => r.InstructionId == instruction.Id);
        }

        [Fact]
        public async Task Retries_are_exhausted_after_MaxAttempts_and_instruction_becomes_Failed()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var instruction = StoredReceivedInstruction(store, "UNAVAILABLE-CLIENT");
            var handler = CreateHandler(store, queue, maxAttempts: 2);

            await handler.Handle(new ProcessInstructionSubmissionCommand(instruction.Id), CancellationToken.None);
            Assert.Equal(InstructionStatus.RetryPending, instruction.Status);

            await handler.Handle(new ProcessInstructionSubmissionCommand(instruction.Id), CancellationToken.None);

            Assert.Equal(InstructionStatus.Failed, instruction.Status);
            Assert.True(instruction.IsTerminal);
            Assert.Equal(2, instruction.AttemptCount);
        }

        [Fact]
        public async Task Flaky_partner_recovers_on_retry_and_ends_Accepted()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var instruction = StoredReceivedInstruction(store, "FLAKY-CLIENT");
            var handler = CreateHandler(store, queue, maxAttempts: 3);

            await handler.Handle(new ProcessInstructionSubmissionCommand(instruction.Id), CancellationToken.None);
            Assert.Equal(InstructionStatus.RetryPending, instruction.Status);

            await handler.Handle(new ProcessInstructionSubmissionCommand(instruction.Id), CancellationToken.None);

            Assert.Equal(InstructionStatus.Accepted, instruction.Status);
        }

        [Fact]
        public async Task Already_terminal_instruction_is_skipped_without_throwing()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var instruction = StoredReceivedInstruction(store, "CLIENT-1");
            instruction.TransitionTo(InstructionStatus.Submitting);
            instruction.TransitionTo(InstructionStatus.Accepted);
            var handler = CreateHandler(store, queue);

            await handler.Handle(new ProcessInstructionSubmissionCommand(instruction.Id), CancellationToken.None);

            Assert.Equal(InstructionStatus.Accepted, instruction.Status); // unchanged, no exception
        }

        [Fact]
        public async Task Unknown_instruction_id_is_ignored()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var handler = CreateHandler(store, queue);

            await handler.Handle(new ProcessInstructionSubmissionCommand(Guid.NewGuid()), CancellationToken.None);
            // No exception means the missing-instruction guard worked.
        }
    }
}
