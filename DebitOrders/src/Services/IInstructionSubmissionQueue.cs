namespace DebitOrders.src.Services
{
    /// <summary>
    /// this interface is used to make sure when a debit order is received, the API does not wait for the payment partner to process it.
    /// instead the API save the instruction, put it in a queue and return a response
    /// then a background service will process the queue and submit the instruction to the payment partner
    /// </summary>
    public interface IInstructionSubmissionQueue
    {
        //Add an instruction to the queue for submission to the payment partner
        Task EnqueueAsync(Guid instructionId, CancellationToken cancellationToken = default);
       
        //Schedule a retry for an instruction after a delay
        void ScheduleRetry(Guid instructionId, TimeSpan delay);
        //Get the next instruction from the queue for processing
        IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken cancellationToken);
    }
}
