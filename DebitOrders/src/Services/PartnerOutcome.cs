namespace DebitOrders.src.Services
{
    public enum PartnerOutcomeType
    {
        Accepted,
        Rejected,
        Unavailable
    }


    //public sealed record PartnerOutcome
    //{
    //    public PartnerOutcomeType Type { get; set; }
    //    public string? PartnerReference { get; set; }
    //    public string? Reason { get; set; }
    //}


    public sealed record PartnerOutcome(PartnerOutcomeType Type, string? PartnerReference, string? Reason)
    {
        public static PartnerOutcome Accepted(string partnerReference) =>
            new(PartnerOutcomeType.Accepted, partnerReference, null);

        public static PartnerOutcome Rejected(string reason) =>
            new(PartnerOutcomeType.Rejected, null, reason);

        public static PartnerOutcome Unavailable(string reason) =>
            new(PartnerOutcomeType.Unavailable, null, reason);
    }
}
