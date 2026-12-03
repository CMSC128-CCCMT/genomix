using System.Text.Json.Serialization;
using Genomix.Core.Entities;
using Genomix.Api.Endpoints;
using Genomix.Infrastructure;
using Genomix.Api.Debug;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<GenomixDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Genomix") ?? "Data Source=genomix.db",
        sqlite => sqlite.MigrationsAssembly("Genomix.Infrastructure")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

/*
uncomment this and restart backend to seed dummy tool/user:

if (app.Environment.IsDevelopment())
{
    await UserToolSeeder.SeedAsync(app.Services);
}
*/

app.UseHttpsRedirection();
app.MapResourceEndpoints();

app.Run();
