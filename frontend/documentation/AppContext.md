# Genomix: Current App Context

Snapshot as of **Dec 7, 2026** (after the tool-installation merge). Built from the README, the structure listings (latest: Dec 7, 8:20 pm) and the merge diff.

**Confidence markers:** items marked *(unverified)* come from inference or from older docs that may be stale. Where the README and the code disagree, this file follows the code and the diff.

---

## 1. What Genomix is

A web app where a user builds bioinformatics pipelines visually. They drag tools (each a Docker image) onto a canvas, connect input and output ports, and run the pipeline. The backend runs tools as Docker jobs.

- **Frontend:** React + TypeScript + Vite, `react-router-dom`, `@xyflow/react` (React Flow) for the editor canvas.
- **Backend:** .NET (`net10.0`) minimal API, EF Core with SQLite, Docker.DotNet for containers.
- **Layout:** two separate programs (frontend and API). Both must run.

## 2. Repository layout

```
.
├── frontend/                 React app (Vite)
├── Genomix.Api/              Program.cs, Endpoints/, Seeding/, Workers/
├── Genomix.Core/             Entities (Job, JobInput, JobOutput, FileRecord, Tool, UserAccount)
├── Genomix.Infrastructure/   DBContext.cs, DBExtensions.cs, Migrations/
├── Genomix.Tests/            UnitTest1.cs only (placeholder)
├── scripts/reset-dev-database.ps1
├── backend_commands.txt
├── dotnet-tools.json, global.json, Genomix.slnx
└── .vscode/settings.json
```

Dependency direction: `Api → Infrastructure → Core`. Core depends on nothing.

`Class1.cs` files still exist in Core and Infrastructure (template leftovers).

## 3. Backend

### 3.1 Endpoints (files in `Genomix.Api/Endpoints/`)

| File | Known contents |
|---|---|
| `AuthEndpoints.cs` | `POST /auth/login { name }` (**no `/api` prefix**, confirmed). Empty name returns `400 { message: "Name is required" }`. Unknown name returns `404 { message: "User not found" }`. Success returns `{ userID, username }` only (case-insensitive match on `UserAccounts`). Class is `public static` |
| `ToolEndpoints.cs` | Group `/api/tools`. `GET` list exists (return shape described in a code comment). **New:** `POST /api/tools` installs a tool (see `CHANGES.md`) |
| `JobEndpoints.cs`, `FileEndpoints.cs`, `UserEndpoints.cs`, `ResourceEndpoints.cs` | Exist. Contents not provided *(unverified)* |

**There are no `/workflows` endpoints yet.** No `Workflow` entity exists in `Genomix.Core`.

### 3.2 Route prefix: confirmed inconsistent

- `AuthEndpoints` maps `/auth/login` directly, with no prefix.
- `ToolEndpoints` maps under `MapGroup("/api/tools")`.
- `frontend/src/api/client.ts` does **not** add a prefix. It calls `${BASE_URL}${path}` exactly as given.

So the frontend must pass `/auth/login` for login (as it does) but `/api/tools` for tools. The older docs' `api<Tool[]>('/tools')` would return 404. The other endpoint files (`Job`, `File`, `User`, `Resource`) have not been seen, so their prefixes are unknown. Decide on one convention (probably `/api/...` for everything) before adding workflow endpoints, and move auth if you choose that.

### 3.3 Workers (`Genomix.Api/Workers/`)

| File | Role |
|---|---|
| `IJobRunner.cs` | Abstraction for running a job |
| `DockerJobRunner.cs` | Registered as the singleton `IJobRunner` in `Program.cs` |
| `FakeJobRunner.cs` | Exists. Not registered in the code we have seen |
| `JobWorker.cs` | `AddHostedService<JobWorker>()`: background job processing |
| `ToolInstallWorker.cs` | **New.** Contains `ToolInstallQueue` (singleton) and `ToolInstallWorker` (hosted service). Pulls Docker images for newly registered tools |

### 3.4 `Program.cs` (known behavior)

- SQLite path pinned to `Genomix.Api/genomix.db` (`dbPath`). The connection string `Genomix` is used if present, otherwise `Data Source={dbPath}`. Migrations assembly is `Genomix.Infrastructure`.
- Registers `IJobRunner`→`DockerJobRunner`, `JobWorker`, `ToolInstallQueue`, `ToolInstallWorker`.
- CORS policy `frontend` allows `http://localhost:5173`.
- `UseHttpsRedirection()` runs only outside Development.
- Development only: seeds sample user/tool data (`Seeding/UserToolSeeder.cs`) and has a reset-flag early exit.
- Endpoint maps seen: `MapResourceEndpoints`, `MapAuthEndpoints`, `MapToolEndpoints` (others *(unverified)*).

