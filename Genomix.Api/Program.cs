using System.Text.Json.Serialization;
using Genomix.Core.Entities;
using Genomix.Api.Endpoints;
using Genomix.Infrastructure;
using Genomix.Api.Seeding;
using Genomix.Api.Services;
using Genomix.Api.Workers;
using Microsoft.EntityFrameworkCore;

// {white}
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>


    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var dbPath = Path.Combine(builder.Environment.ContentRootPath, "genomix.db");
builder.Services.AddDbContext<GenomixDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Genomix") ?? "Data Source=genomix.db",
        sqlite => sqlite.MigrationsAssembly("Genomix.Infrastructure")
    )
);

// configure the default Kestrel server to accept large data
// sizes, up to 50 GB?
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 53_687_091_200; 
});

builder.Services.AddSingleton<IJobRunner, DockerJobRunner>();
builder.Services.AddScoped<IFileSaveService, FileSaveService>();
builder.Services.AddScoped<IPipelineRunService, PipelineRunService>();
builder.Services.AddScoped<JobCreationService>();
builder.Services.AddSingleton<IStorageService, LocalStorageService>();
builder.Services.AddHostedService<JobWorker>();
builder.Services.AddHostedService<PipelineRunWorker>();
builder.Services.AddSingleton<ToolInstallQueue>();
builder.Services.AddHostedService<ToolInstallWorker>();


builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
    policy.WithOrigins("http://localhost:5173")
          .AllowAnyHeader()
          .AllowAnyMethod()));

var app = builder.Build();


// Database deletion flag triggered by the utility script {y}
var resetDevelopmentDatabase = args.Contains("--reset-dev-database", StringComparer.Ordinal);

// --reset-dev-data fails in actual deployment environment
if (resetDevelopmentDatabase && !app.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "The database reset command is only available in the Development environment."
    );
}

if (resetDevelopmentDatabase)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();
    var dataSource = db.Database.GetDbConnection().DataSource;
    var databasePath = dataSource == ":memory:" || Path.IsPathRooted(dataSource)
        ? dataSource
        : Path.GetFullPath(dataSource);

    Console.WriteLine($"Database to reset: {databasePath}");
    Console.Write("Type RESET to delete this database: ");
    if (Console.ReadLine() != "RESET")
    {
        Console.WriteLine("Database reset cancelled.");
        return;
    }

    await db.Database.EnsureDeletedAsync();
}


// automatically migrate the database
await app.Services.MigrateDatabaseAsync();

// map the API endpoints
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();   // only outside development, so it can't break the browser's CORS check
}


app.UseCors("frontend");         // was missing

// seed sample user/tool data
if (app.Environment.IsDevelopment())
{
    CancellationToken cancellationToken = default;
    await UserToolSeeder.SeedAsync(app.Services, cancellationToken);
}

if (resetDevelopmentDatabase)
{
    Console.WriteLine("Database recreated and development user/tool seeded.");
    return;
}

app.UseHttpsRedirection();
app.MapResourceEndpoints();


app.Run();