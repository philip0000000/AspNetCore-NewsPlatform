using Azure;
using Azure.Data.Tables;

public class NewsletterSubscriptionEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "Newsletter";
    public string RowKey { get; set; } = string.Empty; // Use UserId or Email
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    public bool IsSubscribed { get; set; }
    public string Tier { get; set; } = "Basic"; // Basic, Premium, etc.
    public string? Category { get; set; } // Tech, Finance, Lifestyle
    public DateTime? SubscribedOn { get; set; }
    public DateTime? UnsubscribedOn { get; set; }
}