### 3.5 Data model

- Entities: `Job`, `JobInput`, `JobOutput`, `FileRecord`, `Tool`, `UserAccount`. All exist now.
- Entity namespace in the diff is `Genomix.Core.Entities`. The DbSet for tools is **`db.Tool`** (singular), while the users DbSet is **`db.UserAccounts`** (plural, seen in `AuthEndpoints.cs`). DbSet naming is inconsistent, so check `DBContext.cs` before writing queries.
- `Tool` fields seen in code: `ToolID`, `Name`, `Description`, `ImageReference`, `ImageDigest`, `Status` (`InstallStatus`: `INSTALLING`, `INSTALLED`, `FAILED`), `InstalledAt`. The constructor now takes 7 arguments. The 4th (empty string) is likely `ImageDigest` and the last (`UtcNow`) likely a created timestamp *(unconfirmed, `Tool.cs` not seen)*.
- `Tool` still has **no** category, version, or input/output port definitions. The editor needs these.
- `FileRecord.ProducerID` is `Guid?` (confirmed by the merge notes).
- `UserAccount`: `UserID` (Guid), `Username` (unique). Admin test user: `admin`.
- Enums are stored as strings.

### 3.6 Migrations

All old migrations were squashed into **one** `InitialCreate` (`20261206110834_InitialCreate`) plus `GenomixDbContextModelSnapshot.cs`. After pulling, everyone must run `.\scripts\reset-dev-database.ps1` and type `RESET`. The tool-installation merge added no migration.

### 3.7 Known backend gaps

- `admin` may be defined both by a manual row and by a `HasData` seed. Status after the squash is unknown *(unverified)*. `UserToolSeeder.cs` also seeds users and tools in Development.
- Several items in the old "schema TODOs" list may or may not still apply (see `CHANGES.md`).

## 4. Frontend

### 4.1 Routes

| URL | Page | State |
|---|---|---|
| `/login` | `LoginPage` | Working, calls the backend |
| `/` | `HomePage` | Placeholder |
| `/workflows` | `WorkflowsIndexPage` | Static sample cards (`workflow-1`, `workflow-2`) |
| `/workflows/:workflowId` | `WorkflowEditorPage` | Working with mocked data |

`App.tsx` holds routes and `AuthProvider`. `RequireAuth` redirects logged-out users to `/login`. `AppShell` is the layout (Sidebar, collapsible SidePanel, `<Outlet/>`), and holds `activePanel: 'search' | 'workflows' | null`.

### 4.2 Actual folder structure (`frontend/src`)

```
api/client.ts
App.tsx, main.tsx, index.css
auth/ AuthProvider.tsx, context.ts, RequireAuth.tsx, useAuth.ts
components/ Sidebar/Sidebar.tsx, SidePanel/SidePanel.tsx
features/
  search/SearchPanel.tsx            (contents TBD)
  workflows/components/
    WorkflowListPanel.tsx           (static sample data)
    editor/
      dummyTools.ts, editor.css, EditorCanvas.tsx, EditorContext.ts,
      FilesPanel.tsx, formats.ts, InputSettingsPopup.tsx, mockStore.ts,
      RunPanel.tsx, ToolkitPanel.tsx, types.ts
      nodes/ InputDatasetNode.tsx, ToolNode.tsx
layouts/AppShell.tsx
pages/ HomePage.tsx, LoginPage.tsx
pages/workflows/ WorkflowEditorPage.tsx, WorkflowsIndexPage.tsx
```

Not in the tree yet: `hooks/`, `serialize.ts`, `types/tool.ts`, `features/tools/`, `features/workflows/api.ts`, `SidebarItem.tsx`, `WorkflowCard`, `WorkflowPreview`, `components/ui/`. These were planned in older docs.

### 4.3 Workflow editor (frontend only, mocked)

