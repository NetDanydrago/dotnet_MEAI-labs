# HOL: IA con .NET — Microsoft.Extensions.AI

> **Duración estimada:** ~90 minutos (5 labs × ~18 min c/u)
>
> **Proyecto:** `DemoIANet.slnx` — los proyectos ya tienen la estructura base creada, solo debes completar el código.

## Requisitos previos

| Requisito | Detalle |
|---|---|
| .NET SDK | 10.0 o superior |
| Azure OpenAI | Endpoint y API Key con modelo `gpt-4o` desplegado |
| Variables de entorno | `AZURE_OPENAI_ENDPOINT` y `AZURE_OPENAI_KEY` configuradas |
| IDE | Visual Studio 2022 / VS Code / Rider |

Verificar variables de entorno antes de comenzar:

```powershell
echo $env:AZURE_OPENAI_ENDPOINT
echo $env:AZURE_OPENAI_KEY
```

---

## Resumen de Labs

| # | Lab | Concepto principal | Proyecto |
|---|---|---|---|
| 1 | BasicChat | Chat conversacional con streaming | `BasicChat/` |
| 2 | BasicChatMultimodal | Multimodal + Structured Output | `BasicChatMultimodal/` |
| 3 | BasicToolCalling | Tool Calling manual | `BasicToolCalling/` |
| 4 | BasicToolCallingMcp | Tool Calling con MCP | `BasicToolCallingMcp/` |
| 5 | BasicRag | RAG con Vector Store en memoria | `BasicRag/` |

---

---

# LAB 1 — BasicChat

## Chat conversacional con streaming

Implementa un chat de consola que mantiene historial de conversación y recibe respuestas del modelo en tiempo real usando streaming.

**Duración estimada:** ~15 minutos

### Conceptos clave

| Concepto | Descripción |
|---|---|
| `IChatClient` | Abstracción central de `Microsoft.Extensions.AI` para interactuar con modelos de chat |
| `AddChatClient()` | Registra `IChatClient` en el contenedor de DI de `IHost` |
| `AsIChatClient()` | Adapta el cliente de OpenAI al contrato `IChatClient` |
| `ChatMessage` | Representa un turno de la conversación (rol + contenido) |
| `ChatRole.System` | Rol que define el comportamiento/personalidad del modelo |
| `GetStreamingResponseAsync()` | Devuelve la respuesta token a token vía `IAsyncEnumerable` |
| Historial de mensajes | Lista de `ChatMessage` acumulada para mantener contexto de conversación |

---

### Paso 1 — Instalar paquetes NuGet

Abre una terminal en la carpeta `BasicChat/` y ejecuta:

```bash
dotnet add package Microsoft.Extensions.Hosting --version 10.0.9
dotnet add package Microsoft.Extensions.AI --version 10.8.0
dotnet add package Microsoft.Extensions.AI.OpenAI --version 10.8.0
```

O agrega directamente en `BasicChat.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="Microsoft.Extensions.Hosting" Version="10.0.9" />
  <PackageReference Include="Microsoft.Extensions.AI" Version="10.8.0" />
  <PackageReference Include="Microsoft.Extensions.AI.OpenAI" Version="10.8.0" />
</ItemGroup>
```

---

### Paso 2 — Configurar el host y registrar IChatClient

Abre `BasicChat/Program.cs` y agrega el siguiente código:

```csharp
// TODO Step 1: Agregar usings y configurar el host con IChatClient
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
```

**Puntos clave:**
- **`Host.CreateApplicationBuilder`** inicializa el sistema de DI, configuración y logging de .NET.
- **`AddChatClient()`** registra `IChatClient` en el contenedor, recibe un factory que retorna la implementación concreta.
- **`AsIChatClient()`** es el puente entre el SDK de OpenAI y la abstracción de `Microsoft.Extensions.AI`.
- Las credenciales se leen de variables de entorno — nunca hardcodeadas.

---

### Paso 3 — Definir el system prompt e historial

Agrega el historial inicial con el mensaje de sistema:

