using DebitOrders.src.Dtos;
using DebitOrders.src.Features.Instructions.GetInstructionById;
using DebitOrders.src.Features.Instructions.SubmitInstruction;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace DebitOrders.Controllers
{
    // controller only passes requests to the mediator, the logic is in the handlers
    [ApiController]
    [Route("instructions")]
    public sealed class InstructionsController : ControllerBase
    {
        private readonly IMediator _mediator;

        public InstructionsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // creates a new debit order
        // if the same Idempotency-Key is sent again we return the existing one with 200
        [HttpPost]
        [ProducesResponseType(typeof(InstructionResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(InstructionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<InstructionResponse>> Submit(
            [FromBody] SubmitInstructionRequest request,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            CancellationToken cancellationToken)
        {
            var command = new SubmitInstructionCommand(
                request.ClientReference,
                request.Amount,
                request.CollectionDate,
                idempotencyKey);

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsDuplicate)
            {
                return Ok(result.Instruction);
            }

            return CreatedAtAction(nameof(GetById), new { id = result.Instruction.Id }, result.Instruction);
        }

        // get a debit order with its status and history
        [HttpGet("{id:guid}")]
        [ProducesResponseType(typeof(InstructionResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<InstructionResponse>> GetById(Guid id, CancellationToken cancellationToken)
        {
            var response = await _mediator.Send(new GetInstructionByIdQuery(id), cancellationToken);
            return response is null ? NotFound() : Ok(response);
        }
    }
}
