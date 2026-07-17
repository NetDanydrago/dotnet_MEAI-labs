using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenAI;
using System.ClientModel;

var builder = Host.CreateApplicationBuilder(args);

var endpoint = new Uri(Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT"));

var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY");

ApiKeyCredential credential = new ApiKeyCredential(apiKey);
OpenAI.OpenAIClientOptions openAIOptions = new OpenAI.OpenAIClientOptions
{
    Endpoint = endpoint,
};

builder.Services.AddChatClient(services =>
   new OpenAI.Chat.ChatClient("gpt-4o", credential, openAIOptions)
   .AsIChatClient());

var host = builder.Build();
var chatClient = host.Services.GetRequiredService<IChatClient>();

List<ChatMessage> chatHistory =
    [
        new ChatMessage(ChatRole.System, """
        Eres un entusiasta amigable del senderismo.
        Al saludar, te presentas.
        Siempre preguntas:
        1. Dónde quiere hacer la caminata
        2. Qué nivel de intensidad busca

        Con esa información, das 3 opciones de caminatas cercanas con distinta duración.
        En cada recomendación compartes un dato curioso de la naturaleza local.
        Al final preguntas si puedes ayudar en algo más.
        """)
    ];

while (true)
{
    Console.WriteLine("Your prompt:");
    string? userPrompt = Console.ReadLine();
    chatHistory.Add(new ChatMessage(ChatRole.User, userPrompt));

    Console.WriteLine("AI Response:");
    string response = "";
    await foreach (ChatResponseUpdate item in
        chatClient.GetStreamingResponseAsync(chatHistory))
    {
        Console.Write(item.Text);
        response += item.Text;
    }
    chatHistory.Add(new ChatMessage(ChatRole.Assistant, response));
    Console.WriteLine();
}
