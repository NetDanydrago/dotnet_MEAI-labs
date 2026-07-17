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
   new OpenAI.Chat.ChatClient("gpt-4o", credential, openAIOptions)
   .AsIChatClient()).UseFunctionInvocation();

var host = builder.Build();
var chatClient = host.Services.GetRequiredService<IChatClient>();

AIFunction convertCurrency = AIFunctionFactory.Create(
    ([Description("Monto a convertir")] decimal amount,
     [Description("Moneda de origen, por ejemplo USD")] string from,
     [Description("Moneda de destino, por ejemplo MXN")] string to) =>
    {
        var rates = new Dictionary<string, decimal>
        {
            ["USD_MXN"] = 17.25m,
            ["MXN_USD"] = 0.058m,
            ["USD_EUR"] = 0.92m,
            ["EUR_USD"] = 1.09m,
            ["EUR_MXN"] = 18.75m,
            ["MXN_EUR"] = 0.053m,
        };
        var key = $"{from.ToUpper()}_{to.ToUpper()}";
        return rates.TryGetValue(key, out var rate)
            ? $"{amount} {from.ToUpper()} = {amount * rate:F2} {to.ToUpper()} (tasa: {rate})"
            : $"Sin tasa registrada para {from} → {to}.";
    },
    name: "ConvertCurrency",
    description: "Convierte un monto entre divisas: USD, MXN y EUR.");

var chatOptions = new ChatOptions { Tools = [convertCurrency] };

Console.WriteLine("=== tools que el modelo recibe en cada request ===");
foreach (AIFunction f in chatOptions.Tools!.OfType<AIFunction>())
{
    Console.WriteLine($"name       : {f.Name}");
    Console.WriteLine($"description: {f.Description}");
    Console.WriteLine($"schema     : {JsonSerializer.Serialize(f.JsonSchema, new JsonSerializerOptions { WriteIndented = true })}");
}
Console.WriteLine("==================================================\n");

// TODO Step 4: Loop de chat con visualización explícita del ciclo tool call
var chatHistory = new List<ChatMessage>();

while (true)
{
    Console.Write("You: ");
    var userPrompt = Console.ReadLine()!;
    chatHistory.Add(new ChatMessage(ChatRole.User, userPrompt));

    // PASO 1 — enviar al modelo (junto con el schema de las tools)
    ChatResponse response = await chatClient.GetResponseAsync(chatHistory, chatOptions);

    foreach (var msg in response.Messages)
        chatHistory.Add(msg);

    // PASO 2 — revisar si el modelo pidió herramientas
    var toolCalls = response.Messages[0].Contents
                                    .OfType<FunctionCallContent>()
                                    .ToList();

    // PASO 3 — mostrar detalles de cada tool call ejecutado
    foreach (FunctionCallContent call in toolCalls)
    {
        Console.WriteLine($"[tool call]");
        Console.WriteLine($"  name   : {call.Name}");
        Console.WriteLine($"  call id: {call.CallId}");
        Console.WriteLine($"  args   : {JsonSerializer.Serialize(call.Arguments)}");

        AIFunction? tool = chatOptions.Tools!
                                        .OfType<AIFunction>()
                                        .FirstOrDefault(f => f.Name == call.Name);
        object? result = await tool!.InvokeAsync(new AIFunctionArguments(call.Arguments));
        Console.WriteLine($"[tool result] {result}");
    }

    foreach (var message in response.Messages)
        Console.WriteLine($"{message.Role}: {message.Text}");
}