namespace DebitOrders.src
{
    public enum InstructionStatus
    {
        Received,      // captured and valid, not yet sent to the partner
        Submitting,    // a worker has claimed it and is calling the partner
        Accepted,      // partner explicitly accepted (terminal)
        Rejected,      // partner business rejection (terminal)
        RetryPending,  // temporary failure or uncertain outcome, will retry
        Failed         // retries exhausted, needs manual review (terminal)
    }
}