```csharp
// TODO Step 2: Inicializar historial con system prompt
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
```

**Puntos clave:**
- **`ChatRole.System`** instruye al modelo sobre su personalidad y comportamiento — no es visible para el usuario.
- El historial es simplemente una `List<ChatMessage>` que crece en cada turno.
- Los raw string literals (`"""..."""`) permiten system prompts multilinea sin escapes.

---

### Paso 4 — Implementar el loop de chat con streaming

Agrega el bucle principal que lee input del usuario y hace streaming de la respuesta:

```csharp
// TODO Step 3: Loop de chat con streaming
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
```

**Puntos clave:**
- **`GetStreamingResponseAsync()`** devuelve `IAsyncEnumerable<ChatResponseUpdate>` — cada `item.Text` es un fragmento (token) de la respuesta.
- **`await foreach`** consume el stream de forma asíncrona sin bloquear el hilo.
- Al final del stream, acumulamos el texto completo y lo agregamos al historial como mensaje del asistente para mantener el contexto.

---

### Ejecutar y validar

```bash
cd BasicChat
dotnet run
```

**Output esperado:**

```
Your prompt:
Hola
AI Response:
¡Hola! Soy TrailBot, tu guía de senderismo favorito. Me alegra que quieras    ← el modelo se presenta
explorar la naturaleza. Para darte las mejores recomendaciones, necesito
saber un par de cosas:

1. ¿En qué lugar o región quieres hacer la caminata?                           ← hace las 2 preguntas del system prompt
2. ¿Qué nivel de intensidad buscas? (tranquilo, moderado, intenso)

Your prompt:
```

- Las respuestas aparecen **token a token** (streaming), no de golpe.
- El modelo mantiene el contexto entre turnos gracias al historial.

---

### Conclusiones — Lab 1

1. **Registrar IChatClient con DI** — `AddChatClient()` + `AsIChatClient()` abstrae el proveedor concreto.
2. **System prompt con ChatRole.System** — define la personalidad del asistente al inicio del historial.
3. **Streaming con await foreach** — `GetStreamingResponseAsync()` entrega tokens en tiempo real.
4. **Historial acumulado** — agregar cada turno a `List<ChatMessage>` mantiene el contexto de conversación.

<details>
<summary>Código final completo — Program.cs</summary>

```csharp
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
```

</details>

---

---

# LAB 2 — BasicChatMultimodal

## Multimodal + Structured Output: leer un ticket de compra

Envía una imagen de ticket de supermercado al modelo y extrae información estructurada tipada en C# usando `GetResponseAsync<T>()`.

**Duración estimada:** ~20 minutos

> **Preparación:** Necesitas una imagen de un ticket o recibo (JPEG/PNG). Puede ser una foto tomada con tu celular.

### Conceptos clave

| Concepto | Descripción |
|---|---|
| `DataContent` | Permite incluir contenido binario (imagen) en un mensaje al modelo |
| Multimodalidad | Capacidad del modelo de procesar texto e imágenes en el mismo request |
| `GetResponseAsync<T>()` | Solicita al modelo una respuesta en formato JSON mapeado a tipo C# |
| Structured Output | El modelo devuelve JSON que se deserializa automáticamente a la clase `T` |
| Modelos tipados | Clases C# que definen el schema de respuesta esperado |

---

### Paso 1 — Crear los modelos de respuesta

Crea la carpeta `Models/` dentro de `BasicChatMultimodal/` y agrega los siguientes archivos:

**`Models/Barcode.cs`**
```csharp
namespace BasicChatMultimodal.Models;

internal class Barcode
{
    public string Number { get; set; }
    public string BillTo { get; set; }
}
```

**`Models/Product.cs`**
```csharp
namespace BasicChatMultimodal.Models;

internal class Product
{
    public string Name { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
}
```

**`Models/Promotion.cs`**
```csharp
namespace BasicChatMultimodal.Models;

internal class Promotion
{
    public string Name { get; set; }
    public decimal Discount { get; set; }
}
```

