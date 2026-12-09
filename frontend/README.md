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



# App Structure with frontend + backend as of Dec 5 2026 6: 04 pm
|-- .gitattributes
|-- .gitignore
|-- dotnet-tools.json
|-- frontend
  |-- .gitignore
  |-- eslint.config.js
  |-- index.html
  |-- package.json
  |-- package-lock.json
  |-- public
    |-- favicon.svg
    |-- icons.svg
  |-- README.md
  |-- src
    |-- App.css
    |-- App.tsx
    |-- assets
      |-- hero.png
      |-- react.svg
      |-- vite.svg
    |-- index.css
    |-- main.tsx
  |-- tsconfig.app.json
  |-- tsconfig.json
  |-- tsconfig.node.json
  |-- vite.config.ts
|-- Genomix.Api
  |-- appsettings.Development.json
  |-- appsettings.json
  |-- Endpoints
    |-- ResourceEndpoints.cs
  |-- Genomix.Api.csproj
  |-- Genomix.Api.http
  |-- Program.cs
  |-- Properties
    |-- launchSettings.json
|-- Genomix.Core
  |-- Class1.cs
  |-- FileRecord.cs
  |-- Genomix.Core.csproj
  |-- Job.cs
  |-- JobInput.cs
  |-- JobOutput.cs
  |-- Tool.cs
  |-- UserAccount.cs
|-- Genomix.Infrastructure
  |-- Class1.cs
  |-- DBContext.cs
  |-- Genomix.Infrastructure.csproj
  |-- Migrations
    |-- 20261104072436_InitialCreate.cs
    |-- 20261104072436_InitialCreate.Designer.cs
    |-- 20261104091714_AddUser.cs
    |-- 20261104091714_AddUser.Designer.cs
    |-- 20261121075426_AddToolTable.cs
    |-- 20261121075426_AddToolTable.Designer.cs
    |-- 20261121140311_AddJobOutputTable.cs
    |-- 20261121140311_AddJobOutputTable.Designer.cs
    |-- 20261121174106_UpdateJobTable.cs
    |-- 20261121174106_UpdateJobTable.Designer.cs
    |-- 20261121181135_UpdateFileRecordTable.cs
    |-- 20261121181135_UpdateFileRecordTable.Designer.cs
    |-- GenomixDbContextModelSnapshot.cs
|-- Genomix.slnx
|-- Genomix.Tests
  |-- Genomix.Tests.csproj
  |-- UnitTest1.cs
|-- global.json
|-- README.md

# App Structure with frontend + API backend as of Dec 6 2026 3:17 pm
|-- .gitattributes
|-- .gitignore
|-- dotnet-tools.json
|-- frontend
  |-- .gitignore
  |-- eslint.config.js
  |-- index.html
  |-- package.json
  |-- package-lock.json
  |-- public
    |-- favicon.svg
    |-- icons.svg
  |-- README.md
  |-- src
    |-- api
      |-- client.ts
    |-- App.tsx
    |-- auth
      |-- AuthProvider.tsx
      |-- context.ts
      |-- RequireAuth.tsx
      |-- useAuth.ts
    |-- components
      |-- Sidebar
        |-- Sidebar.tsx
      |-- SidePanel
        |-- SidePanel.tsx
    |-- features
      |-- search
        |-- SearchPanel.tsx
      |-- workflows
        |-- components
          |-- WorkflowListPanel.tsx
    |-- index.css
    |-- layouts
      |-- AppShell.tsx
    |-- main.tsx
    |-- pages
      |-- HomePage.tsx
      |-- LoginPage.tsx
      |-- workflows
        |-- WorkflowsIndexPage.tsx
  |-- tsconfig.app.json
  |-- tsconfig.json
  |-- tsconfig.node.json
  |-- vite.config.ts
|-- Genomix.Api
  |-- appsettings.Development.json
  |-- appsettings.json
  |-- Endpoints
    |-- AuthEndpoints.cs
  |-- Genomix.Api.csproj
  |-- Genomix.Api.http
  |-- Program.cs
  |-- Properties
    |-- launchSettings.json
|-- Genomix.Core
  |-- Class1.cs
  |-- FileRecord.cs
  |-- Genomix.Core.csproj
  |-- Job.cs
  |-- JobInput.cs
  |-- JobOutput.cs
  |-- Tool.cs
  |-- UserAccount.cs
|-- Genomix.Infrastructure
  |-- Class1.cs
  |-- DBContext.cs
  |-- Genomix.Infrastructure.csproj
  |-- Migrations
    |-- 20261104072436_InitialCreate.cs
    |-- 20261104072436_InitialCreate.Designer.cs
    |-- 20261104091714_AddUser.cs
    |-- 20261104091714_AddUser.Designer.cs
    |-- 20261121075426_AddToolTable.cs
    |-- 20261121075426_AddToolTable.Designer.cs
    |-- 20261121140311_AddJobOutputTable.cs
    |-- 20261121140311_AddJobOutputTable.Designer.cs
    |-- 20261121174106_UpdateJobTable.cs
    |-- 20261121174106_UpdateJobTable.Designer.cs
    |-- 20261121181135_UpdateFileRecordTable.cs
    |-- 20261121181135_UpdateFileRecordTable.Designer.cs
    |-- 20261205175447_SeedAdminAccount.cs
    |-- 20261205175447_SeedAdminAccount.Designer.cs
    |-- GenomixDbContextModelSnapshot.cs
|-- Genomix.slnx
|-- Genomix.Tests
  |-- Genomix.Tests.csproj
  |-- UnitTest1.cs
|-- global.json
|-- README.md


# App Structure with frontend + API backend as of Dec 6 2026 9:53 pm
|-- .gitattributes
|-- .gitignore
|-- .vscode
  |-- settings.json
|-- backend_commands.txt
|-- dotnet-tools.json
|-- frontend
  |-- .gitignore
  |-- eslint.config.js
  |-- index.html
  |-- package.json
  |-- package-lock.json
  |-- public
    |-- favicon.svg
    |-- icons.svg
  |-- README.md
  |-- src
    |-- api
      |-- client.ts
    |-- App.tsx
    |-- auth
      |-- AuthProvider.tsx
      |-- context.ts
      |-- RequireAuth.tsx
      |-- useAuth.ts
    |-- components
      |-- Sidebar
        |-- Sidebar.tsx
      |-- SidePanel
        |-- SidePanel.tsx
    |-- features
      |-- search
        |-- SearchPanel.tsx
      |-- workflows
        |-- components
          |-- WorkflowListPanel.tsx
    |-- index.css
    |-- layouts
      |-- AppShell.tsx
    |-- main.tsx
    |-- pages
      |-- HomePage.tsx
      |-- LoginPage.tsx
      |-- workflows
        |-- WorkflowsIndexPage.tsx
  |-- tsconfig.app.json
  |-- tsconfig.json
  |-- tsconfig.node.json
  |-- vite.config.ts
|-- Genomix.Api
  |-- appsettings.Development.json
  |-- appsettings.json
  |-- Endpoints
    |-- AuthEndpoints.cs
    |-- FileEndpoints.cs
    |-- JobEndpoints.cs
    |-- ResourceEndpoints.cs
    |-- ToolEndpoints.cs
    |-- UserEndpoints.cs
  |-- Genomix.Api.csproj
  |-- Genomix.Api.http
  |-- Program.cs
  |-- Properties
    |-- launchSettings.json
  |-- Seeding
    |-- UserToolSeeder.cs
  |-- Workers
    |-- DockerJobRunner.cs
    |-- FakeJobRunner.cs
    |-- IJobRunner.cs
    |-- JobWorker.cs
