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
    public DbSet<Workflow> Workflows => Set<Workflow>();
    public DbSet<WorkflowNode> WorkflowNodes => Set<WorkflowNode>();
    public DbSet<WorkflowEdge> WorkflowEdges => Set<WorkflowEdge>();
    public DbSet<PipelineRun> PipelineRuns => Set<PipelineRun>();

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
            e.HasOne(x => x.PipelineRun).WithMany().HasForeignKey(x => x.PipelineRunID).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.WorkflowNode).WithMany().HasForeignKey(x => x.WorkflowNodeID).OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.PipelineRunID, x.WorkflowNodeID }).IsUnique();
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

        b.Entity<Tool>(e =>
        {
            e.HasKey(x => x.ToolID);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).IsRequired();
            e.Property(x => x.ImageDigest).IsRequired().HasMaxLength(128);
            e.Property(x => x.ImageReference).IsRequired().HasMaxLength(500);
            e.Property(x => x.Status).HasMaxLength(50).HasConversion<string>();

            e.Property(x => x.InputFormats)
                .HasColumnType("TEXT")
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => string.IsNullOrWhiteSpace(v)
                        ? new List<string>()
                        : JsonSerializer.Deserialize<List<string>>(
                            v, (JsonSerializerOptions?)null) ?? new List<string>()
                );
            var inputFormats = e.Property(x => x.InputFormats);
            inputFormats.Metadata.SetValueComparer(new ValueComparer<List<string>>(
                (left, right) => JsonSerializer.Serialize(left, (JsonSerializerOptions?)null) ==
                                 JsonSerializer.Serialize(right, (JsonSerializerOptions?)null),
                value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null).GetHashCode(),
                value => JsonSerializer.Deserialize<List<string>>(
                    JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                    (JsonSerializerOptions?)null) ?? new List<string>()
            ));

            e.Property(x => x.OutputFormats)
                .HasColumnType("TEXT")
                .HasConversion(
                    v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                    v => string.IsNullOrWhiteSpace(v)
                        ? new List<string>()
                        : JsonSerializer.Deserialize<List<string>>(
                            v, (JsonSerializerOptions?)null) ?? new List<string>()
                );
            var outputFormats = e.Property(x => x.OutputFormats);
            outputFormats.Metadata.SetValueComparer(new ValueComparer<List<string>>(
                (left, right) => JsonSerializer.Serialize(left, (JsonSerializerOptions?)null) ==
                                 JsonSerializer.Serialize(right, (JsonSerializerOptions?)null),
                value => JsonSerializer.Serialize(value, (JsonSerializerOptions?)null).GetHashCode(),
                value => JsonSerializer.Deserialize<List<string>>(
                    JsonSerializer.Serialize(value, (JsonSerializerOptions?)null),
                    (JsonSerializerOptions?)null) ?? new List<string>()
            ));

            e.Property(x => x.Command).IsRequired();
            e.HasIndex(x => x.Status);

            e.HasMany(x => x.WorkflowNodes)
                .WithOne(x => x.Tool)
                .HasForeignKey(x => x.ToolID)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<JobOutput>(e =>                               
        {
            e.HasKey(x => x.JobOutputID);
            e.Property(x => x.OutputName).IsRequired().HasMaxLength(255);
            e.HasIndex(x => new { x.JobID, x.OutputName }).IsUnique();
        });

        b.Entity<UploadSession>(e =>
        {
            e.HasKey(x => x.UploadID);
            e.ToTable("UploadSession");
            e.Property(x => x.OriginalFileName);
        });

        b.Entity<Workflow>(e =>
        {
            e.HasKey(x => x.WorkflowID);
            e.Property(x => x.Name).IsRequired().HasMaxLength(200);
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.ModifiedAt).IsRequired();

            e.HasMany(x => x.Nodes)
                .WithOne(x => x.Workflow)
                .HasForeignKey(x => x.WorkflowID)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasMany(x => x.Edges)
                .WithOne(x => x.Workflow)
                .HasForeignKey(x => x.WorkflowID)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<WorkflowNode>(e =>
        {
            e.HasKey(x => x.WorkflowNodeID);
            e.Property(x => x.Type)
                .HasConversion<string>()
                .HasDefaultValue(Genomix.Core.Entities.Type.TOOL)
                .IsRequired();
            e.Property(x => x.PosX).IsRequired();
            e.Property(x => x.PosY).IsRequired();
            e.Property(x => x.CommandOverride);

            e.HasOne(x => x.Workflow)
                .WithMany(x => x.Nodes)
                .HasForeignKey(x => x.WorkflowID)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Tool)
                .WithMany(x => x.WorkflowNodes)
                .HasForeignKey(x => x.ToolID)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.File)
                .WithMany()
                .HasForeignKey(x => x.FileID)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<PipelineRun>(e =>
        {
            e.HasKey(x => x.PipelineRunID);
            e.Property(x => x.Status)
                .HasConversion<string>()
                .IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.ErrorMessage);

            e.HasOne(x => x.Workflow)
                .WithMany()
                .HasForeignKey(x => x.WorkflowID)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Requester)
                .WithMany()
                .HasForeignKey(x => x.RequesterID)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new { x.Status, x.CreatedAt });
        });

        b.Entity<WorkflowEdge>(e =>
        {
            e.HasKey(x => x.WorkflowEdgeID);
            e.Property(x => x.SourceOutputName).IsRequired().HasMaxLength(100);
            e.Property(x => x.DestinationInputName).IsRequired().HasMaxLength(100);

            e.HasOne(x => x.Workflow)
                .WithMany(x => x.Edges)
                .HasForeignKey(x => x.WorkflowID)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Source)
                .WithMany()
                .HasForeignKey(x => x.SourceNodeID)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Destination)
                .WithMany()
                .HasForeignKey(x => x.DestinationNodeID)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(x => new { x.WorkflowID, x.SourceNodeID, x.DestinationNodeID });
        });
    }
}
