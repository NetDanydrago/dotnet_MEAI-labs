using BasicRag.Models;
using BasicRag.Services;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.SemanticKernel.Connectors.InMemory;
using System.ClientModel;
using System.ComponentModel;

var builder = Host.CreateApplicationBuilder(args);

var endpoint = new Uri(Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT"));

var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY");

ApiKeyCredential credential = new ApiKeyCredential(apiKey);
OpenAI.OpenAIClientOptions openAIOptions = new OpenAI.OpenAIClientOptions { Endpoint = endpoint };

builder.Services.AddChatClient(services =>
   new OpenAI.Chat.ChatClient("gpt-4o", credential, openAIOptions)
   .AsIChatClient()).UseFunctionInvocation();

builder.Services.AddEmbeddingGenerator(services =>
    new OpenAI.Embeddings.EmbeddingClient("text-embedding-3-small", credential, openAIOptions)
        .AsIEmbeddingGenerator());

var host = builder.Build();
var chatClient = host.Services.GetRequiredService<IChatClient>();
var embeddingGenerator = host.Services.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();

Console.WriteLine("[2/4] Cargando documentos desde la carpeta Data...");
var vectorStore = new InMemoryVectorStore();
var dataIngestor = new DataIngestor(vectorStore, embeddingGenerator);
var dataDirectory = new DirectoryInfo(Path.Combine(AppContext.BaseDirectory, "Data"));

await dataIngestor.IngestDataAsync(dataDirectory, "*.txt", "documentos");

Console.WriteLine("[3/4] Preparando la colección de búsqueda...");
var collection = vectorStore.GetCollection<int, DocumentoInfo>("documentos");

string instructions = """
    Eres un asistente que ayuda a buscar un documento.
    Consulta la colección de documentos y, si encuentras resultados, devuelve un listado con el nombre del documento y su contenido.
    Si no hay documentos relacionados con la consulta, responde que no se encontraron resultados.
    """;

var messages = new List<ChatMessage>
{
    new(ChatRole.System, instructions),
};

var chatOptions = new ChatOptions
{
    Tools = [AIFunctionFactory.Create(SearchAsync)],
};

while (true)
{
    Console.WriteLine("Your prompt:");
    var userPrompt = Console.ReadLine();
    messages.Add(new ChatMessage(ChatRole.User, userPrompt));

    Console.WriteLine("AI Response:");
    var response = await chatClient.GetResponseAsync(messages, chatOptions);
    foreach (var message in response.Messages)
        Console.WriteLine($"{message.Role}: {message.Text}");
    messages.AddRange(response.Messages);
    Console.WriteLine();
}




[Description("Busca información usando una frase o palabra clave y devuelve el nombre y contenido de los documentos encontrados")]
async Task<List<string>> SearchAsync(
    [Description("La frase o palabra a buscar")] string searchPhrase)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"[Search] Se invocó la función con: '{searchPhrase}'");
    Console.ResetColor();

    ReadOnlyMemory<float> queryEmbedding = await embeddingGenerator.GenerateVectorAsync(searchPhrase);

    var results = collection.SearchAsync(queryEmbedding, top: 1);
    var formatted = await results
        .Select(r => $"[Fuente: {r.Record.Name}.txt] {r.Record.Description}")
        .ToListAsync();

    return formatted;
}