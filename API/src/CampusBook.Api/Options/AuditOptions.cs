using System.ComponentModel.DataAnnotations;

namespace CampusBook.Api.Options;

public class AuditOptions
{
    public const string SectionName = "Audit";

    [Required]
    public string LogPath { get; set; } = "audit.log";
}
