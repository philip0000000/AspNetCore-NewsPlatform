namespace AFHP_NewsSite.Services
{
    public interface IPaymentManager
    {
        string ProcessorName { get; }
        Task<bool> SetCancelAtPeriodEnd(string subscriptionId, bool cancel);
    }
}