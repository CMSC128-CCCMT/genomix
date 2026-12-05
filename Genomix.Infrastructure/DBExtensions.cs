using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Genomix.Infrastructure;

/*
Helper class that auto-migrates the DB on startup. Useful 
for development and testing, but might be too costly upon 
actual deployment.
*/

public static class DatabaseExtensions
{
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GenomixDbContext>();
        await db.Database.MigrateAsync();
    }
}