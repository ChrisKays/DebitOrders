using DebitOrders.src.Models;
using DebitOrders.src.Services;

namespace DebitOrders.Tests.Services
{
    public class InMemoryInstructionStoreTests
    {
        private static Instruction NewInstruction(string idempotencyKey, string clientReference = "CLIENT-1") =>
            new(clientReference, 100m, DateOnly.FromDateTime(DateTime.UtcNow), idempotencyKey);

        [Fact]
        public void AddIfNotExists_first_call_stores_and_reports_new()
        {
            var store = new InMemoryInstructionStore();
            var instruction = NewInstruction("key-1");

            var result = store.AddIfNotExists(instruction);

            Assert.True(result.IsNew);
            Assert.Same(instruction, result.Instruction);
            Assert.Same(instruction, store.GetById(instruction.Id));
        }

        [Fact]
        public void AddIfNotExists_same_idempotency_key_returns_original_without_storing_duplicate()
        {
            var store = new InMemoryInstructionStore();
            var first = NewInstruction("same-key");
            var second = NewInstruction("same-key");

            var firstResult = store.AddIfNotExists(first);
            var secondResult = store.AddIfNotExists(second);

            Assert.True(firstResult.IsNew);
            Assert.False(secondResult.IsNew);
            Assert.Same(first, secondResult.Instruction);
            Assert.Null(store.GetById(second.Id));
        }

        [Fact]
        public void GetById_unknown_id_returns_null()
        {
            var store = new InMemoryInstructionStore();

            Assert.Null(store.GetById(Guid.NewGuid()));
        }

        [Fact]
        public void Concurrent_duplicate_submissions_with_same_key_resolve_to_a_single_winner()
        {
            var store = new InMemoryInstructionStore();
            const string key = "race-key";

            var results = new System.Collections.Concurrent.ConcurrentBag<InstructionStoreAddResult>();

            Parallel.For(0, 50, _ =>
            {
                var instruction = NewInstruction(key);
                results.Add(store.AddIfNotExists(instruction));
            });

            Assert.Single(results, r => r.IsNew);
            Assert.True(results.Select(r => r.Instruction.Id).Distinct().Count() == 1);
        }
    }
}