**`Models/Ticket.cs`**
```csharp
namespace BasicChatMultimodal.Models;

internal class Ticket
{
    public DateTime Date { get; set; }
    public List<Product> Products { get; set; }
    public decimal Total { get; set; }
    public List<Promotion> Promotions { get; set; }
    public Barcode Barcode { get; set; }
}
```

**Puntos clave:**
- Estas clases definen el **schema de respuesta** — el modelo producirá JSON que coincida con esta estructura.
- Las propiedades coinciden exactamente con las secciones descritas en el system prompt.

---

### Paso 2 — Configurar el host e IChatClient

Abre `BasicChatMultimodal/Program.cs` y agrega la configuración del cliente:

```csharp
// TODO Step 1: Configurar host e IChatClient
using BasicChatMultimodal.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.ClientModel;

var builder = Host.CreateApplicationBuilder(args);
var endpoint = new Uri(Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT"));
var apiKey = Environment.GetEnvironmentVariable("AZURE_OPENAI_KEY");

ApiKeyCredential credential = new ApiKeyCredential(apiKey);
OpenAI.OpenAIClientOptions openAIOptions = new OpenAI.OpenAIClientOptions { Endpoint = endpoint };

builder.Services.AddChatClient(services =>
   new OpenAI.Chat.ChatClient("gpt-4o", credential, openAIOptions).AsIChatClient());

var host = builder.Build();
var chatClient = host.Services.GetRequiredService<IChatClient>();
```

---

### Paso 3 — Definir instrucciones y cargar la imagen

```csharp
// TODO Step 2: Definir system prompt y cargar imagen como DataContent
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

// Actualiza esta ruta con la ruta de tu imagen de ticket
var image = new DataContent(File.ReadAllBytes("C:\\ruta\\a\\tu\\ticket.jpeg"), "image/jpeg");

var messages = new List<ChatMessage>
{
    new(ChatRole.System, instructions),
    new(ChatRole.User, [image])
};
```

**Puntos clave:**
- **`DataContent`** encapsula bytes binarios con su MIME type — `"image/jpeg"` o `"image/png"`.
- El mensaje de usuario contiene **solo la imagen** (sin texto adicional) — el system prompt ya da las instrucciones.
- `new(ChatRole.User, [image])` usa collection initializer para el array de contenidos del mensaje.

> **Actualiza la ruta:** Cambia `"C:\\ruta\\a\\tu\\ticket.jpeg"` por la ruta real de tu imagen.

---

### Paso 4 — Llamar al modelo y deserializar la respuesta

```csharp
// TODO Step 3: Obtener respuesta estructurada tipada
var response = await chatClient.GetResponseAsync<Ticket>(messages);
Ticket ticket = response.Result;
```

**Puntos clave:**
- **`GetResponseAsync<Ticket>()`** le indica al modelo que su respuesta debe ser JSON válido que coincida con la clase `Ticket`.
- **`response.Result`** contiene la instancia de `Ticket` ya deserializada — listo para usar en C#.
- El modelo usa los nombres de propiedades de la clase para generar el JSON correcto.

---

### Paso 5 — Mostrar el resultado formateado

```csharp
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
```

---

### Ejecutar y validar

```bash
cd BasicChatMultimodal
dotnet run
```

**Output esperado:**

```
═══════════════════════════════════
          TICKET DE COMPRA         
═══════════════════════════════════
Fecha: 15/07/2026 00:00                    ← fecha extraída de la imagen
───────────────────────────────────
PRODUCTOS:
  • Leche Entera 1L
    Cantidad: 2 x $18.50 = $37.00          ← productos con cantidades y precios
  • Pan Integral
    Cantidad: 1 x $32.00 = $32.00
───────────────────────────────────
PROMOCIONES:
  • 2x1 en lácteos: -$18.50                ← promociones detectadas si las hay
───────────────────────────────────
TOTAL: $50.50                              ← total del ticket
Código de barras: 7501234567890
```

---

### Conclusiones — Lab 2

