using DotNetEnv;
using Microsoft.AspNetCore.StaticFiles;
using EquipmentTracker.Api.Contracts;
using EquipmentTracker.Api.Data;
using EquipmentTracker.Api.Modules.Assets;
using EquipmentTracker.Api.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var envDirectory = new DirectoryInfo(Directory.GetCurrentDirectory());
while (envDirectory is not null && !File.Exists(Path.Combine(envDirectory.FullName, ".env")))
{
    envDirectory = envDirectory.Parent;
}
if (envDirectory is not null)
{
    Env.Load(Path.Combine(envDirectory.FullName, ".env"));
}

var builder = WebApplication.CreateBuilder(args);
var allowedOrigins = builder.Configuration["Cors:AllowedOrigins"]?
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? ["http://localhost:5500", "http://127.0.0.1:5500", "http://localhost:3000"];

builder.Services.AddCors(options => options.AddPolicy("FrontendPolicy", policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddControllers();
builder.Services.AddProblemDetails();

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings__Postgres is not set in the environment or repository .env file.");
builder.Services.AddDbContext<EquipmentDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IAssetRegistryService, AssetRegistryService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors("FrontendPolicy");
var frontendPath = Path.Combine(envDirectory?.FullName ?? Directory.GetCurrentDirectory(), "frontend");
if (Directory.Exists(frontendPath))
{
    var frontendProvider = new PhysicalFileProvider(frontendPath);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = frontendProvider });
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = frontendProvider,
        OnPrepareResponse = ctx =>
        {
            var contentType = ctx.Context.Response.ContentType;
            if (!string.IsNullOrEmpty(contentType) &&
                (contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) ||
                 contentType.StartsWith("application/javascript", StringComparison.OrdinalIgnoreCase) ||
                 contentType.StartsWith("text/javascript", StringComparison.OrdinalIgnoreCase)))
            {
                ctx.Context.Response.ContentType = $"{contentType}; charset=utf-8";
            }
        }
    });
}
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EquipmentDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.Run();
public partial class Program;
