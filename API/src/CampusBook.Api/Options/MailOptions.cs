using System.ComponentModel.DataAnnotations;

namespace CampusBook.Api.Options;

public class MailOptions
{
    public const string SectionName = "Mail";

    [Required]
    public string Host { get; set; } = "smtp.campus.local";

    [Required, EmailAddress]
    public string From { get; set; } = "noreply@campusbook.local";

    /// <summary>When set, mails are written to this directory instead of being sent over SMTP.</summary>
    public string PickupDirectory { get; set; } = "mail-out";

    [EmailAddress]
    public string AdminEmail { get; set; } = "facilities@campusbook.local";
}
