using DebitOrders.src.Dtos;
using MediatR;
using DebitOrders.src.Models;
using DebitOrders.src.Services;

namespace DebitOrders.src.Features.Instructions.SubmitInstruction
{
    public sealed class SubmitInstructionCommandHandler : IRequestHandler<SubmitInstructionCommand, SubmitInstructionResult>
    {
        private readonly IInstructionStore _store;
        private readonly IInstructionSubmissionQueue _queue;

        public SubmitInstructionCommandHandler(IInstructionStore store, IInstructionSubmissionQueue queue)
        {
            _store = store;
            _queue = queue;
        }

        public async Task<SubmitInstructionResult> Handle(SubmitInstructionCommand request, CancellationToken cancellationToken)
        {
            var candidate = new Instruction(request.ClientReference!, request.Amount, request.CollectionDate!.Value, request.IdempotencyKey!);

            var addResult = _store.AddIfNotExists(candidate);

            if (addResult.IsNew)
            {
                // only queue new ones, duplicates must not be sent twice
                await _queue.EnqueueAsync(addResult.Instruction.Id, cancellationToken);
            }

            var response = InstructionResponse.FromDomain(addResult.Instruction);
            return new SubmitInstructionResult(response, !addResult.IsNew);
        }
    }
}