|-- Genomix.Core
  |-- Class1.cs
  |-- FileRecord.cs
  |-- Genomix.Core.csproj
  |-- Job.cs
  |-- JobInput.cs
  |-- JobOutput.cs
  |-- Tool.cs
  |-- UserAccount.cs
|-- Genomix.Infrastructure
  |-- Class1.cs
  |-- DBContext.cs
  |-- DBExtensions.cs
  |-- Genomix.Infrastructure.csproj
  |-- Migrations
    |-- 20261206110834_InitialCreate.cs
    |-- 20261206110834_InitialCreate.Designer.cs
    |-- GenomixDbContextModelSnapshot.cs
|-- Genomix.slnx
|-- Genomix.Tests
  |-- Genomix.Tests.csproj
  |-- UnitTest1.cs
|-- global.json
|-- README.md
|-- scripts
  |-- reset-dev-database.ps1


# Genomix Frontend: Structure & Workflow Saving

## 1. App flow

```
main.tsx
  └── App.tsx              (router + auth provider, routes only)
        ├── /login         LoginPage (no shell)
        └── AppShell       (layout route, requires login)
              ├── Sidebar      narrow rail, always visible
              ├── SidePanel    collapsible; content depends on active nav item
              └── <Outlet/>    main page area, changes with the URL
```

- The **Sidebar** never unmounts. Items: Search, Workflows, Exit.
- The **SidePanel** shows the panel for the active item (SearchPanel or WorkflowListPanel). Clicking the active item again collapses it.
- **Search** only opens its panel; it has no page or route of its own.
- **Entry page (`/`)**: sidebar on the left, a description of what Genomix does on the right.
- **Exit** returns to `/`. It does not close the app.

### Side panel behavior

- Panel state lives in `AppShell` as `activePanel: 'search' | 'workflows' | null`.
- It starts as `null` (collapsed) when the app loads.
- Clicking a sidebar item opens its panel. Clicking the active item again collapses it. Clicking a different item switches the panel content.
- Search only opens `SearchPanel`. It has no route.
- Workflows opens `WorkflowListPanel` and navigates to `/workflows`.
- Exit navigates to `/` and collapses the panel.

## 2. Routes

| URL | Main area | Notes |
|---|---|---|
| `/login` | LoginPage | Enter a name; checked against UserAccount |
| `/` | HomePage | App description |
| `/workflows` | WorkflowsIndexPage | Card grid; list panel open on the left |
| `/workflows/:workflowId` | WorkflowEditorPage | Editor replaces the card grid |

Rules:
- The Workflow Editor is only reachable from the Workflows page (Edit button, or `+` for a new workflow).
- The editor has its own URL, so refresh and bookmarks keep you in the same workflow.
- `react-router-dom` handles navigation. `@xyflow/react` (React Flow) is used only inside the editor canvas.

## 3. Folder structure (`frontend/src`)

```
src/
├── main.tsx
├── App.tsx                          # providers + <Routes> only
├── layouts/
│   └── AppShell.tsx                 # Sidebar + SidePanel + <Outlet/>
├── auth/
│   ├── AuthContext.tsx              # current user, login(), logout()
│   └── RequireAuth.tsx              # redirects to /login
├── components/
│   ├── Sidebar/ (Sidebar.tsx, SidebarItem.tsx)
│   ├── SidePanel/SidePanel.tsx      # collapse behavior, renders active panel
│   └── ui/
├── pages/
│   ├── LoginPage.tsx
│   ├── HomePage.tsx
│   └── workflows/
│       ├── WorkflowsIndexPage.tsx
│       └── WorkflowEditorPage.tsx
├── features/
│   ├── search/
│   │   └── SearchPanel.tsx          # contents TBD (filters/tags later)
│   └── workflows/
│       ├── components/ (WorkflowListPanel, WorkflowListItem, WorkflowCard, WorkflowPreview)
│       ├── editor/
│       │   ├── EditorCanvas.tsx
│       │   ├── EditorToolbar.tsx
│       │   ├── ToolkitPanel.tsx
│       │   ├── RunPanel.tsx
│       │   └── nodes/ (InputDatasetNode.tsx, ToolNode.tsx)
│       ├── hooks/ (useWorkflows, useWorkflow, useSaveWorkflow)
│       ├── api.ts
│       ├── serialize.ts             # React Flow state <-> saved JSON
│       └── types.ts
├── api/client.ts
└── types/tool.ts
```

Rule of thumb: `pages/` decides *what is on a route*, `features/` holds *how it works*, `components/` holds things used by more than one feature.

## 4. Saving a workflow

### 4.1 Approach

A workflow is edited and saved **as one unit**, so the whole graph is stored as a single JSON document in one column of a `Workflows` table. We do not create a row per node or edge.

Backend entity (new, needs a migration):

| Field | Type | Notes |
|---|---|---|
| WorkflowID | Guid | PK |
| UserID | Guid | FK to UserAccount |
| Name | string | |
| IsFavorite | bool | the star |
| Tags | string (JSON array) | simple for now |
| GraphJson | string (TEXT) | nodes + edges, see below |
| SchemaVersion | int | lets us migrate old graphs later |
| CreatedAt / UpdatedAt | DateTime | |

### 4.2 Graph JSON

```json
{
  "schemaVersion": 1,
  "viewport": { "x": 0, "y": 0, "zoom": 1 },
  "nodes": [
    {
      "id": "n1",
      "type": "inputDataset",
      "position": { "x": 120, "y": 80 },
      "data": {
        "label": "Input Dataset",
        "params": { "datasetType": "fasta" }
      }
    },
    
    {
      "id": "n2",
      "type": "tool",
      "position": { "x": 300, "y": 100 },
      "data": {
        "label": "FastQC",
        "category": "Quality Control",
        "toolId": "<guid>",
        "toolVersion": "0.11.9",
        "params": {}
      }
    }

    {
      "id": "n3",
      "type": "tool",
      "position": { "x": 420, "y": 120 },
      "data": {
        "label": "SpoTyping",
        "toolId": "<guid from Tools table>",
        "toolVersion": "1.0",
        "params": { "threads": 4 }
      }
    }
  ],
  "edges": [
    {
      "id": "e1",
      "source": "n1",
      "sourceHandle": "output",
      "target": "n3",
      "targetHandle": "sequenceReads"
    }
  ]
}
```

Design decisions:
- **Node IDs are generated on the client** (`crypto.randomUUID()`) so edges can reference nodes before anything is saved.
- **Edges are stored separately from nodes**, referencing `node id + handle id` on each side. A node can have several ports, so the handle id matters.
- **A node stores `toolId` + `toolVersion` + `params`, not the tool's full definition.** Ports come from the `Tools` table when loading. Pinning the version means a later tool update doesn't silently change old workflows.
- **UI-only state is not saved**: selected, dragging, measured size, and so on. `serialize.ts` strips these.

### 4.3 API

| Method | URL | Purpose |
|---|---|---|
| GET | `/workflows?search=` | List (name, tags, favorite, updatedAt; no graph) |
| GET | `/workflows/{id}` | One workflow including graph |
| POST | `/workflows` | Create (the `+` button) |
| PUT | `/workflows/{id}` | Save: replaces the whole graph |
| PATCH | `/workflows/{id}` | Rename / favorite / tags only |
| DELETE | `/workflows/{id}` | Delete |

### 4.4 Frontend save flow

1. `WorkflowEditorPage` reads `workflowId`, calls `GET /workflows/{id}`, and passes the graph to `EditorCanvas`.
2. The canvas holds nodes and edges in React Flow state (`useNodesState` / `useEdgesState`).
3. Any change sets a `dirty` flag. Warn on leaving with unsaved changes.
4. **Save** calls `serialize()` (React Flow state to graph JSON), then `PUT /workflows/{id}`. On success, clear `dirty`.
5. Optional later: debounced autosave.

