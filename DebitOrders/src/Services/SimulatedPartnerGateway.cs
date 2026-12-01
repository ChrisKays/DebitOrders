using DebitOrders.src.Models;

namespace DebitOrders.src.Services
{
    /// <summary>
    /// Fake partner so we don't call a real one. The client reference decides the result:
    /// REJECT- = rejected
    /// UNAVAILABLE- = always down
    /// FLAKY- = down the first time, then accepted
    /// anything else = accepted
    /// </summary>
    public sealed class SimulatedPartnerGateway : IPartnerGateway
    {
        public const string ForceRejectPrefix = "REJECT-";
        public const string ForceUnavailablePrefix = "UNAVAILABLE-";
        public const string ForceFlakyPrefix = "FLAKY-";

        public async Task<PartnerOutcome> SubmitAsync(Instruction instruction, CancellationToken cancellationToken)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(50), cancellationToken);

            var reference = instruction.ClientReference;

            if (reference.StartsWith(ForceRejectPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return PartnerOutcome.Rejected("Partner declined the instruction (simulated business rejection).");
            }

            if (reference.StartsWith(ForceUnavailablePrefix, StringComparison.OrdinalIgnoreCase))
            {
                return PartnerOutcome.Unavailable("Partner gateway is temporarily unavailable (simulated outage).");
            }

            if (reference.StartsWith(ForceFlakyPrefix, StringComparison.OrdinalIgnoreCase) && instruction.AttemptCount <= 1)
            {
                return PartnerOutcome.Unavailable("Partner gateway timed out (simulated transient failure).");
            }

            return PartnerOutcome.Accepted($"PARTNER-{instruction.Id:N}");
        }
    }
}
