using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AFHP_NewsSite.Models
{
    public class WeatherForecast
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Summary { get; set; } = string.Empty;

        [Required]
        public decimal TemperatureC { get; set; }

        [Required]
        public decimal TemperatureF { get; set; }

        [Required]
        public decimal Humidity { get; set; }

        [Required]
        public decimal WindSpeed { get; set; }

        [Required]
        public DateTime Date { get; set; }

        [Required]
        [StringLength(50)]
        public string City { get; set; } = string.Empty;

        [Required]
        [StringLength(250)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Icon { get; set; } = string.Empty;
    }
}
