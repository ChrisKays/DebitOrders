using MediatR;
using DebitOrders.src.Dtos;

namespace DebitOrders.src.Features.Instructions.GetInstructionById
{
    // get one debit order by id
    public sealed record GetInstructionByIdQuery(Guid InstructionId) : IRequest<InstructionResponse?>;
}
