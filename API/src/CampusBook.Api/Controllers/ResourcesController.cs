using CampusBook.Api.Data;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Reservations;
using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

[ApiController]
[Route("api/resources")]
public class ResourcesController(
    ReservationBookingService bookingService,
    ResourceService resourceService,
    TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAvailability([FromQuery] DateTime? date)
    {
        return Ok(bookingService.GetAvailability(date ?? timeProvider.GetLocalNow().Date));
    }

    [HttpGet("{id}")]
    public IActionResult Get(int id)
    {
        var res = resourceService.GetById(id);

        if (res == null)
            return NotFound();

        return Ok(res);
    }
}