### 4.5 Backend validation on save

The API must not trust the client's graph. Before storing it:
- Node ids are unique.
- Every edge's `source` and `target` exist in `nodes`.
- Every `toolId` exists in `Tools`.
- Connected ports have compatible types (e.g. fasta to fasta).
- No cycles (the graph must be a DAG).

### 4.6 Running a workflow

**Run Pipeline** saves first, then calls `POST /workflows/{id}/run` with the run directory name. The backend topologically sorts the graph and creates the `Job`, `JobInput`, and `JobOutput` rows from it. Run history should reference a snapshot of the graph at run time, so later edits don't rewrite what a past run did.


- `type` is the React Flow renderer (`inputDataset` or `tool`). The category is in `data.category`.
- Ports are defined on the tool (Tools table) as `{ id, label, dataType }` lists for inputs and outputs. They are not saved on the node.
- The Input node is the exception: its output port's `dataType` comes from the dataset type chosen in `params`.
- Edges reference ports by `sourceHandle` / `targetHandle` (the port `id`).

## 5. Login (v1)

- `POST /auth/login { "name": "..." }` returns the `UserAccount` if the name exists, otherwise 404.
- Name-only, no password. This selects a user; it is not security.
- If the name is not found, the login page shows a small red error message under the name input (e.g. "User not found"). No account is created automatically.
- The error clears when the user edits the input.
- `UserAccount`: `UserID` (Guid), `Username` (unique).
- The frontend keeps the user in `AuthContext` and `localStorage`. `RequireAuth` redirects to `/login` if there is no user.
- Accounts are added directly in the database for now. A "create user" screen can come later if needed.

# Frontend and Backend Integration

## 1. Where the Frontend Talks to the Backend

The following table describes which frontend components communicate with the backend, the API endpoints they use, and when those requests are triggered.

| Frontend Component | Backend API Call | When It Is Triggered |
|---|---|---|
| **LoginPage** | `POST /auth/login` | When the user submits a name. |
| **WorkflowListPanel** | `GET /workflows?search=` | When the panel opens or the user types in its search box. |
| **WorkflowsIndexPage** (cards) | `GET /workflows` | When the page loads. Uses the same data as the WorkflowListPanel, so both should share one hook. |
| **WorkflowEditorPage** | `GET /workflows/{id}` | When a workflow is opened. Loads its nodes and edges. |
| **ToolkitPanel** | `GET /tools` | When the editor opens. Retrieves the available tools, categories, and ports. |
| **EditorToolbar → Save** | `PUT /workflows/{id}` | When the user clicks the Save button. |
| **`+` Button** | `POST /workflows` | Creates an empty workflow, then navigates to `/workflows/{newId}`. |
| **List Item: Rename, Star, Tags** | `PATCH /workflows/{id}` | When the user edits these properties without opening the editor. |
| **RunPanel → Run Pipeline** | `POST /workflows/{id}/run` | When the user clicks Run. The workflow is saved first. |

## 2. What Stays in the Frontend Only

The following functionality is handled entirely by the frontend and does not require backend API calls:

- **Canvas interactions:** Dragging nodes, drawing connections, panning, zooming, and selecting nodes are managed by React Flow's state in the browser.
- **Side panel state:** The `activePanel` state and whether the sidebar is collapsed are managed locally.
- **Search input:** Text typed into search boxes is maintained in frontend state before being sent to the backend.

## 3. Key Takeaway

The backend is responsible for **authentication, workflow data, tool definitions, workflow updates, and pipeline execution**.

The frontend is responsible for **UI interactions, canvas manipulation, navigation, and temporary interface state**.


# Genomix File Maps

Diagrams are written in Mermaid, so they render on GitHub, GitLab and in VS Code with a Mermaid preview extension.

## 1. Frontend file map

`LoginPage` sits outside the shell, so it never shows the sidebar. Every other page goes through `RequireAuth` and then `AppShell`.

```mermaid
flowchart TD
    main["main.tsx<br/>BrowserRouter"] --> app["App.tsx<br/>AuthProvider + routes"]
    app --> login["LoginPage<br/>no sidebar"]
    app --> req["RequireAuth<br/>redirects if logged out"]
    req --> shell["AppShell<br/>holds activePanel state"]
    shell --> sidebar["Sidebar<br/>3 nav items"]
    shell --> panel["SidePanel<br/>collapsible"]
    shell --> main_area["Main area<br/>router Outlet"]
    panel --> panels["SearchPanel<br/>or WorkflowListPanel"]
    main_area --> pages["HomePage<br/>or WorkflowsIndexPage"]
```

| File | Role |
|---|---|
| `main.tsx` | Mounts React and wraps the app in `BrowserRouter` |
| `App.tsx` | Wraps routes in `AuthProvider` and defines the routes only |
| `RequireAuth.tsx` | Redirects to `/login` when there is no user |
| `AppShell.tsx` | Layout route. Holds `activePanel` (`'search' \| 'workflows' \| null`) |
| `Sidebar.tsx` | Search, Workflows, Exit, and the avatar (click to log out) |
| `SidePanel.tsx` | Renders `SearchPanel` or `WorkflowListPanel`, or nothing when collapsed |
| `HomePage.tsx` | Placeholder entry page, content to be decided |
| `WorkflowsIndexPage.tsx` | Static sample cards for now |

## 2. Login request path

One login request, from the browser to the database. The response returns along the same path, and `AuthProvider` saves the user in `localStorage`.

```mermaid
flowchart LR
    subgraph FE["Frontend (React, Vite)"]
        direction LR
        lp["LoginPage<br/>calls login(name)"] --> ap["AuthProvider<br/>saves user locally"]
        ap --> cl["api/client.ts<br/>fetch + base URL"]
    end

    subgraph BE["Backend (.NET API)"]
        direction RL
        prog["Program.cs<br/>CORS, then routes"] --> ae["AuthEndpoints.cs<br/>POST /auth/login"]
        ae --> ctx["GenomixDbContext<br/>EF Core"]
        ctx --> db[("genomix.db<br/>UserAccounts table")]
    end

    cl -- "HTTP request" --> prog
```

| Step | File | What happens |
|---|---|---|
| 1 | `LoginPage.tsx` | User submits a name and calls `login(name)` |
| 2 | `AuthProvider.tsx` | Sends the name through the API client, saves the returned user |
| 3 | `api/client.ts` | `POST {VITE_API_URL}/auth/login`. Every backend call goes through here |
| 4 | `Program.cs` | CORS allows `http://localhost:5173`, then routes the request |
| 5 | `AuthEndpoints.cs` | Looks up the name (case-insensitive). Returns the user, or 404 `User not found` |
| 6 | `GenomixDbContext` | EF Core runs the query against `genomix.db` |

## 3. Where the two sides meet

`api/client.ts` is the only place the frontend talks to the backend. Later features (workflow list, save, run) use the same path and enter through `Program.cs` the same way.


# Running the App (frontend + backend)

The frontend and the API are separate programs. Both must be running.

| Terminal | Folder | Command | Address |
|---|---|---|---|
| 1 (API) | solution folder | `dotnet run --project Genomix.Api --launch-profile http` | `http://localhost:5222` |
| 2 (frontend) | `frontend/` | `npm run dev` | `http://localhost:5173` |

- Start the API first and wait for `Now listening on: http://localhost:5222`.
- `frontend/.env.local` must contain `VITE_API_URL=http://localhost:5222`. Restart `npm run dev` after changing it.
- `Cannot reach the server` / `ERR_CONNECTION_REFUSED` in the browser console almost always means the API is not running.
- API code changes need a restart. To restart automatically on save, use `dotnet watch run --project Genomix.Api --launch-profile http`.

