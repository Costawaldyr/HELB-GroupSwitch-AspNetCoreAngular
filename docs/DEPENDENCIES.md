# Dependencies and Build Tools

Source: `backend/Directory.Build.props`, `backend/Directory.Packages.props`, every `backend/*/*.csproj`, and
`frontend/package.json`. Package versions are centrally managed
(`ManagePackageVersionsCentrally=true` in `Directory.Packages.props`): each `.csproj` references a package by
name only, and the actual version is pinned once, in one file. This document describes what is declared in
the repository, not necessarily the latest release of each package.

## Versions declared by this project

| Component | Declared value | Purpose |
| --- | --- | --- |
| .NET target framework | `net8.0` (`Directory.Build.props`) | Common target for all four backend projects |
| C# language version | `latest` (`Directory.Build.props`) | Compiler language-feature set |
| Nullable reference types | enabled (`Directory.Build.props`) | Compile-time null-safety across the solution |
| `Microsoft.EntityFrameworkCore.SqlServer` | `8.0.11` | EF Core provider for SQL Server / LocalDB |
| `Swashbuckle.AspNetCore` | `6.4.0` | OpenAPI generation and Swagger UI |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | `8.0.11` | JWT bearer authentication middleware |
| Angular (`@angular/core` and siblings) | `^21.2.0` | Frontend framework, standalone components |
| Angular CLI / build (`@angular/cli`, `@angular/build`) | `^21.2.29` | Build, serve, and test toolchain |
| TypeScript | `~5.9.2` | Frontend compiler |
| npm package manager | `npm@11.19.1` (`packageManager` field) | Pinned package manager for reproducible installs |

A "starter"-style grouping is not used on the .NET side — each NuGet package below is referenced
individually and does exactly the one job described, with no bundled sub-dependencies hidden behind a
broader umbrella package.

## Backend dependencies

| NuGet package | Project | Role |
| --- | --- | --- |
| `Microsoft.EntityFrameworkCore.SqlServer` | Data | EF Core provider targeting SQL Server / LocalDB |
| `Microsoft.Extensions.Logging.Console` | Data | Console logging available to EF Core design-time tooling |
| `Microsoft.Extensions.Configuration.FileExtensions` / `.Json` | Data | Read `appsettings.json` from `GroupSwitchDbContextFactory` (the `IDesignTimeDbContextFactory` used by `dotnet ef`, independent of the API's own host configuration) |
| `Microsoft.Extensions.Identity.Core` | Business | `IPasswordHasher<User>`, used for login verification and password hashing |
| `Microsoft.Playwright` | Business | Headless-browser automation driving the Hyperplanning scraper |
| `QuestPDF` | Business | PDF generation for the student export route |
| `Microsoft.EntityFrameworkCore.Design` | Api | Design-time EF Core tooling (`dotnet ef migrations`, `dotnet ef database update`) |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | Api | JWT bearer authentication scheme registered in `Program.cs` |
| `System.IdentityModel.Tokens.Jwt` | Api | Token creation and validation primitives used by `JwtTokenGenerator` |
| `Swashbuckle.AspNetCore` | Api | `/swagger` UI and the OpenAPI JSON document, Development environment only |

## Test dependencies

| NuGet package | Role |
| --- | --- |
| `Microsoft.NET.Test.Sdk` | Test host required by every xUnit project |
| `xunit`, `xunit.runner.visualstudio` | Test framework and runner |
| `Moq` | Mocking framework for unit tests |
| `coverlet.collector` | Code-coverage collection |
| `Microsoft.AspNetCore.Mvc.Testing` | `WebApplicationFactory`-based API integration tests (`GroupSwitchApiFactory`) |
| `Microsoft.EntityFrameworkCore.InMemory` | Non-relational unit tests only — it does not prove SQL Server-specific behavior (unique indexes, check constraints, cascade/restrict rules), so relational-constraint tests must run against a real SQL Server instance instead |

## Frontend dependencies

| npm package | Role |
| --- | --- |
| `@angular/core`, `common`, `compiler`, `forms`, `platform-browser`, `router` | Angular 21 framework, standalone components |
| `@microsoft/signalr` | Real-time client for `/hubs/notifications` |
| `lucide-angular` | Icon set used across the Student/Admin UI |
| `rxjs` | Reactive primitives Angular itself depends on |
| `tslib` | TypeScript helper runtime |

### Dev dependencies

| npm package | Role |
| --- | --- |
| `@angular/cli`, `@angular/build`, `@angular/compiler-cli` | Build, serve, and test toolchain |
| `typescript` | Compiler |
| `vitest` | Test runner invoked by `npm test` (`ng test`, Angular 21's default test builder) |
| `jsdom` | DOM environment the component tests run against under `vitest` |
| `prettier` | Code formatting |

## Build and restore

```powershell
# Backend, from backend/
dotnet restore backend.sln
dotnet build backend.sln
dotnet test backend.sln

# Frontend, from frontend/
npm install
npm run build
npm test
```

## Inspect resolved dependencies

```powershell
dotnet list backend.sln package
dotnet --list-sdks
npm list --depth=0
```

Use these to see what a package actually pulled in transitively, or to confirm the SDK version a fresh
machine has installed; no dependency audit was performed as part of writing this document.

## Common build and run issues

- **`dotnet ef` reports "No executable found matching command dotnet-ef"**, or the Angular app loads but
  every API call fails with a CORS error — both are configuration issues, not dependency issues; see
  [setup.md](setup.md) ("Database" for the EF Core CLI tool, "Configuration keys" for `Cors:AllowedOrigins`)
  for the exact commands and values.
- **The Hyperplanning import never progresses past "Running", or Playwright throws about a missing browser
  executable** — the `Microsoft.Playwright` NuGet package only provides the .NET driver; the actual browser
  binaries are a separate one-time install (the Playwright CLI's `install` command), not pulled in by
  `dotnet restore` alone.
- **`dotnet build` fails with a treat-warnings-as-errors failure that does not reproduce locally** —
  `Directory.Build.props` sets `TreatWarningsAsErrors` only for the `Release` configuration; building in
  `Debug` will not catch the same warnings as a `Release` build or the CI pipeline.
