# React + TypeScript + Vite

This template provides a minimal setup to get React working in Vite with HMR and some ESLint rules.

Currently, two official plugins are available:

- [@vitejs/plugin-react](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react) uses [Oxc](https://oxc.rs)
- [@vitejs/plugin-react-swc](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react-swc) uses [SWC](https://swc.rs/)

## React Compiler

The React Compiler is not enabled on this template because of its impact on dev & build performances. To add it, see [this documentation](https://react.dev/learn/react-compiler/installation).

## Expanding the ESLint configuration

If you are developing a production application, we recommend updating the configuration to enable type-aware lint rules:

```js
export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      // Other configs...

      // Remove tseslint.configs.recommended and replace with this
      tseslint.configs.recommendedTypeChecked,
      // Alternatively, use this for stricter rules
      tseslint.configs.strictTypeChecked,
      // Optionally, add this for stylistic rules
      tseslint.configs.stylisticTypeChecked,

      // Other configs...
    ],
    languageOptions: {
      parserOptions: {
        project: ['./tsconfig.node.json', './tsconfig.app.json'],
        tsconfigRootDir: import.meta.dirname,
      },
      // other options...
    },
  },
])

```

You can also install [eslint-plugin-react-x](https://npmx.dev/package/eslint-plugin-react-x) and [eslint-plugin-react-dom](https://npmx.dev/package/eslint-plugin-react-dom) for React-specific lint rules:

```js
// eslint.config.js
import reactX from 'eslint-plugin-react-x'
import reactDom from 'eslint-plugin-react-dom'

export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      // Other configs...
      // Enable lint rules for React
      reactX.configs['recommended-typescript'],
      // Enable lint rules for React DOM
      reactDom.configs.recommended,
    ],
    languageOptions: {
      parserOptions: {
        project: ['./tsconfig.node.json', './tsconfig.app.json'],
        tsconfigRootDir: import.meta.dirname,
      },
      // other options...
    },
  },
])

```


# Genomix: Database Setup & Developer Guide

This document explains how the Genomix database is set up, how to run it, and how to change it (add or delete tables).

## 1. Overview

Genomix uses **SQLite** as its database, accessed through **Entity Framework Core (EF Core)**.

- **Entities** (C# classes like `Job`, `FileRecord`, `JobInput`) live in `Genomix.Core`.
- **The DbContext** (`GenomixDbContext`) lives in `Genomix.Infrastructure`. It maps entities to tables.
- **Migrations** (generated C# files) live in `Genomix.Infrastructure/Migrations`. They describe how to build and change the schema.
- **The API** (`Genomix.Api`) registers the DbContext and uses it in endpoints/services.

The `.sql` file (`tool_job_schema_dbdiagram.sql`) is a **design reference** for dbdiagram.io. It is MySQL-flavored and is **not run** against SQLite. The source of truth for the real schema is the C# entities plus migrations.

## 2. Project layout

```
genomix/
├── Genomix.Core/              # Entities (no database packages here)
├── Genomix.Infrastructure/    # GenomixDbContext + Migrations/
├── Genomix.Api/               # Program.cs, endpoints, appsettings.json
└── Genomix.Tests/
```

Reference direction: `Api → Infrastructure → Core`. Core must not depend on anything else.

## 3. First-time setup

### Prerequisites
- .NET SDK (project targets `net10.0`)
- The EF Core CLI tool (install once):

```bash
dotnet tool install --global dotnet-ef
```

### Packages and references (already configured; listed for reference)

```bash
dotnet add Genomix.Infrastructure reference Genomix.Core
dotnet add Genomix.Api reference Genomix.Infrastructure
dotnet add Genomix.Infrastructure package Microsoft.EntityFrameworkCore.Sqlite
dotnet add Genomix.Api package Microsoft.EntityFrameworkCore.Design
```

### Create the database

From the solution folder:

```bash
dotnet build
dotnet ef database update -p Genomix.Infrastructure -s Genomix.Api
```

This creates `genomix.db` and applies all migrations. Every developer runs this once after cloning, and again after pulling new migrations.

## 4. Where the database lives

SQLite is a single file. In `Program.cs` the path is pinned to the API project folder so it doesn't depend on the working directory:

```csharp
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "genomix.db");
builder.Services.AddDbContext<GenomixDbContext>(opt =>
    opt.UseSqlite($"Data Source={dbPath}", b => b.MigrationsAssembly("Genomix.Infrastructure")));
```

The database is `Genomix.Api/genomix.db`. If you ever find stray copies elsewhere (`find . -name "genomix.db"`), delete them.

**`*.db` files are in `.gitignore`.** Never commit the database. Each developer has their own local copy built from migrations.

## 5. Interacting with the database

**Browse it directly:**
- DB Browser for SQLite (GUI)
- VS Code "SQLite Viewer" extension
- CLI: `sqlite3 Genomix.Api/genomix.db`, then `.tables` and `SELECT * FROM Jobs;`

Close any GUI before running migrations, because SQLite locks the file.

**From code:** inject `GenomixDbContext` into endpoints or services.

```csharp
app.MapGet("/jobs", async (GenomixDbContext db) => await db.Jobs.ToListAsync());

app.MapPost("/jobs", async (GenomixDbContext db, Job job) =>
{
    db.Jobs.Add(job);
    await db.SaveChangesAsync();
    return Results.Created($"/jobs/{job.JobID}", job);
});
```

Table names default to the `DbSet` property names (`Jobs`, `Files`, `JobInputs`). To use different names, add `e.ToTable("Job")` in `OnModelCreating`.

## 6. Adding a new table

Example: adding `Tool`.

**Step 1. Create the entity** in `Genomix.Core/Entities/Tool.cs`:

```csharp
namespace Genomix.Core.Entities;

public class Tool
{
    public Guid ToolID { get; set; }
    public string Name { get; set; }
    public string? Description { get; set; }
    public string ImageReference { get; set; }

    public Tool(Guid toolID, string name, string? description, string imageReference)
    {
        ToolID = toolID;
        Name = name;
        Description = description;
        ImageReference = imageReference;
    }
}
```

Constructor parameter names must match property names (case-insensitive), or EF can't use the constructor.

**Step 2. Register it in `GenomixDbContext`:**

```csharp
public DbSet<Tool> Tools => Set<Tool>();
```

and configure it in `OnModelCreating`:

```csharp
b.Entity<Tool>(e =>
{
    e.HasKey(x => x.ToolID);
    e.Property(x => x.Name).IsRequired().HasMaxLength(255);
});
```

If other tables reference it, add the relationship too, for example `e.HasOne<Tool>().WithMany().HasForeignKey(x => x.ToolID)` on `Job`.

**Step 3. Create a migration:**

```bash
dotnet ef migrations add AddToolTable -p Genomix.Infrastructure -s Genomix.Api
```

Open the generated file in `Migrations/` and check that the `Up()` method does what you expect.

**Step 4. Apply it:**

```bash
dotnet ef database update -p Genomix.Infrastructure -s Genomix.Api
```

**Step 5. Commit** the entity, the DbContext change, and the new migration files (including the updated `GenomixDbContextModelSnapshot.cs`).

## 7. Changing an existing table

Same flow: edit the entity (add, rename, or change a property), update `OnModelCreating` if needed, then `migrations add <Name>` and `database update`.

Be careful with renames. EF may interpret a rename as "drop column, add column", which **loses data**. Read the generated migration and, if needed, replace the drop/add with `migrationBuilder.RenameColumn(...)`.

Adding a non-nullable column to a table that already has rows needs a default value, or the migration will fail.

## 8. Deleting a table

**Step 1. Remove references** to the table everywhere. Delete or update:
- The `DbSet<...>` property in `GenomixDbContext`
- Its `b.Entity<...>` configuration in `OnModelCreating`
- Any relationships pointing to it from other entities (foreign keys)
- Any code that uses it (endpoints, services, tests)

You can delete the entity class too, once nothing uses it.

**Step 2. Create a migration:**

```bash
dotnet ef migrations add RemoveToolTable -p Genomix.Infrastructure -s Genomix.Api
```

Check that `Up()` contains `migrationBuilder.DropTable(name: "Tools");` (and any dropped foreign keys or indexes).

**Step 3. Apply it:**

```bash
dotnet ef database update -p Genomix.Infrastructure -s Genomix.Api
```

**Warning:** dropping a table permanently deletes its data. Back up the `.db` file first if the data matters (it's just a file, so copy it).

### Do NOT do these
- Don't delete the table by hand in DB Browser and stop there. The migration history won't match, and the next `database update` will break or recreate things unexpectedly.
- Don't edit or delete a migration that has already been applied or shared with teammates. Add a new migration instead.

## 9. Undoing mistakes

| Situation | Command |
|---|---|
| Migration created but **not applied**, want to discard it | `dotnet ef migrations remove -p Genomix.Infrastructure -s Genomix.Api` |
| Migration applied locally, want to roll back | `dotnet ef database update <PreviousMigrationName> -p Genomix.Infrastructure -s Genomix.Api`, then `migrations remove` |
| Local dev database is a mess, start over | `dotnet ef database drop -p Genomix.Infrastructure -s Genomix.Api`, then `database update` |
| See which migrations exist/applied | `dotnet ef migrations list -p Genomix.Infrastructure -s Genomix.Api` |

Only use rollback and `migrations remove` for migrations that haven't been pushed to the team. Once shared, fix forward with a new migration.

## 10. Working in a team

- Always **pull, then run `database update`** to pick up teammates' migrations.
- If two people create migrations at the same time, you'll likely get a merge conflict in `GenomixDbContextModelSnapshot.cs`. The cleanest fix: one person removes their migration (`migrations remove`), merges, then re-creates it.
- Never edit `GenomixDbContextModelSnapshot.cs` by hand.

## 11. SQLite notes

- SQLite has no native `DateTime` or `Guid` types. EF stores them as TEXT and converts automatically. Don't rely on native types if you write raw SQL.
- SQLite's `ALTER TABLE` is limited, so EF rebuilds tables for some changes. This is normal, but be careful with data you care about.
- Enums (like `JobStatus`) are stored as strings via `HasConversion<string>()`.
- Foreign key constraints are enforced by EF's SQLite provider by default.

## 12. Common errors

| Error | Likely cause |
|---|---|
| `Build failed` when running `dotnet ef` | Run `dotnet build` and fix the compile errors first |
| `GenomixDbContext could not be found` | Missing `using Genomix.Infrastructure;` or missing project reference |
| `UseSqlite not found` | Missing `using Microsoft.EntityFrameworkCore;` or the Sqlite package |
| `dotnet ef` command not found | `dotnet tool install --global dotnet-ef` |
| `no such table` at runtime | Migrations not applied, or you're pointing at a different `genomix.db` file |
| EF complains about the entity constructor | Constructor parameter names don't match property names |

## 13. Known schema TODOs

The C# entities and the dbdiagram `.sql` file don't fully agree yet. Items to resolve:

- `FileRecord.ProducerID` should be `Guid?` (uploaded files have no producing job).
- `FileRecord.Checksum` should be `string` (a real hash doesn't fit in an `int`), and `Size` should be `long`.
- `Job.StartedAt`, `Job.FinishedAt`, `Job.ExitCode` should be nullable (they're empty while queued).
- `Job.ContainerID` is a string in the SQL but an `int` in C#.
- `JobStatus` has no `FAILED` value.
- `Tool`, `UserAccount`, and `JobOutput` entities don't exist in C# yet.
- `JobInput.InputName` vs `slot_name` in the SQL: pick one name.

