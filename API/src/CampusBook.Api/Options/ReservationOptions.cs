using System.ComponentModel.DataAnnotations;

namespace CampusBook.Api.Options;

public class ReservationOptions
{
    public const string SectionName = "Reservations";

    [Range(1, int.MaxValue)]
    public int MaxHours { get; set; } = 72;
}
