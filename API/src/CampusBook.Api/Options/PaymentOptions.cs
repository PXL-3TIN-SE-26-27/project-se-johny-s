using System.ComponentModel.DataAnnotations;

namespace CampusBook.Api.Options;

public class PaymentOptions
{
    public const string SectionName = "Payment";

    [Required]
    public string MerchantId { get; set; } = "CAMPUS-0042";
}
