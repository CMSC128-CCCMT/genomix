# Genomix: Changes and README Corrections

Covers everything discussed so far, newest first. Part 1 is the change history. Part 2 lists README content that looks outdated. Part 3 lists unknowns to check.

---

# Part 1: Change history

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

## 2. Frontend update: connection removal (Dec 7, 2026, 5:38 am)

Connections can be removed by selecting one and pressing Backspace/Delete, or by double-clicking it.

## 3. Frontend: workflow editor added, mocked (Dec 7, 2026)

React Flow editor at `/workflows/:workflowId`, working entirely in the browser:

- Dummy tools (`dummyTools.ts`), save to `localStorage`, fake run.
- Input and Tool nodes, format-based connection rules, input and output file panels.
- Files moved under `features/workflows/components/editor/` (the Dec 7, 8:20 pm structure).
- Full description is in `APP_CONTEXT.md` section 4.3.

## 4. Merge: login frontend + job runner (Dec 2026)

- `Program.cs` kept both sides: HEAD's `dbPath` pinning, plus `IJobRunner`/`DockerJobRunner` and `JobWorker`. The incoming unconditional `UseHttpsRedirection()` was dropped, because HEAD runs it only outside Development.
- `GenomixDbContextModelSnapshot.cs`: kept the `ProducedFiles` relationship **without** `.IsRequired()`, because `ProducerID` is `Guid?`.
- **Migrations squashed** into one `InitialCreate`. The old chain failed because the two branches generated migrations from different snapshots (`SeedAdminAccount` dropped `CommandBody`, `AlignJobDatabaseDefaults` failed with `no such column "CommandBody"`, and some rebuilds used old singular table names).
- **Breaking:** everyone must stop the backend, pull, then run `.\scripts\reset-dev-database.ps1` and type `RESET`. Anyone with unpushed migrations must delete only their own migration files before merging, then regenerate them after.
- Prevention: after merging migration changes, run `dotnet build` and the reset script before pushing. The second person to merge regenerates their migration. Never resolve snapshot conflicts by guessing.

## 5. Structure changes between snapshots

| Snapshot | Notable changes |
|---|---|
| Dec 5, 6:04 pm → Dec 6, 3:17 pm | Added frontend `api/`, `auth/`, `components/`, `features/`, `layouts/`, `pages/`. Backend `ResourceEndpoints.cs` replaced by `AuthEndpoints.cs`. Added migration `SeedAdminAccount` |
| Dec 6, 3:17 pm → Dec 6, 9:53 pm | Added `.vscode/`, `backend_commands.txt`, `scripts/reset-dev-database.ps1`. Added endpoints `File`, `Job`, `Resource`, `Tool`, `User`. Added `Seeding/UserToolSeeder.cs` and `Workers/` (`DockerJobRunner`, `FakeJobRunner`, `IJobRunner`, `JobWorker`). Added `DBExtensions.cs`. Migrations squashed to `20261206110834_InitialCreate` |
| Dec 6, 9:53 pm → Dec 7, 8:20 pm | Added the `features/workflows/components/editor/` files and `pages/workflows/WorkflowEditorPage.tsx`. Backend unchanged |

---

# Part 2: README content that looks outdated

Ordered by README section. "Why" gives the evidence.

