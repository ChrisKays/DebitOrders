using DebitOrders.src.Dtos;
using MediatR;
using DebitOrders.src.Services;

namespace DebitOrders.src.Features.Instructions.GetInstructionById
{
    public sealed class GetInstructionByIdQueryHandler : IRequestHandler<GetInstructionByIdQuery, InstructionResponse?>
    {
        private readonly IInstructionStore _store;

        public GetInstructionByIdQueryHandler(IInstructionStore store)
        {
            _store = store;
        }

        public Task<InstructionResponse?> Handle(GetInstructionByIdQuery request, CancellationToken cancellationToken)
        {
            var instruction = _store.GetById(request.InstructionId);
            return Task.FromResult(instruction is null ? null : InstructionResponse.FromDomain(instruction));
        }
    }
}
