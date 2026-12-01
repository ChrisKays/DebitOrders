using DebitOrders.src.Models;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using System.Collections.Concurrent;

namespace DebitOrders.src.Services
{
    /// <summary>
    /// In a multi-instance deployment env, we will need a
    /// database with a unique constraint on the idempotency key, or an atomic "SET IF NOT EXISTS" in a
    /// distributed cache, so only one instance ever wins the race to create the instruction.
    /// </summary>
    public sealed class InMemoryInstructionStore : IInstructionStore
    {
        /// <summary>
        /// Why I use ConcurrentDictionary?
        /// A normal Dictionary is not safe for concurrent writes from multiple threads.
        ///
        /// Imagine two API requests arrive at exactly the same time and both try to save the same debit order.
        ///
        /// A ConcurrentDictionary provides thread-safe operations, helping prevent both requests from creating separate instructions with the same idempotency key.
        /// </summary>

        private readonly ConcurrentDictionary<string, Instruction> _instructionsByKey = new();
        private readonly ConcurrentDictionary<Guid, Instruction> _instructionsById = new();
       
        public InstructionStoreAddResult AddIfNotExists(Instruction instruction)
        {
            bool isNew = _instructionsByKey.TryAdd(instruction.IdempotencyKey, instruction);

            if (!isNew)
            {
                var existing = _instructionsByKey[instruction.IdempotencyKey];

                return new InstructionStoreAddResult(existing, false);
            }

            _instructionsById.TryAdd(instruction.Id, instruction);

            return new InstructionStoreAddResult(instruction, true);
        }

        public Instruction? GetById(Guid id)
        {
            if (_instructionsById.TryGetValue(id, out var instruction))
            {
                return instruction;
            }

            return null;
        }
    }
}
