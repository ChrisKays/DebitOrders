using DebitOrders.src.Features.Instructions.SubmitInstruction;
using DebitOrders.src.Services;
using DebitOrders.Tests.TestDoubles;

namespace DebitOrders.Tests.Features
{
    public class SubmitInstructionCommandHandlerTests
    {
        private static SubmitInstructionCommand ValidCommand(string idempotencyKey) => new(
            "CLIENT-1",
            100m,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            idempotencyKey);

        [Fact]
        public async Task New_submission_is_stored_and_enqueued_for_partner_submission()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var handler = new SubmitInstructionCommandHandler(store, queue);

            var result = await handler.Handle(ValidCommand("key-1"), CancellationToken.None);

            Assert.False(result.IsDuplicate);
            Assert.Single(queue.Enqueued, result.Instruction.Id);
            Assert.NotNull(store.GetById(result.Instruction.Id));
        }

        [Fact]
        public async Task Repeated_idempotency_key_is_not_enqueued_again_and_returns_original_instruction()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var handler = new SubmitInstructionCommandHandler(store, queue);

            var first = await handler.Handle(ValidCommand("duplicate-key"), CancellationToken.None);
            var second = await handler.Handle(ValidCommand("duplicate-key"), CancellationToken.None);

            Assert.False(first.IsDuplicate);
            Assert.True(second.IsDuplicate);
            Assert.Equal(first.Instruction.Id, second.Instruction.Id);
            Assert.Single(queue.Enqueued); // duplicate should not be queued again
        }

        [Fact]
        public async Task Different_idempotency_keys_create_separate_instructions()
        {
            var store = new InMemoryInstructionStore();
            var queue = new RecordingSubmissionQueue();
            var handler = new SubmitInstructionCommandHandler(store, queue);

            var first = await handler.Handle(ValidCommand("key-a"), CancellationToken.None);
            var second = await handler.Handle(ValidCommand("key-b"), CancellationToken.None);

            Assert.NotEqual(first.Instruction.Id, second.Instruction.Id);
            Assert.Equal(2, queue.Enqueued.Count);
        }
    }
}
