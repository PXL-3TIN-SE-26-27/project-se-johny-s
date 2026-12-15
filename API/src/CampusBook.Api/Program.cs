using CampusBook.Api.Data;
using CampusBook.Api.Infrastructure;
using CampusBook.Api.Middleware;
using CampusBook.Api.Options;
using CampusBook.Api.Services;
using CampusBook.Api.Services.Abstractions;
using CampusBook.Api.Services.Pricing;
using CampusBook.Api.Services.Reservations;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Business settings live in campus.config.json. Environment variables and command-line
// arguments are added again afterwards so they still win (e.g. Payment__MerchantId=...).
builder.Configuration
    .AddJsonFile("campus.config.json", optional: true)
    .AddEnvironmentVariables()
    .AddCommandLine(args);

AddValidatedOptions<MailOptions>(MailOptions.SectionName);
AddValidatedOptions<AuditOptions>(AuditOptions.SectionName);
AddValidatedOptions<PaymentOptions>(PaymentOptions.SectionName);
AddValidatedOptions<PricingOptions>(PricingOptions.SectionName);
AddValidatedOptions<ReservationOptions>(ReservationOptions.SectionName);

// HTTP pipeline services
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Clock. Inject TimeProvider instead of calling DateTime.Now, so tests can control the time.
builder.Services.AddSingleton(TimeProvider.System);

// Database
builder.Services.AddDbContext<CampusDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Campus") ?? "Data Source=campusbook.db"));
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();

// External systems (mail, audit log, payment provider)
builder.Services.AddSingleton<IMailer, SmtpMailer>();
builder.Services.AddSingleton<IAuditLogger, FileAuditLogger>();
builder.Services.AddSingleton<IPaymentGateway, LegacyPayGatewayWrapper>();

builder.Services.AddSingleton<IResourcePricingStrategy, RoomPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, LaptopPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, CameraPricingStrategy>();
builder.Services.AddSingleton<IResourcePricingStrategy, PrinterPricingStrategy>();
// Application services
builder.Services.AddSingleton<PriceCalculator>();
builder.Services.AddScoped<ReservationBookingService>();
builder.Services.AddScoped<ReservationLifecycleService>();
builder.Services.AddScoped<ReservationQueryService>();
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

// Binds a section of the configuration to T and fails at startup when a value is invalid,
// instead of at the first request that happens to use it.
void AddValidatedOptions<T>(string sectionName) where T : class
{
    builder.Services.AddOptions<T>()
        .Bind(builder.Configuration.GetSection(sectionName))
        .ValidateDataAnnotations()
        .ValidateOnStart();
}
