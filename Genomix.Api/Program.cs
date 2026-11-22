using System.Text.Json.Serialization;
using Genomix.Api.Endpoints;
using Genomix.Infrastructure;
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

app.UseHttpsRedirection();
app.MapResourceEndpoints();

app.Run();
