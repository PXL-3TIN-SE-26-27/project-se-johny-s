using CampusBook.Api.Data;
using CampusBook.Api.Middleware;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Pricing;
using CampusBook.Api.Services.Reservations;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// HTTP pipeline services
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Database
builder.Services.AddDbContext<CampusDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Campus") ?? "Data Source=campusbook.db"));
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();

builder.Services.AddSingleton<IResourcePricingStrategy, RoomPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, LaptopPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, CameraPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, PrinterPricingStrategy>();
// Application services
builder.Services.AddSingleton<PriceCalculator>();
builder.Services.AddScoped<ReservationService>();
builder.Services.AddScoped<ReservationValidator>();
builder.Services.AddScoped<ReservationPricingService>();
builder.Services.AddScoped<ReservationNotificationService>();
builder.Services.AddScoped<ReservationPaymentService>();
builder.Services.AddScoped<ResourceService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<StatsService>();
builder.Services.AddScoped<ExportService>();

// Cross-origin requests from the frontend
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CampusDbContext>();
    db.Database.EnsureCreated();
}

app.UseExceptionHandler();
app.UseCors();
app.MapControllers();
app.MapGet("/", () => "CampusBook API");

app.Run();
