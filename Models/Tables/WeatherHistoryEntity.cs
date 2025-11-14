using Azure;
using Azure.Data.Tables;

namespace AFHP_NewsSite.Models.Tables
{
    public class WeatherHistoryEntity : ITableEntity
    {
        public string PartitionKey { get; set; } = string.Empty;
        public string RowKey { get; set; } = string.Empty;
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }

        public string City { get; set; } = string.Empty;
        public decimal TemperatureC { get; set; }
        public decimal Humidity { get; set; }
        public decimal WindSpeed { get; set; }
        public string Icon { get; set; } = string.Empty;
        public DateTime CreatedUtc { get; set; }

        public WeatherHistoryEntity() { } // Required for deserialization
    }
}
