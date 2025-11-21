namespace AFHP_NewsSite.Services.API
{
    using AFHP_NewsSite.Models.Tables;
    using AFHP_NewsSite.ViewModels.API;
    using Azure.Data.Tables;



    public class WeatherHistoryService : IWeatherHistoryService
    {
        public readonly IConfiguration _configuration;
        private readonly string _connectionString;
        private readonly string _tableName = "WeatherHistory";
        private readonly TableServiceClient _tableServiceClient;
        private readonly TableClient _tableClient;

        public WeatherHistoryService(IConfiguration config)
        {
            _configuration = config;
            _connectionString = _configuration["AzureWebJobsStorage"] 
                ?? throw new ArgumentNullException("AzureWebJobStorage connection string is not configured.");
            _tableServiceClient = new TableServiceClient(_connectionString);
            _tableClient = _tableServiceClient.GetTableClient(_tableName);
        }

        public async Task EnsureTableAsync() =>
            await _tableClient.CreateIfNotExistsAsync();

        public async Task AddSnapshotAsync(string city, WeatherDto dto)
        {
            await EnsureTableAsync(); // ensure table exists

            var entity = new WeatherHistoryEntity
            {
                PartitionKey = $"Weather-{city}",
                RowKey = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"), // unique RowKey
                City = city,
                TemperatureC = dto.TemperatureC,
                Humidity = dto.Humidity,
                WindSpeed = dto.WindSpeed,
                Icon = dto.Icon,
                CreatedUtc = DateTime.UtcNow
            };
            await _tableClient.AddEntityAsync(entity);
        }

        public async Task<IReadOnlyList<WeatherHistoryEntity>> GetHistoryAsync(string city, DateTime from, DateTime to)
        {
            await EnsureTableAsync();

            var pk = $"Weather-{city}";
            var filter = $"PartitionKey eq '{pk}' and Timestamp ge datetime'{from:O}' and Timestamp le datetime'{to:O}'";

            var results = new List<WeatherHistoryEntity>();
            await foreach (var entity in _tableClient.QueryAsync<TableEntity>(filter))
            {
                results.Add(new WeatherHistoryEntity
                {
                    PartitionKey = entity.PartitionKey,
                    RowKey = entity.RowKey,
                    Timestamp = entity.Timestamp,
                    ETag = entity.ETag,
                    City = entity.GetString("City") ?? "",
                    TemperatureC = entity.TryGetValue("TemperatureC", out var tempObj) ? Convert.ToDecimal(tempObj) : 0,
                    Humidity = entity.TryGetValue("Humidity", out var humObj) ? Convert.ToDecimal(humObj) : 0,
                    WindSpeed = entity.TryGetValue("WindSpeed", out var windObj) ? Convert.ToDecimal(windObj) : 0,
                    Icon = entity.GetString("Icon") ?? "",
                    CreatedUtc = entity.GetDateTime("CreatedUtc") ?? DateTime.MinValue
                });
            }

            return results.OrderBy(r => r.CreatedUtc).ToList();
    }   }

}

