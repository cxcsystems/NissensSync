using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NissensSync.Worker.Data;
using NissensSync.Worker.Services;
using Serilog;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration(config =>
    {
        config.AddJsonFile("appsettings.json", optional: false);
    })
    .UseSerilog((context, services, loggerConfig) =>
        loggerConfig.ReadFrom.Configuration(context.Configuration))
    .ConfigureServices((context, services) =>
    {
        services.AddDbContextFactory<SyncDbContext>(options =>
            options.UseSqlite(context.Configuration.GetConnectionString("SyncDb")));

        services.AddHttpClient("RecambioFacil", client =>
        {
            client.BaseAddress = new Uri(context.Configuration["RecambioFacil:BaseUrl"]!);
            client.DefaultRequestHeaders.Add("x-api-key", context.Configuration["RecambioFacil:ApiKey"]);
        });
    })
    .Build();

var config = host.Services.GetRequiredService<IConfiguration>();
var dbFactory = host.Services.GetRequiredService<IDbContextFactory<SyncDbContext>>();
var httpFactory = host.Services.GetRequiredService<IHttpClientFactory>();
var logger = host.Services.GetRequiredService<ILogger<Program>>();

const int idCliente = 133787;
var http = httpFactory.CreateClient("RecambioFacil");

Console.WriteLine("=== NissensSync Cleanup ===");
Console.WriteLine("Este proceso borrará TODOS los artículos de RecambioFácil y vaciará la base de datos local.");
Console.Write("¿Continuar? (s/n): ");
var confirm = Console.ReadLine();
if (confirm?.ToLower() != "s")
{
    Console.WriteLine("Operación cancelada.");
    return;
}

logger.LogInformation("====== INICIO CLEANUP ======");

// 1. Leer PartNumbers de SyncedItems
await using var db = await dbFactory.CreateDbContextAsync();
var partNumbers = await db.SyncedItems.Select(x => x.PartNumber).ToListAsync();
logger.LogInformation("Artículos encontrados en BD local: {Count}", partNumbers.Count);
Console.WriteLine($"Artículos encontrados en BD local: {partNumbers.Count}");

// 2. Borrar cada artículo en RecambioFácil
var errores = 0;
for (var i = 0; i < partNumbers.Count; i++)
{
    var codigo = partNumbers[i];
    var response = await http.DeleteAsync($"IAM/{codigo}?idcliente={idCliente}");
    if (!response.IsSuccessStatusCode)
    {
        var body = await response.Content.ReadAsStringAsync();
        logger.LogWarning("ERROR borrando {Codigo}: HTTP {Code} — {Body}",
            codigo, (int)response.StatusCode, body);
        Console.WriteLine($"  ERROR borrando {codigo}: {(int)response.StatusCode}");
        errores++;
    }

    if ((i + 1) % 50 == 0)
    {
        logger.LogInformation("Progreso: {Done}/{Total}", i + 1, partNumbers.Count);
        Console.WriteLine($"  Progreso: {i + 1}/{partNumbers.Count}");
    }
}

logger.LogInformation("Borrado en RecambioFácil completado. Errores: {Errores}", errores);
Console.WriteLine($"Borrado en RecambioFácil completado. Errores: {errores}");

// 3. Vaciar SyncedItems local
await db.SyncedItems.ExecuteDeleteAsync();
logger.LogInformation("Tabla SyncedItems vaciada.");
Console.WriteLine("Tabla SyncedItems vaciada.");

logger.LogInformation("====== FIN CLEANUP ======");
Console.WriteLine("=== Cleanup completado ===");

Log.CloseAndFlush();