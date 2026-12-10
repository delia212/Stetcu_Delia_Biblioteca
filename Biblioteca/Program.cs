
using Biblioteca.Data;
using Biblioteca.Api;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Microsoft.Extensions.AI;
using OllamaSharp;
using Microsoft.Extensions.ML;
using Biblioteca.Models;
using Biblioteca.Services;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("LibraryContext") ?? throw new InvalidOperationException("Connection string 'LibraryContext' not found.");

builder.Services.AddDbContext<LibraryContext>(options => options.UseSqlServer(connectionString));

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddScoped<RecommenderTrainer>();

builder.Services.AddValidation();

builder.Services.AddOpenApi();

IChatClient chat = new OllamaApiClient(
    new Uri("http://localhost:11434"), "llama3.2");

builder.Services.AddChatClient(chat);

builder.Services
    .AddPredictionEnginePool<BookRating, BookRatingPrediction>()
    .FromFile(modelName: "BookRecommender",
        filePath: "MLModels/BookRecommender.zip",
        watchForChanges: true);

builder.Services
    .AddPredictionEnginePool<BookText, GenrePrediction>()
    .FromFile(modelName: "GenreClassifier",
        filePath: "MLModels/GenreClassifier.zip",
        watchForChanges: true);

builder.Services.AddGrpc();
builder.Services.AddScoped<RecommendationService>();

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

// Intalnirea 8 - Configurare RAG
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(
    new OllamaApiClient(new Uri("http://localhost:11434"), "embeddinggemma"));

builder.Services.AddSingleton<DocumentIndex>();

var app = builder.Build();

app.MapMcp("/mcp");

app.MapGrpcService<RecommenderGrpcService>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapLibraryApi();

app.MapGet("/api/v2/readers/{id:int}/recommendations",
    async (int id, int? top, RecommendationService service) =>
    {
        var recs = await service.RecommendAsync(
            id, Math.Clamp(top ?? 5, 1, 20));

        return TypedResults.Ok(recs);
    })
.WithTags("Recomandări");

app.MapPost("/api/v2/books/{id:int}/pitch", async (int id, LibraryContext db, IChatClient ai) =>
{
    var b = await db.Book.Include(x => x.Author).Include(x => x.Genre)
                   .FirstOrDefaultAsync(x => x.ID == id);

    if (b is null) return Results.NotFound();

    List<ChatMessage> messages =
    [
        new(ChatRole.System, "Ești bibliotecar. Răspunde în română, în cel mult 2 propoziții."),
        new(ChatRole.User, $"Recomandă „{b.Title}” de {b.Author?.FullName} " +
         $"({b.Genre?.Name}). Descriere: {b.Description}")
    ];

    ChatResponse r = await ai.GetResponseAsync(messages);

    return Results.Ok(new { b.Title, Pitch = r.Text });
});

app.MapGet("/api/v2/ask", async (string q, IChatClient ai) =>
    (await ai.GetResponseAsync(q)).Text);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    db.Database.Migrate();
    LibrarySeed.Seed(db);
}

// Baza de date separata pentru proiect 
var experimentConnectionString = builder.Configuration
    .GetConnectionString("ExperimentContext")
    ?? throw new InvalidOperationException(
        "ExperimentContext not found.");

var experimentOptions = new DbContextOptionsBuilder<LibraryContext>()
    .UseSqlServer(experimentConnectionString)
    .Options;

using (var experimentDb = new LibraryContext(experimentOptions))
{
    await experimentDb.Database.MigrateAsync();

    var csvPath = Path.Combine(
        app.Environment.ContentRootPath,
        "ProjectData",
        "carti_10000.csv");

    await ProjectDataImporter.ImportAsync(experimentDb, csvPath);

    Console.WriteLine(
        $"Total carti in baza experimentala: " +
        $"{await experimentDb.Book.CountAsync()}");
}

await EfCoreExperiment.RunAsync(experimentConnectionString);


// Intalnirea 8 - Construirea indexului RAG la pornire
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    var index = app.Services.GetRequiredService<DocumentIndex>();

    await index.BuildAsync(db, Path.Combine(
        app.Environment.ContentRootPath, "Docs", "regulament.md"));
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "start",
    pattern: "start",
    defaults: new { controller = "Home", action = "Index" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllers();

app.Run();