1. **DataContent para imágenes** — encapsula bytes con MIME type para enviar al modelo en un mensaje de usuario.
2. **Multimodalidad** — `gpt-4o` puede procesar imagen + texto en el mismo request.
3. **GetResponseAsync\<T\>()** — Structured Output que deserializa automáticamente la respuesta JSON a una clase C#.
4. **Modelos como schema** — las clases C# definen la estructura que el modelo debe producir.

<details>
<summary>Código final completo — Program.cs</summary>

```csharp
using BasicChatMultimodal.Models;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.ClientModel;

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
```

</details>

---

---

# LAB 3 — BasicToolCalling

## Tool Calling manual: convertidor de divisas

Implementa una herramienta (tool) que el modelo puede invocar para convertir monedas, y observa el ciclo completo: schema → tool call → ejecución → respuesta final.

**Duración estimada:** ~20 minutos

### Conceptos clave

| Concepto | Descripción |
|---|---|
| `AIFunctionFactory.Create()` | Crea una `AIFunction` a partir de un lambda o método, extrayendo el schema automáticamente |
| `[Description]` attribute | Documenta parámetros y funciones para que el modelo entienda cuándo y cómo usarlas |
| `AIFunction` | Representa una herramienta que el modelo puede invocar |
| `ChatOptions.Tools` | Lista de herramientas disponibles que se envían al modelo en cada request |
| `UseFunctionInvocation()` | Middleware que ejecuta las tool calls automáticamente en el pipeline de DI |
| `FunctionCallContent` | Contenido en la respuesta del modelo que indica que quiere llamar a una herramienta |
| `JsonSchema` | Schema JSON generado automáticamente desde la firma del método C# |

---

### Paso 1 — Configurar host con UseFunctionInvocation

Abre `BasicToolCalling/Program.cs`:

```csharp
// TODO Step 1: Configurar host e IChatClient con soporte para tool calling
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
```

**Puntos clave:**
- **`.UseFunctionInvocation()`** agrega un middleware al pipeline que intercepta las respuestas del modelo, ejecuta las tool calls solicitadas, y reenvía los resultados automáticamente.

---

### Paso 2 — Crear la herramienta de conversión de divisas

```csharp
// TODO Step 2: Definir AIFunction con AIFunctionFactory.Create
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
```

**Puntos clave:**
- **`AIFunctionFactory.Create()`** inspecciona la firma del lambda con reflection y genera el JSON Schema automáticamente.
- **`[Description]`** en cada parámetro le indica al modelo qué significa cada argumento.
- El `name` y `description` de la función le dicen al modelo **cuándo** debe llamarla.

---

### Paso 3 — Inspeccionar el schema que ve el modelo

```csharp
// TODO Step 3: Mostrar el schema JSON que se envía al modelo
Console.WriteLine("=== tools que el modelo recibe en cada request ===");
foreach (AIFunction f in chatOptions.Tools!.OfType<AIFunction>())
{
    Console.WriteLine($"name       : {f.Name}");
    Console.WriteLine($"description: {f.Description}");
    Console.WriteLine($"schema     : {JsonSerializer.Serialize(f.JsonSchema, new JsonSerializerOptions { WriteIndented = true })}");
}
Console.WriteLine("==================================================\n");
```

**Puntos clave:**
- Este bloque es **solo para observar** — muestra exactamente qué JSON Schema recibe el modelo en el system context.
- El schema incluye los tipos y descripciones de cada parámetro derivados automáticamente del lambda C#.

---

### Paso 4 — Loop de chat con visualización del ciclo tool calling

```csharp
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
```

**Puntos clave:**
- El ciclo completo es: **request → el modelo decide si llama tool → tool call → resultado → respuesta final**.
- **`FunctionCallContent`** en `response.Messages[0].Contents` indica que el modelo quiere invocar una herramienta.
- **`UseFunctionInvocation()`** ya ejecuta las tools automáticamente, pero aquí inspeccionamos el resultado para aprendizaje.
- `call.CallId` es un ID único que correlaciona el tool call con su resultado en la conversación.

