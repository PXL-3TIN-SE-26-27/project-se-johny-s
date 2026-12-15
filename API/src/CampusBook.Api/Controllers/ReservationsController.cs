using System.Text;
using CampusBook.Api.Models;
using CampusBook.Api.Models.DTOs;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Reservations;

using Microsoft.AspNetCore.Mvc;

namespace CampusBook.Api.Controllers;

[ApiController]
[Route("api/reservations")]
public class ReservationsController(
    ReservationBookingService bookingService,
    ReservationLifecycleService lifecycleService,
    ReservationQueryService queryService,
    ExportService exportService) : ControllerBase
{
    [HttpGet]
    public IActionResult GetForUser([FromQuery] int userId)
    {
        if (userId <= 0) return BadRequest("userId is required");
        return Ok(queryService.GetForUser(userId));
    }

    [HttpGet("overdue")]
    public IActionResult Overdue()
    {
        return Ok(queryService.GetOverdue());
    }

    [HttpPost]
    public IActionResult Create([FromBody] CreateReservationRequest request)
    {
        var dto = bookingService.Create(request);
        return Ok(dto);
    }

    [HttpPost("{id}/confirm")]
    public IActionResult Confirm(int id)
    {
        var r = lifecycleService.Confirm(id);
        return Ok(new { r.Id, r.Status });
    }

    [HttpPost("{id}/checkout")]
    public IActionResult CheckOut(int id)
    {
        var r = lifecycleService.CheckOut(id);
        return Ok(new { r.Id, r.Status });
    }

    [HttpPost("{id}/return")]
    public IActionResult Return(int id)
    {
        var r = lifecycleService.Return(id);
        return Ok(new { r.Id, r.Status, r.Price });
    }

    [HttpPost("{id}/cancel")]
    public IActionResult Cancel(int id)
    {
        var r = lifecycleService.Cancel(id);
        return Ok(new { r.Id, r.Status });
    }

    [HttpPost("{id}/pay")]
    public IActionResult Pay(int id)
    {
        var r = lifecycleService.Pay(id);
        return Ok(new { r.Id, r.Status, r.Paid, r.PaymentRef });
    }

    [HttpPost("reminders")]
    public IActionResult Reminders()
    {
        var count = queryService.SendReminders();
        return Ok(new { sent = count });
    }

    [HttpGet("export")]
    public IActionResult Export([FromQuery] int userId)
    {
        if (userId <= 0) return BadRequest("userId is required");

        var csv = exportService.ToCsv(userId);

        return File(
            Encoding.UTF8.GetBytes(csv),
            "text/csv",
            "reservations.csv");
    }
}