# Status (updated)

- Done: login page (name-only), `POST /auth/login`, app shell (sidebar, collapsible side panel), CORS, static Workflows list and cards.
- Placeholder: entry page after login (`HomePage`), Search panel contents.
- Login test user: `admin` (see the TODO below about how it is created).

# Adding a new API call

Every call follows the same five steps. Example: `GET /tools`.

## Backend (`Genomix.Api`)

**1. Create `Endpoints/ToolEndpoints.cs`:**

```csharp
using Genomix.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Genomix.Api.Endpoints;

public static class ToolEndpoints
{
    public static void MapToolEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/tools", async (GenomixDbContext db) =>
            await db.Tools
                .AsNoTracking()
                .OrderBy(t => t.Name)
                .Select(t => new { t.ToolID, t.Name, t.Description, t.Status })
                .ToListAsync());
    }
}
```

- Return a trimmed object (`Select(...)`), not the entity. Entities have navigation properties (`Jobs`) and fields the frontend should not see (`ImageDigest`).
- `GenomixDbContext` is injected automatically because `AddDbContext` is already registered.

**2. Register it in `Program.cs`**, next to the other map calls:

```csharp
app.MapToolEndpoints();
```

**3. Restart the API and test it alone, before touching the frontend:**

```bash
curl http://localhost:5222/tools
```

## Frontend (`frontend/src`)

JSON property names arrive in camelCase (`ToolID` becomes `toolID`).

**4. Add the type and the call** in `features/tools/`:

```ts
// types.ts
export interface Tool {
  toolID: string
  name: string
  description: string
  status: string
}

// api.ts
import { api } from '../../api/client'
import type { Tool } from './types'

export const getTools = () => api<Tool[]>('/tools')
```

**5. Use it in a component** (load on mount, handle loading and error):

```tsx
const [tools, setTools] = useState<Tool[]>([])
const [error, setError] = useState('')

useEffect(() => {
  getTools().then(setTools).catch((e: Error) => setError(e.message))
}, [])
```

Rules:
- Components never call `fetch` directly. They call a function in a feature's `api.ts`, which calls `api()` in `api/client.ts`.
- For POST/PUT/PATCH, pass the method and a JSON body:
  `api<Workflow>('/workflows', { method: 'POST', body: JSON.stringify(data) })`
- Error messages from the backend (`{ "message": "..." }`) become `ApiError.message` in the frontend.
- If a call fails in the browser, check the Network tab: red request = API not running or CORS, 404 = route not mapped in `Program.cs`, 500 = read the API terminal.

# Next steps

1. `GET /tools` (steps above). Show the result in a temporary list to confirm it works.
2. `Workflow` entity, migration, and `GET /workflows` + `POST /workflows`.
3. Replace the static data in `WorkflowListPanel` and `WorkflowsIndexPage` with the real list.
4. Editor canvas (React Flow), then save/load (`PUT /workflows/{id}`).

# Known TODOs (additions)

- `Program.cs` and `DBContext.cs` both define the `admin` user: a manual row in the database and a `HasData(...)` seed. Pick one before the next migration, or the seed will fail on the unique `Username` index.
- `app.UseHttpsRedirection()` only runs outside development, so it cannot break the browser's CORS check.
- `Program.cs` pins the database to `Genomix.Api/genomix.db` so it does not depend on the folder the command runs from.










## Merge conflict resolution: login frontend + job runner (December 2026)

### What conflicted
Merging the login/auth branch (HEAD) with the job runner branch (`62eed2f`) caused conflicts in `Program.cs` and `GenomixDbContextModelSnapshot.cs`. Both branches had also generated their own migrations, and the combined chain was inconsistent.

### 1. Program.cs

**Service registration:** keep both sides.
- From HEAD: the `dbPath` pinning, so the DB lives in the API project folder.
- From the job runner branch: `IJobRunner`/`DockerJobRunner` and `JobWorker`.

```csharp
builder.Services.AddDbContext<GenomixDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("Genomix") ?? $"Data Source={dbPath}",
        sqlite => sqlite.MigrationsAssembly("Genomix.Infrastructure")
    )
);
builder.Services.AddSingleton<IJobRunner, DockerJobRunner>();
builder.Services.AddHostedService<JobWorker>();
```

**Middleware and endpoints:** keep both sides, but drop the incoming unconditional `app.UseHttpsRedirection();`. HEAD already calls it only outside Development so it doesn't break the browser's CORS check.

```csharp
app.UseCors("frontend");

// seed sample user/tool data (Development only) + reset-flag early exit
...
app.MapResourceEndpoints();
app.MapAuthEndpoints();
```

### 2. GenomixDbContextModelSnapshot.cs
The conflict was on the `ProducedFiles` relationship. Keep the version **without** `.IsRequired()`, because `ProducerID` is `Guid?` and `GenomixDbContext` doesn't mark the relationship as required.

### 3. Migrations: squashed into one
After resolving the conflicts, the app threw `PendingModelChangesWarning`. Applying the migrations to a fresh DB then failed:
- `SeedAdminAccount` rebuilt `Jobs` from an outdated snapshot, which silently dropped `CommandBody` and reverted other column changes.
- `AlignJobDatabaseDefaults` then failed with `no such column "CommandBody"`.
- Several rebuilds referenced the old singular table names (`Tool`, `UserAccount`).

The two branches generated migrations from different snapshots, so the chain was inconsistent. **Fix: all old migrations were deleted and replaced with a single `InitialCreate` generated from the merged model.**

Steps used:
1. Stop the backend.
2. Delete everything in `Genomix.Infrastructure/Migrations` (including the snapshot).
3. Delete `genomix.db`, `genomix.db-wal` and `genomix.db-shm`.
4. `dotnet ef migrations add InitialCreate -p Genomix.Infrastructure -s Genomix.Api`
5. `.\scripts\reset-dev-database.ps1`
6. Verify with `dotnet ef migrations has-pending-model-changes ...` (see commands above).

### ⚠️ Action required for everyone after pulling this
The migration history was rewritten. Your local `genomix.db` is now incompatible.

1. Stop the backend.
2. Pull/merge this branch.
3. Run `.\scripts\reset-dev-database.ps1` and type `RESET`.

**If you have your own unpushed migrations or model changes:**
1. Before merging, delete only the migration files you created (not the ones from this branch).
2. Merge. If the snapshot conflicts, take the version from this branch.
3. Run `dotnet ef migrations add <YourMigrationName> ...` so it's generated against the new snapshot.
4. Reset your DB as above.

### Preventing this in the future
- After merging a branch that touched migrations, run `dotnet build` and the reset script before pushing.
- If two branches both add migrations, the second person to merge should delete their migration and regenerate it after merging.
- Never resolve conflicts in the snapshot by guessing. Regenerate if unsure.



# Workflow Editor (frontend only, mocked data)

Status as of Dec 7 2026. The editor works entirely in the browser: tools are dummy data, save is `localStorage`, and "Run Pipeline" is fake. No backend calls are made.

## 1. What it does

- **Workspace:** a React Flow canvas (`@xyflow/react`). Nodes are dragged in from the Tools panel on the right.
- **Node types:**
  - **Input** nodes supply a dataset. They have one output port and a settings button.
  - **Tool** nodes have 1+ input ports and 1+ output ports. Each output has a checkbox that decides whether it is returned after a run.
- **Input node settings** (⚙ opens a pop-up in the top-right of the workspace):
  - Label, accepted formats and step annotation.
  - Formats are listed in increasing alphabetical order, and hovering one shows "This is {ext}".
  - A custom extension field is included, but it is temporary and will be removed later.
  - An unconfigured Input node accepts any format.
