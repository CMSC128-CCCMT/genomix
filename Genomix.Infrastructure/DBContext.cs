using System.Text.Json;
using Genomix.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Infrastructure;

public class GenomixDbContext : DbContext
{
    public GenomixDbContext(DbContextOptions<GenomixDbContext> options) : base(options) { }

    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<FileRecord> Files => Set<FileRecord>();
    public DbSet<JobInput> JobInputs => Set<JobInput>();
	public DbSet<UserAccount> UserAccount => Set<UserAccount>();
    // add Tool, UserAccount, JobOutput once you have those entities

    protected override void OnModelCreating(ModelBuilder b)
    {
		b.Entity<UserAccount>(e =>
        {
            e.HasKey(x => x.UserID);
			e.HasIndex(x => x.Username).IsUnique();
        });

        b.Entity<Job>(e =>
        {
            e.HasKey(x => x.JobID);
            e.Property(x => x.Status).HasConversion<string>();   // store "QUEUED" not 0
            e.Property(x => x.Parameters).HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<Dictionary<string, object>>(v, (JsonSerializerOptions?)null)!);
            e.HasIndex(x => x.Status);
        });

        b.Entity<FileRecord>(e =>
        {
            e.HasKey(x => x.FileID);
            e.HasIndex(x => x.Checksum);
        });

        b.Entity<JobInput>(e =>
        {
            e.HasKey(x => x.JobInputID);
            e.HasOne<Job>().WithMany().HasForeignKey(x => x.JobID).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<FileRecord>().WithMany().HasForeignKey(x => x.FileID);
            e.HasIndex(x => new { x.JobID, x.InputName, x.FileID }).IsUnique();
        });
    }
}