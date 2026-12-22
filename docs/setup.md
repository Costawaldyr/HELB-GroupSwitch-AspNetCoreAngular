# Setup

Observed from the repository on branch `feat/groupswitch-v1.1`: `backend/GroupSwitch.Api/Program.cs`,
`backend/GroupSwitch.Api/appsettings.json`, `backend/GroupSwitch.Api/Properties/launchSettings.json`,
`frontend/package.json`, `run.bat`, `run.sh`.

## Prerequisites

- .NET 8 SDK (solution targets `net8.0` projects, `backend/backend.sln`).
- SQL Server LocalDB (connection string in `appsettings.json` points to `(localdb)\MSSQLLocalDB`). Any
  reachable SQL Server instance works if you change the connection string; no other provider is registered
  (`Program.cs` calls `options.UseSqlServer(...)` only).
- Node.js and npm compatible with Angular CLI 21 (`frontend/package.json` pins `@angular/cli: ^21.2.29` and
  declares `"packageManager": "npm@11.19.1"`). No `engines` field and no `.nvmrc` are present in the
  repository, so no exact Node version is enforced by the project itself; use a current LTS Node that
  supports npm 11.

## Backend

From `backend/`:

```powershell
dotnet restore backend.sln
```

### Database

`Program.cs` does **not** call `Database.Migrate()` or any automatic migration step at startup — only
`AddDbContext<GroupSwitchDbContext>` is registered. The database must be created/updated manually with the
EF Core CLI tool before the first run:

```powershell
dotnet ef database update --project GroupSwitch.Data --startup-project GroupSwitch.Api
```

(or `dotnet tool install --global dotnet-ef` first if the tool is not installed). Migrations present in
`backend/GroupSwitch.Data/Migrations/`: `InitialUsers`, `InitialCreate`, `StudentGroupsPerBlock`,
`HyperplanningBlocksAndSubGroups`.

### Run

```powershell
cd GroupSwitch.Api
dotnet run --launch-profile http
```

`launchSettings.json` defines the `http` profile on `http://localhost:5254`, environment
`ASPNETCORE_ENVIRONMENT=Development`, opening `swagger` in the browser (Swagger UI is only enabled in the
Development environment, see `Program.cs`). An `IIS Express` profile also exists.

### Configuration keys (`appsettings.json` / `appsettings.Development.json` / user secrets / environment)

| Key | Present in `appsettings.json`? | Notes |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | yes, LocalDB | change for another SQL Server instance |
| `Jwt:Key` | **not present** | required by `JwtSettings.Validate()` (at least 32 bytes UTF-8); must be supplied via user secrets or environment, or `Program.cs` throws at startup |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpirationMinutes` | yes | `GroupSwitch.Api`, `GroupSwitch.Frontend`, `60` |
| `Cors:AllowedOrigins` | yes, `["http://localhost:4200"]` | `Program.cs` builds the `Frontend` CORS policy from this array; GET/POST/PUT/DELETE, `Content-Type`/`Authorization`/SignalR headers, credentials allowed |
| `Ai:Mode` | yes, `Fake` | `Fake` or `Groq`, see `docs/ai-integration.md` |
| `Groq:ApiKey` | **not present** | secret, never commit; set via user secrets (`dotnet user-secrets set "Groq:ApiKey" "..."`) or environment variable, required only when `Ai:Mode=Groq` |
| `Groq:BaseUrl`, `Groq:Model`, `Groq:TimeoutSeconds` | yes | defaults shown in `appsettings.json` |
| `Hyperplanning:*` | yes | target URL, academic year, first Monday, week range, scraper timeout/delay/headless flag — see `backend/GroupSwitch.Business/Scraping` |
| `AdminSeed:*` (`Username`, `Password`, `Email`, `FirstName`, `LastName`) | **not present** in either appsettings file | optional section read by `Program.cs`; if the section is absent, `AdminSeeder.SeedAsync` is skipped entirely — no admin account exists until one is created some other way. If set, `Password` must be at least 12 characters (`AdminSeedSettings.MinimumPasswordLength`). Supply through user secrets or environment, not a committed file. |

Set a development secret example:

```powershell
dotnet user-secrets set "Jwt:Key" "<at least 32 random bytes, base64 or plain text>" --project GroupSwitch.Api
dotnet user-secrets set "AdminSeed:Username" "admin" --project GroupSwitch.Api
dotnet user-secrets set "AdminSeed:Password" "a-password-of-12-chars-or-more" --project GroupSwitch.Api
dotnet user-secrets set "AdminSeed:Email" "admin@example.test" --project GroupSwitch.Api
dotnet user-secrets set "AdminSeed:FirstName" "Admin" --project GroupSwitch.Api
dotnet user-secrets set "AdminSeed:LastName" "Account" --project GroupSwitch.Api
```

Without `AdminSeed:*` configured and without an existing admin row, nothing in `Program.cs` creates the
first admin — this gap was observed in the code, not inferred from documentation outside the repository.

### Rate limiting and security headers

`Program.cs` registers a fixed-window rate limiter on `POST api/auth/login` (5 requests/minute per client
IP, `Policies.Login`), adds `X-Content-Type-Options: nosniff` and `X-Frame-Options: DENY` to every response,
and enforces `app.UseHttpsRedirection()`.

## Frontend

From `frontend/`:

```powershell
npm install
npm start
```

`npm start` runs `ng serve` (see `frontend/package.json`), default Angular dev server port `4200`, matching
the CORS origin configured on the backend. `npm run build` runs `ng build`; `npm test` runs `ng test`
(Vitest is a declared dev dependency, actual test runner wiring is in Angular's build config, not inspected
here).

## Convenience scripts (`run.bat`, `run.sh`)

Both scripts, read as-is from the repository root:

- `run.bat` (Windows): if `backend/GroupSwitch.Api/obj/project.assets.json` does not exist, runs
  `dotnet restore backend.sln` first; opens a new console window running
  `dotnet run --launch-profile http` from `backend/GroupSwitch.Api` (port 5254). Separately, if
  `frontend/node_modules` does not exist, runs `npm install` first; opens a second console window running
  `npm start` from `frontend/` (port 4200). Each window stays open for logs; stop with Ctrl+C in each.
- `run.sh` (Linux/macOS/WSL): same conditional restore/install logic. Starts the backend with
  `dotnet run --launch-profile http &` in the background, then runs `npm start` for the frontend in the
  foreground of the same terminal. Stop the frontend with Ctrl+C; stop the backend with
  `pkill -f GroupSwitch.Api` as the script itself documents, or by closing the terminal.

Neither script runs `dotnet ef database update` or seeds the admin account — the database and the first
admin must be prepared separately as described above. This was verified by reading both scripts in full;
it is not an assumption.

## Authorization model (for context, see `docs/api.md` for routes)

Three policies are registered in `Program.cs`/`Security/Policies.cs`: `AdminOnly`, `StudentOnly`,
`AdminOrStudent`, each mapped to the `Admin`/`Student` role claims from the JWT
(`Security/Roles.cs`/`Data/Entities/Enums/UserRole.cs`). The authorization fallback policy requires an
authenticated user for every endpoint that has no explicit `[Authorize]`/`[AllowAnonymous]` attribute.
