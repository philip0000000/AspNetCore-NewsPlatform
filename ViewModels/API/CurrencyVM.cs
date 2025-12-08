using AFHP_NewsSite.Services.API;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.ViewModels.API
{
    public class CurrencyVM
    {
        public double Amount { get; set; } = 1;

        [Display(Name="From")]
        [StringLength(3)]
        public string? SelectedBaseCurrency { get; set; }

        [Display(Name = "To")]
        public string? SelectedCurrency { get; set; }

        [ValidateNever]
        public List<CurrencyInfo> ConvertionList { get; set; } = new List<CurrencyInfo>();

        [ValidateNever]
        public string? error { get; set; } = null;
    }
}