- **Connection rules.** An invalid connection is not created, and a small red message explains why.
  - A source format list and a port's accepted list must share at least one format. Either side being empty (any) always matches.
  - An input port accepts only one connection. An output can feed many.
  - A node cannot connect to itself, and loops are rejected.
  - If an Input node's formats change later, connections that no longer match are removed.
- **Left side:**
  - **Input files:** every Input node on the canvas gets a slot (drag-drop or click to browse). A file whose extension is not allowed by that node is rejected.
  - **Output files:** filled after a run, with a download button per file.
- **Fake run:** checks that each Input node has a file, each tool input is connected, and at least one output is ticked. It then creates one placeholder file per ticked output, named `{step}_{tool}_{port}.{format}`.
- **Save (mock):** the graph is stored as JSON in `localStorage` under `genomix.mock.workflow.{id}`. A `*` next to the name means unsaved changes, and the browser warns before leaving the page.

## 2. Setup

```bash
cd frontend
npm i @xyflow/react
npm run dev
```

Entry points: the `+` and **Edit** buttons in `WorkflowListPanel`, or the **Edit** button on the cards in `WorkflowsIndexPage`. Both navigate to `/workflows/:workflowId`. A new workflow uses a fresh `crypto.randomUUID()` id.

## 3. Files (`frontend/src`)

| File | Role |
|---|---|
| `App.tsx` | Adds route `/workflows/:workflowId` inside the `AppShell` layout |
| `layouts/AppShell.tsx` | Adds the `main--flush` class to `<main>` on editor URLs (no padding, no page scroll) |
| `index.css` | `.main--flush { padding: 0; overflow: hidden; }` |
| `features/workflows/components/WorkflowListPanel.tsx` | `+` creates a workflow, Edit opens one |
| `pages/workflows/WorkflowsIndexPage.tsx` | Card Edit button opens one |
| `pages/workflows/WorkflowEditorPage.tsx` | **State owner.** Holds nodes, edges, files, outputs and toast; handles connect validation, save and run; lays out the 3 columns |
| `features/workflows/editor/EditorCanvas.tsx` | React Flow canvas, drop handling, settings pop-up, toast |
| `features/workflows/editor/nodes/InputDatasetNode.tsx` | Input node UI |
| `features/workflows/editor/nodes/ToolNode.tsx` | Tool node UI (ports come from the tool definition) |
| `features/workflows/editor/InputSettingsPopup.tsx` | Settings pop-up for Input nodes |
| `features/workflows/editor/FilesPanel.tsx` | Left side: input slots and output list |
| `features/workflows/editor/ToolkitPanel.tsx` | Right side: searchable, collapsible tool list (draggable items) |
| `features/workflows/editor/RunPanel.tsx` | Run directory name and the Run Pipeline button |
| `features/workflows/editor/EditorContext.ts` | Lets nodes call `openSettings`, `removeNode`, `toggleOutput` |
| `features/workflows/editor/types.ts` | `ToolDef`, node data types, drag payload, `OutputFile` |
| `features/workflows/editor/formats.ts` | Format list, sorting, matching and compatibility helpers |
| `features/workflows/editor/dummyTools.ts` | Dummy tools and `getTool()` (replace with `GET /tools`) |
| `features/workflows/editor/mockStore.ts` | `serialize`, `loadWorkflow`, `saveWorkflow` (localStorage) |
| `features/workflows/editor/editor.css` | All editor styles (every class is prefixed `wf-`) |

## 4. Map: how the editor page works

```mermaid
flowchart TD
    subgraph ENTRY["Entry points"]
        wlp["WorkflowListPanel.tsx<br/>+ and Edit"]
        wip["WorkflowsIndexPage.tsx<br/>card Edit"]
    end

    wlp -- "navigate /workflows/:id" --> app
    wip -- "navigate /workflows/:id" --> app
    app["App.tsx<br/>route /workflows/:workflowId"] --> shell["AppShell.tsx<br/>Outlet, main--flush"]
    shell --> page["WorkflowEditorPage.tsx<br/>owns all editor state"]

    subgraph LEFT["Left column"]
        files["FilesPanel.tsx<br/>input slots + outputs"]
    end
    subgraph CENTER["Center column"]
        canvas["EditorCanvas.tsx<br/>React Flow + drop"]
        inode["InputDatasetNode.tsx"]
        tnode["ToolNode.tsx"]
        popup["InputSettingsPopup.tsx"]
    end
    subgraph RIGHT["Right column"]
        toolkit["ToolkitPanel.tsx<br/>draggable tools"]
        run["RunPanel.tsx<br/>run dir + Run"]
    end

    page --> files
    page --> canvas
    page --> toolkit
    page --> run
    canvas --> inode
    canvas --> tnode
    canvas --> popup

    toolkit -. "drag and drop payload" .-> canvas

    subgraph SHARED["Shared editor modules"]
        ctx["EditorContext.ts<br/>openSettings, removeNode, toggleOutput"]
        types["types.ts"]
        formats["formats.ts"]
        dummy["dummyTools.ts<br/>later GET /tools"]
        store["mockStore.ts"]
    end

    page -- "provides actions" --> ctx
    inode --> ctx
    tnode --> ctx
    page --> formats
    page --> dummy
    page --> store
    tnode --> dummy
    toolkit --> dummy
    files --> formats
    popup --> formats
    store --> ls[("localStorage<br/>JSON")]
```

Flow summary:
1. Drag a tool from `ToolkitPanel` onto the canvas. `EditorCanvas` converts the drop position and calls `addNode` in the page.
2. All state lives in `WorkflowEditorPage`. Child components get props or call the actions from `EditorContext`.
3. Adding an Input node makes `FilesPanel` show a new slot for it.
4. **Save** serializes the state with `mockStore.serialize` (UI-only fields stripped) and writes JSON to `localStorage`.
5. **Run** validates the graph and writes placeholder files into the Output list.

### Connection check (`onConnect` in `WorkflowEditorPage.tsx`)

```mermaid
flowchart TD
    A["User connects two ports"] --> B{"Same node?"}
    B -- yes --> X["Toast error, no edge"]
    B -- no --> C{"Target port already connected?"}
    C -- yes --> X
    C -- no --> D{"Formats share at least one?<br/>empty = any"}
    D -- no --> X
    D -- yes --> E{"Would create a loop?"}
    E -- yes --> X
    E -- no --> F["Edge added"]
```

## 5. Data shapes

Node data (saved in the graph JSON):

```ts
// Input node
{ step: number, label: string, formats: string[], annotation: string }   // formats [] = any
// Tool node
{ step: number, toolId: string, checkedOutputs: string[] }               // port ids ticked
```

Tool definition (the dummy shape; ports are NOT saved on the node):

```ts
{ toolID, name, category, version, description,
  inputs:  [{ id, label, formats: string[] }],
  outputs: [{ id, label, formats: string[] }] }
```

Edges reference `source` / `sourceHandle` / `target` / `targetHandle`, where a handle is the port `id`. An Input node's output handle id is `"output"`.

## 6. TODO / next steps

- Replace `dummyTools.ts` with `GET /tools`.
  - The `Tool` entity currently has only `Name`, `Description`, `ImageReference`, `ImageDigest` and `Status`.
  - Category, version and the input/output port lists must be added (or stored as JSON) before the tool panel can be built from the database.
