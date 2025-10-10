using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.Models
{
    public class HistoricalData
    {
        [Key]
        public int Id { get; set; }  // Primary Key (required by EF)

        [Required]
        public DateTime Date { get; set; }                      // Date of the record

        [Required]
        public decimal Temperature { get; set; }

        [Required]
        public decimal Humidity { get; set; }

        [StringLength(100)]
        public string Condition { get; set; } = string.Empty;   // e.g., "Rain", "Sunny"
    }
}
