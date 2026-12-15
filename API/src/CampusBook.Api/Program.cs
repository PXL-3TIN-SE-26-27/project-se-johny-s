using CampusBook.Api.Data;
using CampusBook.Api.Infrastructure;
using CampusBook.Api.Middleware;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Abstractions;
using CampusBook.Api.Services.Pricing;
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

// External systems (mail, audit log, payment provider)
builder.Services.AddSingleton<IMailer>(_ => new SmtpMailer("smtp.campus.local"));
builder.Services.AddSingleton<IAuditLogger, FileAuditLogger>();
builder.Services.AddSingleton<IPaymentGateway>(_ => new LegacyPayGatewayWrapper(AppConfig.Instance.MerchantId));

builder.Services.AddSingleton<IResourcePricingStrategy, RoomPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, LaptopPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, CameraPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, PrinterPricingStrategy>();
// Application services
builder.Services.AddSingleton<PriceCalculator>();
builder.Services.AddScoped<ReservationService>();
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
