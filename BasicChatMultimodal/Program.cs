using BasicChatMultimodal.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.ClientModel;
using System.ComponentModel;
using System.Text.Json;

var builder = Host.CreateApplicationBuilder(args);

var endpoint = new Uri(Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT"));

var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY");

ApiKeyCredential credential = new ApiKeyCredential(apiKey);
OpenAI.OpenAIClientOptions openAIOptions = new OpenAI.OpenAIClientOptions { Endpoint = endpoint };

builder.Services.AddChatClient(services =>
   new OpenAI.Chat.ChatClient("gpt-4o", credential, openAIOptions).AsIChatClient());

var host = builder.Build();
var chatClient = host.Services.GetRequiredService<IChatClient>();

string instructions = """
    Eres un modelo encargado de leer tickets de compra y extraer información estructurada.
    El ticket siempre tiene las siguientes secciones:
    1. **Fecha de emisión** → Devuelve la fecha en formato YYYY-MM-DD.
    2. **Productos** → Para cada producto devuelve:
       - Nombre del producto
       - Cantidad
       - Precio unitario
       - Precio total
    3. **Desglose** → Devuelve únicamente el total del ticket.
    4. **Promociones** → Para cada promoción devuelve:
       - Nombre de la promoción
       - Monto descontado
    5. **Código de barras** → Devuelve el número debajo del código de barras y el sitio
    """;

var image = new DataContent(File.ReadAllBytes("C:\\ruta\\a\\tu\\ticket.jpeg"), "image/jpeg");

var messages = new List<ChatMessage>
{
    new(ChatRole.System, instructions),
    new(ChatRole.User, [image])
};

var response = await chatClient.GetResponseAsync<Ticket>(messages);
Ticket ticket = response.Result;

// TODO Step 4: Mostrar ticket formateado en consola
Console.WriteLine("═══════════════════════════════════");
Console.WriteLine("          TICKET DE COMPRA         ");
Console.WriteLine("═══════════════════════════════════");
Console.WriteLine($"Fecha: {ticket.Date:dd/MM/yyyy HH:mm}");
Console.WriteLine("───────────────────────────────────");

Console.WriteLine("PRODUCTOS:");
if (ticket.Products != null && ticket.Products.Any())
{
    foreach (var product in ticket.Products)
    {
        Console.WriteLine($"  • {product.Name}");
        Console.WriteLine($"    Cantidad: {product.Quantity} x ${product.UnitPrice:F2} = ${product.Quantity * product.UnitPrice:F2}");
    }
}
Console.WriteLine("───────────────────────────────────");

if (ticket.Promotions != null && ticket.Promotions.Any())
{
    Console.WriteLine("PROMOCIONES:");
    foreach (var promo in ticket.Promotions)
        Console.WriteLine($"  • {promo.Name}: -${promo.Discount:F2}");
    Console.WriteLine("───────────────────────────────────");
}

Console.WriteLine($"TOTAL: ${ticket.Total:F2}");

if (ticket.Barcode != null)
    Console.WriteLine($"Código de barras: {ticket.Barcode.Number}");

