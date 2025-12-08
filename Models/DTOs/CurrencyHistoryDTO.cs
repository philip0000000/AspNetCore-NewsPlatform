namespace AFHP_NewsSite.Models.DTOs
{
    public class CurrencyHistoryDTO
    {
        public List<string> Labels { get; set; } = new List<string>();
        public List<double> Data { get; set; } = new List<double>();
    }
}
