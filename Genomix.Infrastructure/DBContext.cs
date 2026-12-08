using System.Text.Json;
using Genomix.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Genomix.Infrastructure;

// Class: DBContext.cs {white}
/*
Configures the EF Core relationships and SQLite persistence. The 
project also has migrations for the schema.
*/


public class GenomixDbContext : DbContext
{
    public GenomixDbContext(DbContextOptions<GenomixDbContext> options) : base(options) { }

    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<FileRecord> Files => Set<FileRecord>();
    public DbSet<JobInput> JobInputs => Set<JobInput>();
	public DbSet<UserAccount> UserAccounts => Set<UserAccount>();

    public DbSet<Tool> Tools => Set<Tool>();
    public DbSet<JobOutput> JobOutputs => Set<JobOutput>();
    public DbSet<UploadSession> UploadSessions => Set<UploadSession>();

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

            e.Property(x => x.Status)
                .HasColumnName("status")
                .HasMaxLength(50)
                .HasConversion<string>()
                .IsRequired();

            var parameters = e.Property(x => x.Parameters)
                .HasColumnType("TEXT")
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => JsonSerializer.Deserialize<Dictionary<string, object>>(
                        v, (JsonSerializerOptions?)null)!
                );
            parameters.Metadata.SetValueComparer(new ValueComparer<Dictionary<string, object>>(
                (left, right) =>
                    JsonSerializer.Serialize(left, (JsonSerializerOptions?)null) ==
                    JsonSerializer.Serialize(right, (JsonSerializerOptions?)null),
                value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null).GetHashCode(),
                value => JsonSerializer.Deserialize<Dictionary<string, object>>(
                    JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                    (JsonSerializerOptions?)null)!
            ));

            e.Property(x => x.CommandBody)
                .IsRequired();

            e.Property(x => x.CreatedAt)
                .IsRequired();
           
            e.Property(x => x.ContainerID)
                .HasMaxLength(255);
        
            e.HasOne(x => x.Tool).WithMany(x => x.Jobs).HasForeignKey(x => x.ToolID).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Requester).WithMany(x => x.StartedJobs).HasForeignKey(x => x.RequesterID).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Inputs).WithOne(x => x.Job).HasForeignKey(x => x.JobID).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Outputs).WithOne(x => x.Job).HasForeignKey(x => x.JobID).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.ProducedFiles).WithOne(x => x.Producer).HasForeignKey(x => x.ProducerID).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<FileRecord>(e =>
        {
            e.HasKey(x => x.FileID);
            e.HasIndex(x => x.Checksum);

            e.Property(x => x.OriginalFileName)
                .IsRequired();
            e.Property(x => x.ServerPath)
                .IsRequired();
            e.Property(x => x.Format)
                .IsRequired()
                .HasMaxLength(50);
            e.Property(x => x.Size)
                .IsRequired();
            e.Property(x => x.Checksum)
                .IsRequired();

            e.HasMany(x => x.JobInputs).WithOne(x => x.File).HasForeignKey(x => x.FileID);
            e.HasMany(x => x.JobOutputs).WithOne(x => x.File).HasForeignKey(x => x.FileID).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<JobInput>(e =>
        {
            e.HasKey(x => x.JobInputID);
            e.HasIndex(x => new { x.JobID, x.InputName, x.FileID }).IsUnique();
        });

        b.Entity<Tool>(e =>                               // [ADDED] Start configuring the Tool entity
        {
            e.HasKey(x => x.ToolID);                      // [ADDED] ToolID is the primary key
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            // ^ [ADDED] Name is NOT NULL and limited to 200 characters
            e.Property(x => x.Description).IsRequired();  // [ADDED] Description is NOT NULL (no length limit, so it can hold long text)
            e.Property(x => x.ImageDigest).IsRequired().HasMaxLength(128);
            // ^ [ADDED] ImageDigest is NOT NULL, max 128 chars (fits values like "sha256:...")
            e.Property(x => x.ImageReference).IsRequired().HasMaxLength(500);
            // ^ [ADDED] ImageReference is NOT NULL, max 500 chars (fits values like "registry/repo:tag")
            e.Property(x => x.Status).HasMaxLength(50).HasConversion<string>();
            // ^ [ADDED] Store the InstallStatus enum as text ("INSTALLED") instead of a number (2)
            
            e.HasIndex(x => x.Status);                    // [ADDED] Index on Status to speed up queries like "all installed tools"
            
        });

        b.Entity<JobOutput>(e =>                               
        {
            e.HasKey(x => x.JobOutputID);
            e.Property(x => x.OutputName).IsRequired().HasMaxLength(255);
        });

        b.Entity<UploadSession>(e =>
        {
            e.HasKey(x => x.UploadID);
            e.ToTable("UploadSession");
            e.Property(x => x.OriginalFileName);
        });
    }
}
