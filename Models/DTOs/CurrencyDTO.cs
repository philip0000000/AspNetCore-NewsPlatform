namespace AFHP_NewsSite.Models.DTOs
{
    public class CurrencyDTO
    {
        public double? amount { get; set; }
        public string? baseCurrency { get; set; }
        public string? currency { get; set; }
        public int? months { get; set; }

        public int? year { get; set; }
        public int? month { get; set; }
    }
}