- Replace `mockStore.ts` with the `Workflows` table and the endpoints in section 4 of the frontend doc (`GET/POST/PUT/PATCH/DELETE /workflows`). Add the backend validation described there.
- Replace the fake run with `POST /workflows/{id}/run`, and upload input files to the backend instead of keeping `File` objects in memory.
- Remove the custom extension field from `InputSettingsPopup.tsx`.
- Add settings (parameters) for tool nodes; only Input nodes have a settings pop-up for now.
- The list panel and cards still use static samples (`workflow-1`, `workflow-2`). Move them to one shared hook that calls `GET /workflows`.


# Update Dec 7, 2026 5:38 am
- Remove a connection by clicking it and pressing Backspace/Delete, or by double-clicking it.

# app structure Dec 7, 8:20 pm 
|-- .gitattributes
|-- .gitignore
|-- .vscode
  |-- settings.json
|-- backend_commands.txt
|-- dotnet-tools.json
|-- frontend
  |-- .gitignore
  |-- eslint.config.js
  |-- index.html
  |-- package.json
  |-- package-lock.json
  |-- public
    |-- favicon.svg
    |-- icons.svg
  |-- README.md
  |-- src
    |-- api
      |-- client.ts
    |-- App.tsx
    |-- auth
      |-- AuthProvider.tsx
      |-- context.ts
      |-- RequireAuth.tsx
      |-- useAuth.ts
    |-- components
      |-- Sidebar
        |-- Sidebar.tsx
      |-- SidePanel
        |-- SidePanel.tsx
    |-- features
      |-- search
        |-- SearchPanel.tsx
      |-- workflows
        |-- components
          |-- editor
            |-- dummyTools.ts
            |-- editor.css
            |-- EditorCanvas.tsx
            |-- EditorContext.ts
            |-- FilesPanel.tsx
            |-- formats.ts
            |-- InputSettingsPopup.tsx
            |-- mockStore.ts
            |-- nodes
              |-- InputDatasetNode.tsx
              |-- ToolNode.tsx
            |-- RunPanel.tsx
            |-- ToolkitPanel.tsx
            |-- types.ts
          |-- WorkflowListPanel.tsx
    |-- index.css
    |-- layouts
      |-- AppShell.tsx
    |-- main.tsx
    |-- pages
      |-- HomePage.tsx
      |-- LoginPage.tsx
      |-- workflows
        |-- WorkflowEditorPage.tsx
        |-- WorkflowsIndexPage.tsx
  |-- tsconfig.app.json
  |-- tsconfig.json
  |-- tsconfig.node.json
  |-- vite.config.ts
|-- Genomix.Api
  |-- appsettings.Development.json
  |-- appsettings.json
  |-- Endpoints
    |-- AuthEndpoints.cs
    |-- FileEndpoints.cs
    |-- JobEndpoints.cs
    |-- ResourceEndpoints.cs
    |-- ToolEndpoints.cs
    |-- UserEndpoints.cs
  |-- Genomix.Api.csproj
  |-- Genomix.Api.http
  |-- Program.cs
  |-- Properties
    |-- launchSettings.json
  |-- Seeding
    |-- UserToolSeeder.cs
  |-- Workers
    |-- DockerJobRunner.cs
    |-- FakeJobRunner.cs
    |-- IJobRunner.cs
    |-- JobWorker.cs
|-- Genomix.Core
  |-- Class1.cs
  |-- FileRecord.cs
  |-- Genomix.Core.csproj
  |-- Job.cs
  |-- JobInput.cs
  |-- JobOutput.cs
  |-- Tool.cs
  |-- UserAccount.cs
|-- Genomix.Infrastructure
  |-- Class1.cs
  |-- DBContext.cs
  |-- DBExtensions.cs
  |-- Genomix.Infrastructure.csproj
  |-- Migrations
    |-- 20261206110834_InitialCreate.cs
    |-- 20261206110834_InitialCreate.Designer.cs
    |-- GenomixDbContextModelSnapshot.cs
|-- Genomix.slnx
|-- Genomix.Tests
  |-- Genomix.Tests.csproj
  |-- UnitTest1.cs
|-- global.json
|-- README.md
|-- scripts
  |-- reset-dev-database.ps1



Part 1: Change history

## 1. Merge: tool installation endpoint + background worker (Dec 7, 2026)

Source branch name and commit are not given in the diff. The merge touches the backend only. No frontend, migration, test, or config files changed. No files were deleted or renamed.

### 1.1 Files

| Status | File | Summary |
|---|---|---|
| Modified | `Genomix.Api/Endpoints/ToolEndpoints.cs` | Added `POST /api/tools` and the `CreateToolRequest` record. Added `using Genomix.Api.Workers;` |
| Modified | `Genomix.Api/Program.cs` | Registered `ToolInstallQueue` (singleton) and `ToolInstallWorker` (hosted service) |
| **Added** | `Genomix.Api/Workers/ToolInstallWorker.cs` | Contains `ToolInstallQueue` and `ToolInstallWorker` |

### 1.2 New feature: install a tool from a Docker image

1. A client calls `POST /api/tools` with a name and a Docker image reference.
2. The endpoint saves a `Tool` row with `Status = INSTALLING`, enqueues its `ToolID`, and returns `202 Accepted`.
3. `ToolInstallWorker` (a `BackgroundService`) installs tools **one at a time**.
4. It pulls the image with Docker.DotNet (`Images.CreateImageAsync`, `FromImage = ImageReference`, no registry auth, progress ignored), then inspects the image.
5. Success: `ImageDigest` = first `RepoDigests` entry, or the image `ID` if none. `Status = INSTALLED`, `InstalledAt = UtcNow`.
6. Any exception: `Status = FAILED` and the error is logged. **No failure reason is stored on the tool.**

**Startup recovery:** on start, the worker re-queues every tool still marked `INSTALLING`.

### 1.3 API change

| Method | URL | Body | Response |
|---|---|---|---|
| POST (new) | `/api/tools` | `{ "name": string, "imageReference": string, "description"?: string }` | `202 Accepted`, `Location: /api/tools/{toolID}`, body `{ toolID, name, imageReference, status }` |

- Validation: `name` required, max 200 characters. `imageReference` required, max 500. Values are trimmed. Violations return `400 { "message": "..." }`.
- OpenAPI name `InstallTool`, tag `Tools`.
- The `Location` header points to `/api/tools/{id}`. The diff does not show a `GET /api/tools/{id}` route, so check that it exists before relying on it.
- The response only reports `INSTALLING`. The diff shows no progress check other than reading `Status` through the list endpoint.
- The route group `/api/tools` already existed before this merge. Only the POST is new.

### 1.4 Entity usage inferred from the code (`Tool.cs` is unchanged and unseen)

- The `Tool` constructor is called with 7 arguments: `(Guid, name, description, string.Empty, imageReference, status, DateTime.UtcNow)`. Likely: the empty string is `ImageDigest` (blank until the pull finishes), and `UtcNow` is a created timestamp. `InstalledAt` is set separately by the worker. Not confirmed.
- DbSet is `db.Tool` (singular). Namespace is `Genomix.Core.Entities`.

### 1.5 Dependencies

- `ToolEndpoints` → `ToolInstallQueue` → `ToolInstallWorker` → Docker daemon and `GenomixDbContext`.
- The worker creates its own DI scope per install, because the DbContext is scoped and the worker is a singleton.
- Uses Docker.DotNet, like `DockerJobRunner`. No `.csproj` change is in the diff, so the package is presumably already referenced (not confirmed).
- Needs a reachable Docker daemon (default endpoint).

### 1.6 Database and config

- No migration, no schema change in the diff. If `Status`, `ImageDigest`, and `InstalledAt` already exist in the model, no reset is needed. Confirm with `dotnet ef migrations has-pending-model-changes -p Genomix.Infrastructure -s Genomix.Api`.
- No `appsettings*.json` changes.
- Databases that have tools stuck in `INSTALLING` will re-pull them on the next API start.

