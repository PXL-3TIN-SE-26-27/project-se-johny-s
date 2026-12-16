using System.ComponentModel.DataAnnotations;

namespace CampusBook.Api.Models.DTOs;

public class CreateReservationRequest : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "UserId is required")]
    public int UserId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "ResourceId is required")]
    public int ResourceId { get; set; }

    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public bool Insurance { get; set; }
    public bool Delivery { get; set; }
    public bool Technician { get; set; }
    public bool Cleaning { get; set; }
    public bool ExtendedReturn { get; set; }
    public string Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (End <= Start)
        {
            yield return new ValidationResult(
                "End must be after start",
                [nameof(End)]);
            yield break;
        }

    }

    public void Validate(int maxHours, DateTime now)
    {
        var validationResults = new List<ValidationResult>();
        if (!Validator.TryValidateObject(
                this,
                new ValidationContext(this),
                validationResults,
                validateAllProperties: true))
        {
            throw new ArgumentException(validationResults[0].ErrorMessage);
        }

        if (Start < now.AddMinutes(-5))
        {
            throw new ArgumentException("Start is in the past");
        }

        if ((End - Start).TotalHours > maxHours)
        {
            throw new ArgumentException(
                "Reservation too long, max " + maxHours + " hours");
        }
    }
}
