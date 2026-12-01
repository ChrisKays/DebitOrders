using DebitOrders.src.Models;

namespace DebitOrders.src.Services
{
    // talks to the debit order partner
    public interface IPartnerGateway
    {
        Task<PartnerOutcome> SubmitAsync(Instruction instruction, CancellationToken cancellationToken);
    }
}
