using Biblioteca.Api;
using Biblioteca.Data;
using Biblioteca.Models;
using Biblioteca.Rag;
using Biblioteca.Services;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.ML;
using OllamaSharp;
var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("LibraryContext") ?? throw new InvalidOperationException("Connection string 'LibraryContext' not found.");

builder.Services.AddDbContext<LibraryContext>(options => options.UseSqlServer(connectionString));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddValidation();
builder.Services.AddOpenApi();
builder.Services.AddScoped<RecommendationService>();
builder.Services.AddScoped<RecommenderTrainer>();
builder.Services.AddPredictionEnginePool<BookRating, BookRatingPrediction>()
    .FromFile(RecommendationService.ModelName,
        Path.Combine(builder.Environment.ContentRootPath, "MLModels", "BookRecommender.zip"), watchForChanges: true);
builder.Services.AddPredictionEnginePool<BookText, GenrePrediction>()
    .FromFile("GenreClassifier",
        Path.Combine(builder.Environment.ContentRootPath, "MLModels", "GenreClassifier.zip"), watchForChanges: false);
IChatClient chat = new OllamaApiClient(
    new Uri("http://localhost:11434"),
    "llama3.2");

builder.Services.AddChatClient(chat);
builder.Services.AddGrpc();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();
builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(
    _ => new OllamaApiClient(new Uri("http://localhost:11434"),
        builder.Configuration["Rag:EmbeddingModel"] ?? "embeddinggemma"));
builder.Services.AddSingleton<DocumentIndex>();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    db.Database.Migrate();
    LibrarySeed.Seed(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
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

app.MapGrpcService<RecommenderGrpcService>();
app.MapMcp("/mcp");

app.MapLibraryApi();
app.MapGet("/api/v2/readers/{id:int}/recommendations",
    async (int id, int? top, int? rule, RecommendationService service, CancellationToken ct) =>
    {
        if (id < 1 || rule is < 1 or > 3)
            return Results.BadRequest("Folosește un ID pozitiv și o regulă între 1 și 3.");
        var fallback = (FallbackRule)(rule ?? (int)FallbackRule.HighestAverageWithMinimum);
        return Results.Ok(await service.RecommendAsync(id, top ?? 5, fallback, ct));
    }).WithTags("Recomandări");
app.MapPost("/api/v2/books/{id:int}/pitch",
    async (int id, LibraryContext db, IChatClient ai) =>
    {
        var b = await db.Book
            .Include(x => x.Author)
            .Include(x => x.Genre)
            .FirstOrDefaultAsync(x => x.ID == id);

        if (b is null)
            return Results.NotFound();

        List<ChatMessage> messages =
        [
            new(ChatRole.System,
            "Ești bibliotecar. Răspunde în română, în cel mult 2 propoziții."),

        new(ChatRole.User,
            $"Recomandă „{b.Title}” de {b.Author?.FullName} " +
            $"({b.Genre?.Name}). Descriere: {b.Description}")
        ];

        ChatResponse r = await ai.GetResponseAsync(messages);

        return Results.Ok(new { b.Title, Pitch = r.Text });
    });

app.MapGet("/api/v2/ask", async (string q, IChatClient ai) =>
    (await ai.GetResponseAsync(q)).Text);
app.MapControllers();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LibraryContext>();
    var index = app.Services.GetRequiredService<DocumentIndex>();
    await index.BuildAsync(db, Path.Combine(app.Environment.ContentRootPath, "Docs", "regulament.md"),
        app.Lifetime.ApplicationStopping);
}

app.Run();
