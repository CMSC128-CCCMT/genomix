using System.Text.Json.Serialization;
using Genomix.Api.Endpoints;
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Pin the database to the API project folder (as your README describes)
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "genomix.db");
builder.Services.AddDbContext<GenomixDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Genomix") ?? $"Data Source={dbPath}",
        sqlite => sqlite.MigrationsAssembly("Genomix.Infrastructure")));

builder.Services.AddCors(options => options.AddPolicy("frontend", policy =>
    policy.WithOrigins("http://localhost:5173")
          .AllowAnyHeader()
          .AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();   // only outside development, so it can't break the browser's CORS check
}

app.UseCors("frontend");         // was missing

app.MapAuthEndpoints();

app.Run();