---

### Ejecutar y validar

```bash
cd BasicToolCalling
dotnet run
```

**Output al arrancar:**

```
=== tools que el modelo recibe en cada request ===
name       : ConvertCurrency
description: Convierte un monto entre divisas: USD, MXN y EUR.
schema     : {
  "type": "object",
  "properties": {
    "amount": { "type": "number", "description": "Monto a convertir" },
    "from":   { "type": "string", "description": "Moneda de origen, por ejemplo USD" },
    "to":     { "type": "string", "description": "Moneda de destino, por ejemplo MXN" }
  }
}
==================================================
```

**Prueba con:** `¿Cuánto son 100 USD en MXN?`

```
You: ¿Cuánto son 100 USD en MXN?
[tool call]
  name   : ConvertCurrency                          ← el modelo eligió llamar esta tool
  call id: call_abc123
  args   : {"amount":100,"from":"USD","to":"MXN"}   ← argumentos extraídos del lenguaje natural
[tool result] 100 USD = 1725.00 MXN (tasa: 17.25)  ← resultado de nuestra función C#
assistant: 100 dólares estadounidenses equivalen a 1,725.00 pesos mexicanos,
           con una tasa de cambio de 17.25.         ← respuesta final del modelo
```

---

### Conclusiones — Lab 3

1. **AIFunctionFactory.Create()** — genera el JSON Schema de una tool a partir de la firma del método C#.
2. **[Description] attribute** — documenta parámetros para que el modelo sepa cuándo y cómo invocar la herramienta.
3. **Ciclo tool calling** — request → FunctionCallContent → ejecución local → resultado → respuesta final.
4. **UseFunctionInvocation()** — middleware que automatiza la ejecución de tool calls en el pipeline.

<details>
<summary>Código final completo — Program.cs</summary>

```csharp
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

var chatHistory = new List<ChatMessage>();

while (true)
{
    Console.Write("You: ");
    var userPrompt = Console.ReadLine()!;
    chatHistory.Add(new ChatMessage(ChatRole.User, userPrompt));

    ChatResponse response = await chatClient.GetResponseAsync(chatHistory, chatOptions);
    foreach (var msg in response.Messages)
        chatHistory.Add(msg);

    var toolCalls = response.Messages[0].Contents
                                    .OfType<FunctionCallContent>()
                                    .ToList();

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
```

</details>

---

---

# LAB 4 — BasicToolCallingMcp

## Tool Calling con MCP: conectar al servidor de Microsoft Learn

Usa el Model Context Protocol (MCP) para conectar tu chat a herramientas externas publicadas por Microsoft Learn, sin escribir ninguna implementación de tool.

**Duración estimada:** ~15 minutos

> **Requiere conexión a internet** — el cliente MCP se conecta a `https://learn.microsoft.com/api/mcp`

### Conceptos clave

| Concepto | Descripción |
|---|---|
| MCP (Model Context Protocol) | Protocolo estándar para exponer herramientas a modelos de IA de forma interoperable |
| `McpClient` | Cliente que se conecta a un servidor MCP y enumera sus herramientas disponibles |
| `HttpClientTransport` | Transporte HTTP para conectarse a servidores MCP remotos |
| `ListToolsAsync()` | Enumera todas las herramientas disponibles en el servidor MCP |
| `McpClientTool` | Representación de una tool MCP, compatible con `ChatOptions.Tools` |
| Tools externas vs locales | MCP permite usar tools definidas por terceros sin implementarlas localmente |

---

### Paso 1 — Agregar paquete ModelContextProtocol

```bash
dotnet add package ModelContextProtocol --version 1.4.0
```

O en `BasicToolCallingMcp.csproj`:

```xml
<PackageReference Include="ModelContextProtocol" Version="1.4.0" />
```

---

### Paso 2 — Configurar host e IChatClient

Abre `BasicToolCallingMcp/Program.cs`:

```csharp
// TODO Step 1: Configurar host con UseFunctionInvocation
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
```

---

