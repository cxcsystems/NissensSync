using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NissensSync.Worker.Data;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration(config =>
    {
        config.AddJsonFile("appsettings.json", optional: false);
    })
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

// 1. Leer PartNumbers de SyncedItems
await using var db = await dbFactory.CreateDbContextAsync();
var partNumbers = await db.SyncedItems.Select(x => x.PartNumber).ToListAsync();
Console.WriteLine($"Artículos encontrados en BD local: {partNumbers.Count}");

// 2. Borrar cada artículo en RecambioFácil
var errores = 0;
for (var i = 0; i < partNumbers.Count; i++)
{
    var codigo = partNumbers[i];
    var response = await http.DeleteAsync($"IAM/{codigo}?idcliente={idCliente}");
    if (!response.IsSuccessStatusCode)
    {
        Console.WriteLine($"  ERROR borrando {codigo}: {(int)response.StatusCode}");
        errores++;
    }

    if ((i + 1) % 50 == 0)
        Console.WriteLine($"  Progreso: {i + 1}/{partNumbers.Count}");
}

Console.WriteLine($"Borrado en RecambioFácil completado. Errores: {errores}");

// 3. Vaciar SyncedItems local
await db.SyncedItems.ExecuteDeleteAsync();
Console.WriteLine("Tabla SyncedItems vaciada.");

Console.WriteLine("=== Cleanup completado ===");