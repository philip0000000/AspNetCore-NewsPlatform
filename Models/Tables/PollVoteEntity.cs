using Azure;
using Azure.Data.Tables;

public class PollVoteEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "Poll"; // logical grouping
    public string RowKey { get; set; } = Guid.NewGuid().ToString(); // unique ID
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }

    // Custom properties
    public string Topic { get; set; } = string.Empty;
    public int VoteCount { get; set; }
}
