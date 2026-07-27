using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NissensSync.Core.Interfaces;
using NissensSync.Worker;
using NissensSync.Worker.Configuration;
using NissensSync.Worker.Data;
using NissensSync.Worker.Services;
using NissensSync.Worker.Workers;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

// ─── TEST LOCAL (quitar en producción) ──────────────────────────
//var csvPath = @"E:\garbage\RadiadorsSoler\recambio facil\Ficheroscsv\NissensStockFile.csv";
//LocalTestRunner.RunLocalCsvTest(csvPath);

// ─── Serilog ────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();

builder.Services.AddSerilog();

// ─── Configuración fuertemente tipada ───────────────────────────
builder.Services.Configure<NissensFtpConfig>(
    builder.Configuration.GetSection(NissensFtpConfig.Section));

builder.Services.Configure<RecambioFacilConfig>(
    builder.Configuration.GetSection(RecambioFacilConfig.Section));

// ─── Base de datos (SQLite con EF Core) ─────────────────────────
var connString = builder.Configuration.GetConnectionString("SyncDb")!;

builder.Services.AddDbContextFactory<SyncDbContext>(options =>
    options.UseSqlite(connString));

// ─── Servicios de dominio ────────────────────────────────────────
builder.Services.AddTransient<IFtpService, FtpService>();
builder.Services.AddTransient<ICsvParserService, CsvParserService>();
builder.Services.AddTransient<IStockMapperService, StockMapperService>();
builder.Services.AddTransient<ISyncStateService, SyncStateService>();
builder.Services.AddSingleton<EmailNotificationService>();

// ─── HttpClient con reintentos (Polly) ───────────────────────────
builder.Services
    .AddHttpClient<IRecambioFacilClient, RecambioFacilClient>((serviceProvider, client) =>
    {
        var config = serviceProvider
            .GetRequiredService<IConfiguration>()
            .GetSection(RecambioFacilConfig.Section)
            .Get<RecambioFacilConfig>()!;

        client.BaseAddress = new Uri(config.BaseUrl);
        client.DefaultRequestHeaders.Add("x-api-key", config.ApiKey);
        client.Timeout = TimeSpan.FromMinutes(5);
    })
    .AddStandardResilienceHandler();

// ─── Worker principal ────────────────────────────────────────────
builder.Services.AddHostedService<StockSyncWorker>();

// ─── Construir y migrar BD al arrancar ───────────────────────────
var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<SyncDbContext>>();
    await using var db = await factory.CreateDbContextAsync();
    await db.Database.MigrateAsync();
}

await host.RunAsync();