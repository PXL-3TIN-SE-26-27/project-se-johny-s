using System.ComponentModel.DataAnnotations;

namespace CampusBook.Api.Options;

public class PricingOptions
{
    public const string SectionName = "Pricing";

    /// <summary>Fraction added to the price when the reservation ends in the weekend (0.25 = +25 %).</summary>
    [Range(typeof(decimal), "0", "1")]
    public decimal WeekendSurcharge { get; set; } = 0.25m;

    /// <summary>Fraction taken off the price while the campaign runs (0.10 = -10 %).</summary>
    [Range(typeof(decimal), "0", "1")]
    public decimal CampaignDiscount { get; set; } = 0m;

    public DateTime CampaignEndsAt { get; set; } = DateTime.MinValue;
}
