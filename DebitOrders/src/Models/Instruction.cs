using DebitOrders.src.Exceptions;

namespace DebitOrders.src.Models
{
    /// <summary>
    /// This class my business logic and state for a single debit order instuction
    /// Keeping track of a debit order
    /// Knowing its current status
    /// Controlling which status changes are allowed
    /// Counting how many times the debit order has been submitted
    /// Keeping a history of everything that happened.
    /// </summary>
    public sealed class Instruction
    {
        /// <summary>
        /// Maps each status to the set of statuses it is allowed to move to.
        /// If a debit order has already been submitted, it cannot be submitted again. If it has failed, it can be retried. If it has succeeded, it cannot be retried. 
        /// We should not never allow a debit order to move back to a previous status, as that would be confusing and could lead to errors.
        /// </summary>
        private static readonly IReadOnlyDictionary<InstructionStatus, InstructionStatus[]> AllowedTransitions =
            new Dictionary<InstructionStatus, InstructionStatus[]>
            {
                [InstructionStatus.Received] = new[] { InstructionStatus.Submitting },
                [InstructionStatus.Submitting] = new[]
                {
                    InstructionStatus.Accepted,
                    InstructionStatus.Rejected,
                    InstructionStatus.RetryPending,
                    InstructionStatus.Failed
                },
                [InstructionStatus.RetryPending] = new[]
                {
                    InstructionStatus.Submitting
                },
                [InstructionStatus.Accepted] = Array.Empty<InstructionStatus>(),
                [InstructionStatus.Rejected] = Array.Empty<InstructionStatus>(),
                [InstructionStatus.Failed] = Array.Empty<InstructionStatus>(),
            };

        private readonly List<InstructionHistoryEntry> _history = new();

        public Guid Id { get; }
        public string ClientReference { get; }
        public decimal Amount { get; }
        public DateOnly CollectionDate { get; }
        public string IdempotencyKey { get; }
        public InstructionStatus Status { get; private set; }
        public int AttemptCount { get; private set; }
        public string? PartnerReference { get; private set; }
        public string? FailureReason { get; private set; }
        public DateTimeOffset CreatedAt { get; }
        public DateTimeOffset UpdatedAt { get; private set; }
        public IReadOnlyList<InstructionHistoryEntry> History => _history;
        //public static bool IsTerminalStatus(InstructionStatus status) =>
        //    status is InstructionStatus.Accepted or InstructionStatus.Rejected or InstructionStatus.Failed;
        public static bool IsTerminalStatus(InstructionStatus instructionStatus)
        {
            if (instructionStatus == InstructionStatus.Accepted || instructionStatus == InstructionStatus.Rejected || instructionStatus == InstructionStatus.Failed)
                return true;
            return false;
        }
        public bool IsTerminal => IsTerminalStatus(Status);

        public Instruction(string clientReference, decimal amount,DateOnly collectionDate, string idempotencyKey, TimeProvider? timeProvider = null)
        {
            var now = (timeProvider ?? TimeProvider.System).GetUtcNow();

            Id = Guid.NewGuid();
            ClientReference = clientReference;
            Amount = amount;
            CollectionDate = collectionDate;
            IdempotencyKey = idempotencyKey;
            Status = InstructionStatus.Received;
            CreatedAt = now;
            UpdatedAt = now;

            _history.Add(new InstructionHistoryEntry(Status, now, "Instruction received and captured."));
        }

        /// <summary>
        /// This method attempts to transition the instruction to a new status. If the transition is not allowed, an exception is thrown.
        /// </summary>
        public void TransitionTo(
            InstructionStatus newStatus,
            string? note = null,
            string? partnerReference = null,
            string? failureReason = null,
            TimeProvider? timeProvider = null)
        {
            if (!CanTransitionTo(newStatus))
            {
                throw new InvalidInstructionTransitionException(Status, newStatus);
            }

            if (newStatus == InstructionStatus.Submitting)
            {
                AttemptCount++;
            }

            if (partnerReference is not null)
            {
                PartnerReference = partnerReference;
            }

            if (failureReason is not null)
            {
                FailureReason = failureReason;
            }

            Status = newStatus;
            UpdatedAt = (timeProvider ?? TimeProvider.System).GetUtcNow();
            _history.Add(new InstructionHistoryEntry(Status, UpdatedAt, note));
        }

        public bool CanTransitionTo(InstructionStatus newStatus)
        {
            if (AllowedTransitions.TryGetValue(Status, out var allowed) && allowed.Contains(newStatus))
                return true;
     
            return false;
        }
    }
}
