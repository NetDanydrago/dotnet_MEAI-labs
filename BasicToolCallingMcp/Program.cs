using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ModelContextProtocol.Client;
using System.ClientModel;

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

// TODO Step 2: Crear cliente MCP y obtener la lista de herramientas disponibles
var clientTransport = new HttpClientTransport(new HttpClientTransportOptions()
{
    Endpoint = new Uri("https://learn.microsoft.com/api/mcp")
});

McpClient client = await McpClient.CreateAsync(clientTransport);
IList<McpClientTool> mcpTools = await client.ListToolsAsync();

ChatOptions chatOptions = new ChatOptions()
{
    Tools = mcpTools.ToArray()
};

var chatHistory = new List<ChatMessage>
{
    new ChatMessage(ChatRole.System, """
        Tu flujo de trabajo debe ser el siguiente:

        1. Antes de responder, verifica qué herramientas tienes disponibles en tu entorno.
           - Haz un listado interno de las herramientas y sus funciones principales.
           - No inventes herramientas que no existan.

        2. Evalúa la pregunta del usuario y determina si alguna herramienta puede aportar
           información más confiable o actualizada que tu conocimiento interno.

        3. Si una herramienta es relevante:
           - Llámala y espera su resultado.
           - Usa la salida de la herramienta para confirmar o complementar tu respuesta.

        4. Siempre explica al usuario de forma transparente:
           - Qué herramientas usaste (si aplica).
           - Cómo los resultados de la herramienta influyen en tu respuesta.
           - Si no usaste herramientas, indica que tu respuesta se basa en tu conocimiento interno.
        """)
};

while (true)
{
    Console.WriteLine("Your prompt:");
    var userPrompt = Console.ReadLine();
    chatHistory.Add(new ChatMessage(ChatRole.User, userPrompt));

    Console.WriteLine("AI Response:");
    var response = await chatClient.GetResponseAsync(chatHistory, chatOptions);
    foreach (var message in response.Messages)
    {
        Console.WriteLine($"{message.Role}: {message.Text}");
    }
    chatHistory.AddRange(response.Messages);
    Console.WriteLine();
}