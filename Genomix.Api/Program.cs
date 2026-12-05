using System.Text.Json.Serialization;
using Genomix.Core.Entities;
using Genomix.Api.Endpoints;
using Genomix.Infrastructure;
using Genomix.Api.Seeding;
using Genomix.Api.Workers;
using Microsoft.EntityFrameworkCore;

// {white}
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter())
);

builder.Services.AddDbContext<GenomixDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Genomix") ?? "Data Source=genomix.db",
        sqlite => sqlite.MigrationsAssembly("Genomix.Infrastructure")
    )
);
builder.Services.AddSingleton<IJobRunner, DockerJobRunner>();
builder.Services.AddHostedService<JobWorker>();


var app = builder.Build();
await app.Services.MigrateDatabaseAsync();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

/*
uncomment this and restart backend to seed dummy tool/user:
*/

if (app.Environment.IsDevelopment())
{
    CancellationToken cancellationToken = default;
    await UserToolSeeder.SeedAsync(app.Services, cancellationToken);
}


app.UseHttpsRedirection();
app.MapResourceEndpoints();

app.Run();
