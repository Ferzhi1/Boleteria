using Api.BackgroundServices;
using Api.Data;
using Api.Endpoints;
using Api.Hubs;
using Api.Middleware;
using Application;
using Infrastructure;
using Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

const string DefaultSqliteConnection = "Data Source=concertticketing.db";
const string BlazorCorsPolicy = "BlazorUi";

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? DefaultSqliteConnection;
var qrSigningKey = builder.Configuration["QrCode:SigningKey"];
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5273", "https://localhost:7225"];

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString, qrSigningKey);
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));

builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddPolicy(BlazorCorsPolicy, policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddOpenApi();
builder.Services.AddHostedService<ExpiredHoldCleanupService>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // En desarrollo se evita redirigir HTTP a HTTPS para no romper preflight CORS con Blazor/SignalR.
    app.UseHttpsRedirection();
}

app.UseCors(BlazorCorsPolicy);

app.MapCatalogEndpoints();
app.MapTicketingEndpoints();
app.MapOrderingEndpoints();
app.MapIdentityEndpoints();
app.MapHub<SeatHub>("/hubs/seats");

await app.Services.InitializeDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    await app.Services.SeedDevelopmentDataAsync();
}

app.Run();

public partial class Program;
