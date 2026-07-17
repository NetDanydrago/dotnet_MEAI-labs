using BasicRag.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace BasicRag.Services;

public class DataIngestor(
    VectorStore vectorStore,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator)
{
    public async Task IngestDataAsync(DirectoryInfo directory,
        string searchPattern, string collectionName = "documentos")
    {
        Console.WriteLine($"Cargando documentos desde: {directory.FullName}");

        var collection =
            vectorStore.GetCollection<int, DocumentoInfo>(collectionName);
        await collection.EnsureCollectionExistsAsync();

        var files = directory.GetFiles(searchPattern);
        int key = 0;

        foreach (var file in files)
        {
            Console.WriteLine($"Procesando: {file.Name}");

            string content = await File.ReadAllTextAsync(file.FullName);

            var documento = new DocumentoInfo
            {
                Key = key++,
                Name = Path.GetFileNameWithoutExtension(file.Name),
                Description = content,
                Vector = await embeddingGenerator.GenerateVectorAsync(content)
            };

            await collection.UpsertAsync(documento);
            Console.WriteLine($"Documento '{documento.Name}' ingresado correctamente.");
        }

        Console.WriteLine($"Total de documentos procesados: {key}");
    }
}