### Paso 3 — Conectar al servidor MCP y cargar las tools

```csharp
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
```

**Puntos clave:**
- **`HttpClientTransport`** establece el transporte HTTP hacia el servidor MCP remoto.
- **`ListToolsAsync()`** descarga el catálogo de herramientas disponibles — el servidor decide qué expone.
- **`McpClientTool`** implementa la misma interfaz que `AIFunction`, por eso es compatible con `ChatOptions.Tools` directamente.
- No escribimos ninguna implementación de tool — el servidor MCP las ejecuta remotamente.

---

### Paso 4 — Definir system prompt y loop de chat

```csharp
// TODO Step 3: Configurar historial con system prompt y loop de chat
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
```

**Puntos clave:**
- El system prompt instruye al modelo a ser **transparente** sobre si usó herramientas MCP o su conocimiento interno.
- `chatHistory.AddRange(response.Messages)` agrega todos los mensajes de la respuesta (incluyendo los tool call intermedios) al historial.

---

### Ejecutar y validar

```bash
cd BasicToolCallingMcp
dotnet run
```

**Prueba con:** `¿Qué es Microsoft.Extensions.AI?`

```
Your prompt:
¿Qué es Microsoft.Extensions.AI?
AI Response:
assistant: Usé la herramienta de búsqueda de documentación de Microsoft Learn para
           obtener información actualizada sobre este tema.

           Microsoft.Extensions.AI es una librería de .NET que proporciona              ← información obtenida del servidor MCP
           abstracciones unificadas para trabajar con modelos de IA generativa...
```

**Prueba con:** `¿Cuánto es 2 + 2?` (sin usar tools)

```
Your prompt:
¿Cuánto es 2 + 2?
AI Response:
assistant: No usé ninguna herramienta para responder esta pregunta, ya que se          ← transparencia sobre el origen
           basa en mi conocimiento interno. 2 + 2 = 4.
```

---

### Conclusiones — Lab 4

1. **MCP como estándar** — permite consumir tools de terceros sin implementarlas, solo conectando al servidor.
2. **McpClient + ListToolsAsync()** — descarga el catálogo de tools disponibles en el servidor remoto.
3. **McpClientTool es compatible con ChatOptions.Tools** — mismo contrato que `AIFunction`, sin cambios en el pipeline.
4. **Tools externas vs locales** — MCP escala el tool calling a ecosistemas de herramientas mantenidas por terceros.

<details>
<summary>Código final completo — Program.cs</summary>

```csharp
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
```

</details>

---

---

# LAB 5 — BasicRag

## RAG: Retrieval Augmented Generation con Vector Store en memoria

Implementa el pipeline RAG completo: ingesta documentos `.txt`, genera embeddings, los almacena en un vector store en memoria, y usa búsqueda semántica como tool para responder preguntas basadas en los documentos.

**Duración estimada:** ~20 minutos

### Conceptos clave

| Concepto | Descripción |
|---|---|
| RAG (Retrieval Augmented Generation) | Patrón que enriquece la respuesta del modelo con documentos relevantes recuperados |
| `IEmbeddingGenerator` | Abstracción de `Microsoft.Extensions.AI` para generar vectores de embeddings |
| `AddEmbeddingGenerator()` | Registra el generador de embeddings en el contenedor de DI |
| `InMemoryVectorStore` | Implementación de vector store en memoria (Semantic Kernel) |
| `[VectorStoreKey/Data/Vector]` | Atributos que marcan campos de la entidad para el vector store |
| `GenerateVectorAsync()` | Convierte texto en un vector numérico de alta dimensión |
| `SearchAsync()` | Búsqueda por similitud coseno en el vector store |
| Pipeline RAG | Ingest → Embed → Store → Query → Retrieve → Generate |

---

### Paso 1 — Agregar paquete y configurar datos

Agrega el paquete NuGet:

```bash
dotnet add package Microsoft.SemanticKernel.Connectors.InMemory --version 1.74.0-preview
```