- `WorkflowEditorPage` owns all state (nodes, edges, files, outputs, toast), handles connect validation, save and fake run.
- **Input node:** one output port, settings pop-up (label, accepted formats, step annotation). Empty format list means "any". A temporary custom-extension field exists and is to be removed.
- **Tool node:** one or more input ports and output ports. Each output has a checkbox that decides whether it is returned.
- **Connection rules:** formats must overlap (empty = any), one connection per input port, no self-connection, no loops. Invalid connections show a red toast. If an Input node's formats change, now-invalid edges are removed. Edges can be removed by selecting and pressing Backspace/Delete, or by double-clicking.
- **Left column:** input file slots (one per Input node, with extension check) and output files after a run (download button).
- **Right column:** `ToolkitPanel` (searchable draggable tools) and `RunPanel`.
- **Fake run:** checks each Input has a file, each tool input is connected, and at least one output is ticked. Creates placeholder files named `{step}_{tool}_{port}.{format}`.
- **Save (mock):** JSON in `localStorage` key `genomix.mock.workflow.{id}`. A `*` marks unsaved changes, and the browser warns on leaving.
- Node data: Input `{ step, label, formats, annotation }`. Tool `{ step, toolId, checkedOutputs }`. Ports are not saved on the node, and come from the tool definition.

### 4.4 Frontend to backend: what is actually wired

| Frontend piece | Backend | Status |
|---|---|---|
| Login | `POST /auth/login` | Wired |
| `ToolkitPanel` | Tools list | **Not wired.** Uses `dummyTools.ts`. A `GET` tools endpoint now exists |
| Tool installation | `POST /api/tools` | **No UI.** Nothing in the frontend calls it |
| Workflow list, cards, editor load/save | `/workflows...` | **Not wired.** Endpoints and entity do not exist |
| Run Pipeline | `POST /workflows/{id}/run` | **Not wired.** Fake run |

All backend calls go through `frontend/src/api/client.ts`, confirmed behavior:

- `api<T>(path, init?)` fetches `${BASE_URL}${path}`. `BASE_URL` is `VITE_API_URL`, falling back to `http://localhost:5000`. That fallback differs from the documented API port `5222`, so without `frontend/.env.local` every call fails.
- It always sets `Content-Type: application/json`.
- A network failure throws `ApiError(0, 'Cannot reach the server')`. A non-OK response throws `ApiError(status, message)`, where `message` is the body's `message` field if present, otherwise the status text.
- It always parses the response as JSON on success. An empty body (for example `204 No Content` from a future `DELETE` or `PATCH`) will throw, so handle that before adding such endpoints.
- No prefix is added. See 3.2.

## current app structure using a tree algorithm in powershell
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
|-- merge_changes.diff
|-- README.md
|-- scripts
  |-- reset-dev-database.ps1

## 5. Running the app

| Terminal | Folder | Command | Address |
|---|---|---|---|
| API | solution folder | `dotnet run --project Genomix.Api --launch-profile http` | `http://localhost:5222` |
| Frontend | `frontend/` | `npm run dev` | `http://localhost:5173` |

- Start the API first. `frontend/.env.local` needs `VITE_API_URL=http://localhost:5222`.
- For the editor: `npm i @xyflow/react` in `frontend/`.
- **Docker must be running** for job execution and tool installation.
- Reset the dev database with `.\scripts\reset-dev-database.ps1`.
- `ERR_CONNECTION_REFUSED` in the browser usually means the API is not running.

## 6. Planned workflow design (not built)

- A `Workflows` table with the whole graph as one JSON column (`GraphJson`), plus `WorkflowID`, `UserID`, `Name`, `IsFavorite`, `Tags`, `SchemaVersion`, `CreatedAt`, `UpdatedAt`.
- Endpoints: `GET /workflows?search=`, `GET/PUT/PATCH/DELETE /workflows/{id}`, `POST /workflows`, `POST /workflows/{id}/run`.
- On save, the backend validates unique node ids, edges that point to real nodes, existing `toolId`s, compatible port types and no cycles.
- On run, it topologically sorts the graph and creates `Job`, `JobInput` and `JobOutput` rows. Runs should keep a snapshot of the graph.
- Note: the planned JSON in the older doc uses `dataType` per port, while the editor uses `formats: string[]`. Reconcile before building the backend.

## 7. Next steps (current)

1. Add category, version, and port definitions to `Tool` (columns or JSON), and expose them via the tools endpoint.
2. Replace `dummyTools.ts` with the tools endpoint.
3. Add a `Workflow` entity, a migration, and the workflow endpoints with validation.
4. Replace `mockStore.ts` and the static workflow lists with a shared hook on the real API.
5. Replace the fake run with real runs, and upload input files to the backend.
6. Add a UI for tool installation, and an install-status view (needs a way to read progress).
7. Tool parameter settings in the editor. Remove the custom-extension field.