### 1.7 Known limitations

- **Shutdown may mark tools FAILED.** The worker catches every `Exception`, including `OperationCanceledException` when the API stops mid-pull. The tool is saved as `FAILED`, not `INSTALLING`, so startup recovery will not retry it. Not confirmed by testing.
- No retry, timeout, or cancel. No stored failure reason.
- Sequential installs: one slow pull delays the rest.
- In-memory queue: only the startup scan of `INSTALLING` rows recovers pending work.
- No authentication or authorization visible on the endpoint.
- No duplicate check on `Name` or `ImageReference`.
- No tests added. The frontend does not call the endpoint.


# Workers (`Genomix.Api/Workers`)

Background code that runs outside any HTTP request. There are two independent pipelines, and both use Docker.DotNet.

| File | Role |
|---|---|
| `JobWorker.cs` | `BackgroundService`. Polls the database for `QUEUED` jobs and runs them one at a time |
| `IJobRunner.cs` | One-method contract: `RunAsync(Job, CancellationToken)` returns `JobRunResult` |
| `DockerJobRunner.cs` | Real runner. Pulls the tool image and runs the job in a container |
| `FakeJobRunner.cs` | Test runner. Waits 2 seconds and returns exit code 0. Also defines `JobRunResult` |
| `ToolInstallWorker.cs` | Holds `ToolInstallQueue` and `ToolInstallWorker`. Pulls Docker images for new tools |

`JobWorker` and `IJobRunner` are not the same thing. The worker only finds a job, and the runner does the work.

## 1. Overview

```mermaid
flowchart TD
    subgraph API["HTTP endpoints"]
        te["ToolEndpoints.cs<br/>POST /api/tools"]
        je["JobEndpoints.cs<br/>creates QUEUED jobs"]
    end

    subgraph WORKERS["Genomix.Api/Workers"]
        tq["ToolInstallQueue<br/>in-memory Channel of ToolID"]
        tiw["ToolInstallWorker<br/>one install at a time"]
        jw["JobWorker<br/>polls every 2 s"]
        ijr["IJobRunner"]
        djr["DockerJobRunner"]
        fjr["FakeJobRunner"]
    end

    db[("genomix.db<br/>Tools, Jobs")]
    docker["Docker daemon"]
    out["jobs/{JobID}/<br/>output files"]

    te -- "save Tool as INSTALLING" --> db
    te -- "Enqueue(toolId)" --> tq
    tq --> tiw
    tiw -- "pull + inspect image" --> docker
    tiw -- "INSTALLED or FAILED" --> db

    je -- "insert Job as QUEUED" --> db
    jw -- "oldest QUEUED job" --> db
    jw -- "RunAsync(job)" --> ijr
    ijr --> djr
    ijr -. "swap in for testing" .-> fjr
    djr -- "pull, create, start, wait" --> docker
    docker -- "writes to /out" --> out
    jw -- "FINISHED or FAILED" --> db
```

The API and the workers never call each other directly, except that `ToolEndpoints` calls `ToolInstallQueue.Enqueue`. Jobs reach `JobWorker` only through the database: the API writes a `QUEUED` row and the worker finds it on its next poll.

## 2. Job pipeline

### Status lifecycle

```mermaid
stateDiagram-v2
    [*] --> QUEUED: job row created
    QUEUED --> RUNNING: JobWorker picks it up<br/>StartedAt set
    RUNNING --> FINISHED: exit code 0
    RUNNING --> FAILED: exit code not 0
    RUNNING --> FAILED: runner throws<br/>ErrorMessage = exception message
    FINISHED --> [*]
    FAILED --> [*]
```

### `JobWorker`

1. Each loop opens a new DI scope, because `GenomixDbContext` is scoped and the worker is a singleton.
2. It loads the oldest `QUEUED` job by `CreatedAt`, including its `Tool`.
3. No job found: wait 2 seconds and poll again.
4. Job found: set `RUNNING` and `StartedAt`, save, then call `_runner.RunAsync(job)`.
5. On return, store `ContainerID`, `ExitCode` and `FinishedAt`. Exit code 0 gives `FINISHED`. Anything else gives `FAILED` with "Runner exited with code N".
6. If the runner throws, the job becomes `FAILED` with the exception message.
7. Unexpected errors in the outer loop are logged, then the worker waits 5 seconds.

Jobs run one at a time.

### `DockerJobRunner`

```mermaid
sequenceDiagram
    participant W as JobWorker
    participant R as DockerJobRunner
    participant D as Docker daemon

    W->>R: RunAsync(job)
    R->>R: read job.Tool.ImageReference<br/>throw if empty
    R->>D: pull image (every run)
    R->>R: create jobs/{JobID} folder
    R->>D: create container genomix-job-{id}<br/>sh -c CommandBody<br/>binds: input to /data, jobs/{JobID} to /out
    R->>D: start container
    R->>D: wait for exit
    D-->>R: exit code
    R-->>W: JobRunResult(containerId, exitCode)
```

- The runner returns only the container ID and exit code. Output files are expected to appear in `/out` on their own.
- stdout and stderr are not captured.

## 3. Tool install pipeline

```mermaid
flowchart LR
    post["POST /api/tools"] --> save["Save Tool<br/>Status = INSTALLING"]
    save --> enq["Enqueue ToolID"]
    enq --> ret["202 Accepted"]
    enq --> w["ToolInstallWorker<br/>reads queue"]
    w --> pull["Pull image"]
    pull --> insp["Inspect image"]
    insp --> ok["ImageDigest saved<br/>Status = INSTALLED"]
    pull -- "any exception" --> bad["Status = FAILED"]
    insp -- "any exception" --> bad
```

On startup the worker re-queues every tool still marked `INSTALLING`.

## 4. Known limitations

- `DockerJobRunner` mounts a hardcoded input folder (`C:\dev\Genomix\TestData`). It ignores `JobInput` rows, so it only works on one machine.
- Containers are never removed. The name is fixed per job, so re-running a job ID fails with a name conflict.
- Cancellation during a job (API shutdown) leaves the job stuck in `RUNNING`. There is no startup recovery for jobs.
- Cancellation during a tool install marks the tool `FAILED` instead of leaving it `INSTALLING`.
- No `FileRecord` or `JobOutput` rows are created from the files in `/out`.
- `DockerJobRunner` does not check that the tool is `INSTALLED`. It pulls the image itself.
- No retry, timeout or cancel, for jobs or installs.
- `JobRunResult` is defined in `FakeJobRunner.cs`. It should move to its own file.
- Which runner is active is set in `Program.cs`. It is currently `DockerJobRunner`.


# App Structure Update - Dec, 8, 2026 - 12:51 am
|-- .gitattributes
|-- .gitignore
|-- .vscode
  |-- settings.json