Crea la carpeta `Data/` en el proyecto y agrega archivos `.txt` con contenido sobre distintos temas. Ejemplo de estructura:

```
BasicRag/
  Data/
    IA.txt              ← texto sobre Inteligencia Artificial
    Ciberseguridad.txt  ← texto sobre Ciberseguridad
    Arquitectura.txt    ← texto sobre Arquitectura de software
    Cocina.txt          ← texto sobre Cocina
```

Agrega en `BasicRag.csproj` para que los archivos se copien al output:

```xml
<ItemGroup>
  <Content Include="Data\*.txt">
    <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
  </Content>
</ItemGroup>
```

---

### Paso 2 — Crear el modelo DocumentoInfo

Crea `Models/DocumentoInfo.cs`:

```csharp
// TODO Step 1: Modelo que representa un documento en el vector store
using Microsoft.Extensions.VectorData;

namespace BasicRag.Models;

internal class DocumentoInfo
{
    [VectorStoreKey]
    public int Key { get; set; }

    [VectorStoreData]
    public string Name { get; set; } = string.Empty;

    [VectorStoreData]
    public string Description { get; set; } = string.Empty;

    [VectorStoreVector(
        Dimensions: 1536,
        DistanceFunction = DistanceFunction.CosineSimilarity)]
    public ReadOnlyMemory<float> Vector { get; set; }
}
```

**Puntos clave:**
- **`[VectorStoreKey]`** — identifica el campo clave único del registro.
- **`[VectorStoreData]`** — campos de datos escalares almacenados junto al vector.
- **`[VectorStoreVector]`** — el campo que contiene el embedding; `Dimensions: 1536` coincide con `text-embedding-3-small`.
- **`DistanceFunction.CosineSimilarity`** — mide similitud semántica entre vectores (valor entre -1 y 1).

---

### Paso 3 — Crear el servicio DataIngestor

Crea `Services/DataIngestor.cs`:

```csharp
// TODO Step 2: Servicio que lee archivos TXT, genera embeddings y los almacena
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

        var collection = vectorStore.GetCollection<int, DocumentoInfo>(collectionName);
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
```

**Puntos clave:**
- **`GenerateVectorAsync(content)`** llama al modelo `text-embedding-3-small` y devuelve el vector de 1536 dimensiones.
- **`UpsertAsync()`** inserta o actualiza el documento con su vector en el store.
- El constructor usa **primary constructor** de C# 12 para recibir las dependencias.

---

### Paso 4 — Configurar el host con ChatClient y EmbeddingGenerator

Abre `BasicRag/Program.cs`:

```csharp
// TODO Step 3: Configurar host con IChatClient e IEmbeddingGenerator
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
```

**Puntos clave:**
- **`AddEmbeddingGenerator()`** registra el generador de embeddings — mismo patrón que `AddChatClient()`.
- Se usan **dos modelos diferentes**: `gpt-4o` para chat y `text-embedding-3-small` para embeddings.
- Ambos comparten el mismo endpoint y credenciales de Azure OpenAI.

---

### Paso 5 — Ingestar documentos y preparar el vector store

```csharp
// TODO Step 4: Inicializar vector store e ingestar documentos
Console.WriteLine("[2/4] Cargando documentos desde la carpeta Data...");
var vectorStore = new InMemoryVectorStore();
var dataIngestor = new DataIngestor(vectorStore, embeddingGenerator);
var dataDirectory = new DirectoryInfo(Path.Combine(AppContext.BaseDirectory, "Data"));

await dataIngestor.IngestDataAsync(dataDirectory, "*.txt", "documentos");

Console.WriteLine("[3/4] Preparando la colección de búsqueda...");
var collection = vectorStore.GetCollection<int, DocumentoInfo>("documentos");
```

**Puntos clave:**
- **`InMemoryVectorStore`** almacena todo en RAM — ideal para demos y desarrollo, sin base de datos externa.
- `AppContext.BaseDirectory` apunta al directorio de output del build donde los `.txt` fueron copiados.
- La colección `"documentos"` es el namespace donde se almacenan y buscan los vectores.