| README section | Says | Now | Why |
|---|---|---|---|
| DB guide §3, "Create the database" | Run `database update` after cloning and after pulling new migrations | Still true, but after the squash you should run `.\scripts\reset-dev-database.ps1` instead (type `RESET`) | Merge notes |
| DB guide §2, §6 | Entities in `Genomix.Core/Entities/` | Structure listings show entities directly in `Genomix.Core/`. The diff shows namespace `Genomix.Core.Entities` | Folder vs namespace mismatch. Pick one and document it |
| DB guide §5 | DbSets are `Jobs`, `Files`, `JobInputs`. Example `db.Jobs` | Tool DbSet is `db.Tool` (singular) | Diff |
| DB guide §5, §8 | Table names like `Tools` | The squash note mentions old singular table names as a problem, so the current names are unclear | Check the snapshot |
| DB guide §2, §9, §12 | Context is `GenomixDbContext` in a `Migrations/` folder with several migrations | Class is `GenomixDbContext` in `DBContext.cs`, with one `InitialCreate` | Structure listing, merge notes |
| DB guide §13 "Known schema TODOs" | `Tool`, `UserAccount`, `JobOutput` entities don't exist | They exist | Structure listings |
| DB guide §13 | `FileRecord.ProducerID` should be `Guid?` | Done | Merge notes |
| DB guide §13 | Other items: `Checksum` type, `Size` type, nullable `StartedAt`/`FinishedAt`/`ExitCode`, `ContainerID` type, `JobStatus.FAILED`, `InputName` vs `slot_name` | **Unknown.** Entity files not provided | Verify each against the code |
| DB guide §4 | `UseSqlite($"Data Source={dbPath}")` | Connection string `Genomix` is used first, with `dbPath` as the fallback | Merge notes |
| Frontend §1, §3 | `auth/AuthContext.tsx` | Real files: `AuthProvider.tsx`, `context.ts`, `useAuth.ts`, `RequireAuth.tsx` | Structure listings |
| Frontend §3 | Editor under `features/workflows/editor/`, `hooks/`, `api.ts`, `serialize.ts`, `SidebarItem.tsx`, `WorkflowCard`, `WorkflowPreview`, `types/tool.ts`, `components/ui/` | Editor is under `features/workflows/components/editor/`. The rest are not created yet. `serialize` lives in `mockStore.ts` for now | Dec 7, 8:20 pm listing |
| Frontend §4 and §3 ("Saving a workflow") | Describes a built system | **Design only.** No `Workflow` entity or endpoints exist | Structure listings |
| Frontend §4.2 | Ports as `{ id, label, dataType }` | The editor uses `{ id, label, formats: string[] }` | Editor doc |
| Frontend §4.2 | Node `data` holds `label`, `category`, `toolVersion`, `params` | Editor stores Input `{ step, label, formats, annotation }` and Tool `{ step, toolId, checkedOutputs }` | Editor doc |
| Integration §1 and "File Maps" §1 | `WorkflowsIndexPage` "Static sample cards", `HomePage` placeholder, "3 nav items" | Still true for the first two. Sidebar also has an avatar that logs out | File Maps table |
| Integration §1 | `GET /tools`, `GET /workflows`, etc. | Real tools route is `/api/tools`. Login is `/auth/login` (no prefix, confirmed). Workflow routes don't exist. `client.ts` adds no prefix, so `/tools` would 404 | Diff, `AuthEndpoints.cs`, `client.ts` |
| Integration §1, "Login request path" | Login returns "the user" | Returns only `{ userID, username }`. Also returns `400 Name is required` for an empty name | `AuthEndpoints.cs` |
| "Running the App" / `.env.local` | `VITE_API_URL=http://localhost:5222` | Still needed: `client.ts` falls back to `http://localhost:5000`, which does not match the API port | `client.ts` |
| "Adding a new API call", rules | "Components never call fetch directly… error messages become `ApiError.message`" | Still accurate. Add: no `/api` prefix is added, and an empty success body (204) throws | `client.ts` |
| "Running the App" | API + frontend | Also needs Docker running, and `npm i @xyflow/react` for the editor | Workers, editor doc |
| "Status (updated)" | Done: login, shell, CORS, static lists. Placeholder: HomePage, Search | Now also: job runner and worker, tools endpoint, tool install, mocked editor | This file, `APP_CONTEXT.md` |
| "Adding a new API call" | Example creates `ToolEndpoints.cs` with `GET /tools`, `public static`, `db.Tools` | The real file is `internal static`, group `/api/tools`, uses `db.Tool`, and already has a GET | Diff |
| "Adding a new API call" | `getTools = () => api<Tool[]>('/tools')` in `features/tools/` | Check the real prefix in `client.ts`. The folder does not exist yet | Structure |
| "Next steps" #1 | Build `GET /tools` | The endpoint exists. The remaining work is exposing category, version, and ports, then calling it from the frontend | Diff |
| "Next steps" #2–4 | Workflow entity, list, editor, save | Editor exists (mock). Entity and endpoints still pending | Editor doc |
| "Known TODOs" | `admin` defined twice (manual row + `HasData`) | After the squash, status unknown. `UserToolSeeder` also seeds | Check `DBContext.cs` and the seeder |
| Frontend template section (top of README) | Vite template text | Boilerplate. The README should be project-specific | Not wrong, just unneeded |
| Merge note | "see commands above" | `backend_commands.txt` seems to hold them. Verify | Structure listing |

---

# Part 3: Things to verify

1. ~~Does `client.ts` add `/api`, and did `AuthEndpoints` move to `/api/auth`?~~ **Resolved:** neither. Auth is `/auth/login`, tools are `/api/tools`, and the client adds nothing. Still to decide: one prefix convention for all endpoints.
1a. New: `DbSet` names are inconsistent (`db.Tool` singular, `db.UserAccounts` plural). Check `DBContext.cs` and the table names in the snapshot.
1b. New: `client.ts` throws on empty success bodies. Fix before adding `PATCH`/`DELETE` endpoints that return 204.
1c. New: `BASE_URL` fallback is port 5000, but the API runs on 5222.
2. Meaning of the `Tool` constructor's 4th and 7th arguments. Does `Tool.cs` have a created timestamp?
3. Does `GET /api/tools/{id}` exist, for the `Location` header?
4. Are `Status`, `ImageDigest`, `InstalledAt` already in the snapshot? Run `has-pending-model-changes`.
5. Is Docker.DotNet referenced in `Genomix.Api.csproj`?
6. Is the `admin` seed still duplicated?
7. Which of the remaining schema TODOs (Checksum, Size, nullable Job fields, `ContainerID`, `JobStatus.FAILED`, `InputName`) are fixed?
8. What do `JobEndpoints`, `FileEndpoints`, `UserEndpoints` and `ResourceEndpoints` expose? Is `FakeJobRunner` ever used?
9. Does the install worker mark tools `FAILED` on shutdown? Test by stopping the API mid-pull.