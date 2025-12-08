using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.Models.Tables;
using Azure.Data.Tables;

namespace AFHP_NewsSite.Services.API
{
    public class CurrencyHistoryService : ICurrencyHistoryService
    {
        private const string TABLE = "CurrencyHistory";

        private readonly ILogger<CurrencyHistoryService> _logger;
        private string? _connectionString = null;

        public CurrencyHistoryService(
            IConfiguration configuration,
            ILogger<CurrencyHistoryService> logger
        )
        {
            _logger = logger;

            _connectionString = configuration.GetValue<string>("AzureWebJobsStorage");
        }

        public async Task<CurrencyHistoryDTO> GetCurrencyHistoryByMonthAsync(string baseCurrency, string currency, int year, int month)
        {
            var dto = new CurrencyHistoryDTO();

            if (_connectionString == null)
                return dto;

            var client = new TableClient(_connectionString, TABLE);
            await client.CreateIfNotExistsAsync();

            var partitionKey = $"{baseCurrency}-{currency}";
            var date = new DateTime(year, month, 1);
            var yearAndMonth = date.ToString("yyyy-MM");
            string upperBound = yearAndMonth + char.MaxValue;
            var query = client
                .QueryAsync<CurrencyHistoryEntity>(
                c => c.PartitionKey == partitionKey &&
                c.RowKey.CompareTo(yearAndMonth) >= 0 &&
                c.RowKey.CompareTo(upperBound) <= 0);

            var entities = new List<CurrencyHistoryEntity>();
            await foreach (var entity in query)
            {
                entities.Add(entity);
            }

            var resultDictionary = entities.ToDictionary(e => e.RowKey, e => e.Value);

            while (date.Month == month)
            {
                var label = date.ToString("yyyy-MM-dd");
                dto.Labels.Add(label);
                dto.Data.Add(resultDictionary.GetValueOrDefault(label));

                date = date.AddDays(1);
            }

            return dto;
        }

        public async Task<CurrencyHistoryDTO> GetCurrencyHistoryByTimespanAsync(string baseCurrency, string currency, int months, bool invert)
        {
            var dto = new CurrencyHistoryDTO();

            if (_connectionString == null)
                return dto;

            var client = new TableClient(_connectionString, TABLE);
            await client.CreateIfNotExistsAsync();

            var partitionKey = !invert ? $"{baseCurrency}-{currency}" : $"{currency}-{baseCurrency}";

            var now = DateTime.UtcNow;
            var startDate = now.AddMonths(-months).ToString("yyyy-MM-dd");
            var endDate = now.ToString("yyyy-MM-dd");

            var query = client
               .QueryAsync<CurrencyHistoryEntity>(
               c => c.PartitionKey == partitionKey &&
               c.RowKey.CompareTo(startDate) >= 0 &&
               c.RowKey.CompareTo(endDate) <= 0);

            await foreach (var entity in query)
            {
                dto.Labels.Add(entity.RowKey);
                dto.Data.Add(invert && entity.Value > 0 ? 1 / entity.Value : entity.Value);
            }

            return dto;
        }
    }
}