---

### Paso 6 — Implementar la función de búsqueda semántica y el loop de chat

```csharp
// TODO Step 5: Definir búsqueda semántica como tool y loop de chat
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
```

**Puntos clave:**
- **`SearchAsync`** es la tool RAG — convierte la query en embedding y busca el documento más similar.
- **`GenerateVectorAsync(searchPhrase)`** embede la pregunta del usuario al mismo espacio vectorial que los documentos.
- **`collection.SearchAsync(queryEmbedding, top: 1)`** devuelve el documento más cercano por similitud coseno.
- El modelo decide cuándo llamar `SearchAsync` — si la pregunta no está en los documentos, puede responder desde su conocimiento.

---

### Ejecutar y validar

```bash
cd BasicRag
dotnet run
```

**Output durante la ingesta:**

```
[2/4] Cargando documentos desde la carpeta Data...
Cargando documentos desde: C:\...\bin\Debug\net10.0\Data
Procesando: Arquitectura.txt
Documento 'Arquitectura' ingresado correctamente.
Procesando: Ciberseguridad.txt
Documento 'Ciberseguridad' ingresado correctamente.
Procesando: Cocina.txt
Documento 'Cocina' ingresado correctamente.
Procesando: IA.txt
Documento 'IA' ingresado correctamente.
Total de documentos procesados: 4
[3/4] Preparando la colección de búsqueda...
```

**Prueba con:** `¿Qué es la ciberseguridad?`

```
Your prompt:
¿Qué es la ciberseguridad?
[Search] Se invocó la función con: '¿Qué es la ciberseguridad?'   ← en amarillo, la tool fue invocada
AI Response:
assistant: Según el documento encontrado [Fuente: Ciberseguridad.txt]:           ← modelo cita la fuente
           La ciberseguridad es el conjunto de prácticas, tecnologías y políticas
           destinadas a proteger sistemas, redes y datos frente a amenazas digitales...
```

**Prueba con tema fuera de los documentos:** `¿Cuál es la capital de Francia?`

```
Your prompt:
¿Cuál es la capital de Francia?
AI Response:
assistant: No se encontraron resultados en los documentos disponibles para esta   ← el modelo usa los docs primero
           consulta. Basándome en mi conocimiento interno: la capital de Francia
           es París.
```

---

### Conclusiones — Lab 5

1. **Pipeline RAG completo** — Ingest → Embed → Store → Query → Retrieve → Generate, todo con abstracciones de .NET.
2. **IEmbeddingGenerator + AddEmbeddingGenerator()** — mismo patrón DI que IChatClient, pero para embeddings.
3. **VectorStore attributes** — `[VectorStoreKey]`, `[VectorStoreData]`, `[VectorStoreVector]` mapean la clase al store.
4. **Búsqueda semántica como tool** — el modelo decide cuándo buscar en los documentos vs responder desde su conocimiento.
5. **InMemoryVectorStore** — vector store sin infraestructura externa, ideal para demos y desarrollo.

<details>
<summary>Código final completo — Program.cs</summary>

```csharp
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
```

</details>

---

## Resumen final

| Lab | Qué aprendiste |
|---|---|
| 1 BasicChat | `IChatClient`, DI, streaming con `await foreach`, historial de mensajes |
| 2 BasicChatMultimodal | `DataContent` para imágenes, `GetResponseAsync<T>()`, Structured Output |
| 3 BasicToolCalling | `AIFunctionFactory.Create`, `[Description]`, ciclo completo tool calling |
| 4 BasicToolCallingMcp | MCP protocol, `McpClient`, tools externas sin implementación local |
| 5 BasicRag | Pipeline RAG, `IEmbeddingGenerator`, `InMemoryVectorStore`, búsqueda semántica |

---

> Todos los proyectos usan **`Microsoft.Extensions.AI`** como capa de abstracción — el proveedor (Azure OpenAI, OpenAI, Ollama u otros) se puede cambiar sin modificar la lógica de la aplicación.