|-- backend_commands.txt
|-- dotnet-tools.json
|-- frontend
  |-- .gitignore
  |-- AppContext.md
  |-- Changelog.md
  |-- documentation
    |-- AppContext.md
    |-- Changelog.md
  |-- eslint.config.js
  |-- index.html
  |-- package.json
  |-- package-lock.json
  |-- public
    |-- favicon.svg
    |-- icons.svg
  |-- README.md
  |-- src
    |-- api
      |-- client.ts
    |-- App.tsx
    |-- auth
      |-- AuthProvider.tsx
      |-- context.ts
      |-- RequireAuth.tsx
      |-- useAuth.ts
    |-- components
      |-- Sidebar
        |-- Sidebar.tsx
      |-- SidePanel
        |-- SidePanel.tsx
    |-- features
      |-- search
        |-- SearchPanel.tsx
      |-- workflows
        |-- components
          |-- editor
            |-- dummyTools.ts
            |-- editor.css
            |-- EditorCanvas.tsx
            |-- EditorContext.ts
            |-- FilesPanel.tsx
            |-- formats.ts
            |-- InputSettingsPopup.tsx
            |-- mockStore.ts
            |-- nodes
              |-- InputDatasetNode.tsx
              |-- ToolNode.tsx
            |-- RunPanel.tsx
            |-- ToolkitPanel.tsx
            |-- types.ts
          |-- WorkflowListPanel.tsx
    |-- index.css
    |-- layouts
      |-- AppShell.tsx
    |-- main.tsx
    |-- pages
      |-- HomePage.tsx
      |-- LoginPage.tsx
      |-- workflows
        |-- WorkflowEditorPage.tsx
        |-- WorkflowsIndexPage.tsx
  |-- tsconfig.app.json
  |-- tsconfig.json
  |-- tsconfig.node.json
  |-- vite.config.ts
|-- Genomix.Api
  |-- appsettings.Development.json
  |-- appsettings.json
  |-- Endpoints
    |-- AuthEndpoints.cs
    |-- FileEndpoints.cs
    |-- JobEndpoints.cs
    |-- ResourceEndpoints.cs
    |-- ToolEndpoints.cs
    |-- UserEndpoints.cs
  |-- Genomix.Api.csproj
  |-- Genomix.Api.http
  |-- Program.cs
  |-- Properties
    |-- launchSettings.json
  |-- Seeding
    |-- UserToolSeeder.cs
  |-- Workers
    |-- DockerJobRunner.cs
    |-- FakeJobRunner.cs
    |-- IJobRunner.cs
    |-- JobWorker.cs
    |-- ToolInstallWorker.cs
|-- Genomix.Core
  |-- Class1.cs
  |-- FileRecord.cs
  |-- Genomix.Core.csproj
  |-- Job.cs
  |-- JobInput.cs
  |-- JobOutput.cs
  |-- Tool.cs
  |-- UserAccount.cs
|-- Genomix.Infrastructure
  |-- Class1.cs
  |-- DBContext.cs
  |-- DBExtensions.cs
  |-- Genomix.Infrastructure.csproj
  |-- Migrations
    |-- 20261206110834_InitialCreate.cs
    |-- 20261206110834_InitialCreate.Designer.cs
    |-- GenomixDbContextModelSnapshot.cs
|-- Genomix.slnx
|-- Genomix.Tests
  |-- Genomix.Tests.csproj
  |-- UnitTest1.cs
|-- global.json
|-- README.md
|-- scripts
  |-- reset-dev-database.ps1




## Frontend file upload

Choosing a file in an input slot of the workflow editor uploads it to the API in 64 MiB chunks. Only one chunk per file is sent at a time, and the browser never needs to load the whole file into memory.

### Files

Paths are relative to `frontend/src/`.

| File | What it does |
|---|---|
| `api/client.ts` | Wrapper for all backend calls. Turns failures into `ApiError`, handles empty responses such as `204`, and passes cancellations through. |
| `api/uploads.ts` | The upload itself: starts or resumes a session, slices the file, sends the chunks, retries and completes. Has no React code. |
| `features/workflows/components/editor/useInputUploads.ts` | React hook that tracks one upload per input node (`uploading`, `done`, `error`), handles cancel and retry, and remembers finished uploads. |
| `features/workflows/components/editor/FilesPanel.tsx` | Input slots: file picker and drag and drop, format check, progress bar, error message, Retry and cancel. |
| `pages/workflows/WorkflowEditorPage.tsx` | Connects the hook to the panel and canvas, cancels uploads for deleted nodes, and blocks Run until every input is uploaded. |
| `features/workflows/components/editor/editor.css` | Styles for the upload status. |

### System diagram

```mermaid
flowchart LR
    subgraph Browser
        FP["FilesPanel.tsx<br/>input slots"]
        EP["WorkflowEditorPage.tsx<br/>editor"]
        HK["useInputUploads.ts<br/>state per input node"]
        UP["uploads.ts<br/>chunk, resume, retry"]
        CL["client.ts<br/>all HTTP calls"]
        LS[("localStorage")]
    end
    subgraph Backend
        API["FileEndpoints.cs"]
        SVC["FileSaveService.cs"]
        ST["LocalStorageService.cs"]
        DB[("SQLite")]
        DISK[("App_Data/uploads")]
    end
    FP -->|"pick, cancel, retry"| EP
    EP -->|"upload state"| FP
    EP <--> HK
    HK --> UP
    HK -->|"check restored file"| CL
    UP --> CL
    HK <-->|"finished files"| LS
    UP <-->|"unfinished sessions"| LS
    CL -->|HTTP| API
    API --> SVC
    API -->|"file lookup"| DB
    SVC --> DB
    SVC --> ST
    ST --> DISK
```

### Upload sequence

```mermaid
sequenceDiagram
    actor U as User
    participant H as useInputUploads
    participant P as uploads.ts
    participant A as API
    U->>H: Choose a file
    H->>P: uploadFile(file, userID)
    alt Saved unexpired session exists
        P->>A: GET /api/files/uploads/{id}/missing-chunks
        A-->>P: missing indexes, or 403/404/409
    end
    opt No usable session
        P->>A: POST /api/files/uploads
        A-->>P: uploadID, chunkSize, chunkCount, expiredAt
    end
    loop Each missing chunk, one at a time
        P->>A: PUT /api/files/uploads/{id}/chunks/{index}
        A-->>P: 204 No Content
        P-->>H: progress
    end
    P->>A: POST /api/files/uploads/{id}/complete
    A-->>P: file details with fileID
    P-->>H: finished
    H-->>U: Uploaded
```

The chunk, missing-chunks and complete calls also send `?uploaderId=<userID>`.

### Behaviour

- **Retry:** a chunk that fails with a network error or `5xx` is tried up to 3 times in total. Other errors show in the slot with a Retry button.
- **Resume:** choosing the same file again (same name, size and modified time, same user) sends only the missing chunks. Sessions expire after 24 hours.
- **Cancel:** stops the requests. The session is kept, so the upload can still resume.
- **Restore:** finished uploads reappear after a refresh. They are dropped if the server returns `404` for the file.
- **Leaving the editor:** running uploads stop. Refreshing or closing the tab shows a warning, in-app navigation does not.
- **Progress:** updates once per chunk.

### Stored in localStorage

| Key | Contents |
|---|---|
| `genomix.upload.<userID>.<size>.<modified>.<name>` | Unfinished upload session |
| `genomix.mock.inputs.<workflowID>` | Finished file for each input node |

### Setup

`frontend/.env.local` must contain `VITE_API_URL=http://localhost:5222`.

### Testing status

Type-check, lint and build pass. Browser tests used a stand-in server with 1 KB chunks. **Not yet tested against the real API.**

### What to do next

- [ ] Test against the real API with a file over 64 MiB, including interrupting and resuming it
- [ ] Test completing a multi-GB file, since assembling it may take long enough to time out
- [ ] Let the jobs endpoint accept uploaded `fileID`s as inputs (backend), then replace the fake Run
- [ ] Add a file download endpoint (backend) and connect the output list to it
- [ ] Add endpoints to cancel upload sessions and delete files, and clean up expired chunks (backend)
- [ ] Warn before in-app navigation during an upload or with unsaved changes
- [ ] Show finer progress within each chunk
- [ ] Load tools from `GET /api/tools` instead of `dummyTools.ts`
- [ ] Save workflows and their input files on the server instead of localStorage
- [ ] Add real authentication, since the API currently trusts the `uploaderId` sent by the browser