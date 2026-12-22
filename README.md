# GroupSwitch

A prototype web application for managing students, pedagogical groups and change-request workflows
across study blocks, with an AI-assisted analysis step for the coordinator and real-time updates.
Built for the course project *GroupSwitch v1.1*.

> 📚 **Full technical documentation is in [`docs/`](./docs/README.md)** — API reference, data dictionary,
> UML/Merise diagrams, and a complete illustrated Word document. See in particular
> **[`docs/REQUIREMENTS.md`](./docs/REQUIREMENTS.md)**, which maps every requirement of the course
> specification to its actual implementation status, with file and test evidence for each one.

## Repository layout

```
GroupSwitch/
├── frontend/                  # Angular 21 application (standalone components)
└── backend/
    ├── GroupSwitch.Api/        # HTTP endpoints, DTOs, auth, SignalR hub
    ├── GroupSwitch.Business/   # Business rules (the authoritative layer)
    ├── GroupSwitch.Data/       # EF Core, entities, repositories
    └── GroupSwitch.Tests/      # xUnit + Moq tests
docs/                           # Technical documentation (see "Further documentation" below)
```

## Prerequisites

- .NET SDK 8.0 or later
- SQL Server LocalDB (installed with Visual Studio, or standalone)
- Node.js 18+ and npm
- (Optional, only for a real Hyperplanning import) Playwright browsers:
  `dotnet tool run playwright install` from `backend/GroupSwitch.Api` after the first build

## 1. Configure secrets (before the first run)

Secrets are never committed. Configure them with .NET user-secrets, from the repository root:

```powershell
dotnet user-secrets set "Jwt:Key" "<a long random string, at least 32 characters>" --project backend/GroupSwitch.Api
```

The JWT key is the only secret strictly required to start the API. Two more are optional:

```powershell
# Only if you want a real Groq AI analysis instead of the default simulated (Fake) mode
dotnet user-secrets set "Groq:ApiKey" "<your Groq key>" --project backend/GroupSwitch.Api
dotnet user-secrets set "Ai:Mode" "Groq" --project backend/GroupSwitch.Api

# Only if you want the API to create the first administrator account automatically on startup
dotnet user-secrets set "AdminSeed:Username" "admin" --project backend/GroupSwitch.Api
dotnet user-secrets set "AdminSeed:Password" "<a strong password>" --project backend/GroupSwitch.Api
dotnet user-secrets set "AdminSeed:FirstName" "Admin" --project backend/GroupSwitch.Api
dotnet user-secrets set "AdminSeed:LastName" "Account" --project backend/GroupSwitch.Api
```

Without `AdminSeed`, no administrator account exists until one is created directly in the database
(the application itself has no public "create the first admin" endpoint — by design, admin accounts
are never self-service).

## 2. Run the backend

```powershell
cd backend
dotnet restore backend.sln
dotnet build backend.sln
cd GroupSwitch.Api
dotnet ef database update   # creates/updates the GroupSwitchDb database on SQL Server LocalDB
dotnet run --launch-profile http
```

- API: `http://localhost:5254`
- Swagger UI: `http://localhost:5254/swagger`

The connection string (`backend/GroupSwitch.Api/appsettings.json`) targets
`(localdb)\MSSQLLocalDB`, database `GroupSwitchDb`, by default.

## 3. Run the frontend (in a second terminal)

```powershell
cd frontend
npm install
npm start
```

- Application: `http://localhost:4200`

## 4. First steps once both are running

1. Log in with the seeded admin account (see step 1), or create one directly in the database.
2. Import the sample data: `docs/samples/etudiants.csv`, `docs/samples/groupes.csv`,
   `docs/samples/affectations.csv` (Admin → import pages). The CSV format is documented in each
   repository file's header and in `docs/distribution.md`.
3. Generate an initial distribution, or inspect the imported assignments directly.
4. Create a change request as a student, and analyze it as the admin (needs `Ai:Mode = Groq` and a
   valid key to use the real provider; the default `Fake` mode simulates a response).

## 5. Run the automated tests

```powershell
dotnet test backend/GroupSwitch.Tests/GroupSwitch.Tests.csproj
```

```powershell
cd frontend
npm run build
npm test
```

## Architecture

Classic layered backend, one responsibility per project:

| Project | Responsibility |
| --- | --- |
| `GroupSwitch.Api` | HTTP endpoints, request validation, DTO mapping, JWT/SignalR wiring. No business rule lives here. |
| `GroupSwitch.Business` | All business rules: assignments, change requests, swap chains, distribution, timetable checks, AI analysis, scraping. |
| `GroupSwitch.Data` | EF Core entities, `GroupSwitchDbContext`, repositories. The only layer that talks SQL. |
| `GroupSwitch.Tests` | Unit tests (mocked repositories/services) and integration tests (`WebApplicationFactory`, in-memory/test server). |

The frontend is a separate Angular 21 application (standalone components, signals), talking to the
API over HTTP/JSON and to the SignalR hub for live updates. It never decides authorization — the
backend is the single source of truth for every permission check.

## Data model — multi-block assignments

A student can follow activities from several study blocks at once (e.g. mostly in block 3, but still
one course left from block 2). This is modeled with:

- `Student` — a person, linked to a `User` account.
- `StudyBlock` — one block of study (e.g. "IODA B1").
- `StudentGroup` — a group inside a block, with a maximum `Capacity`.
- `Assignment` — links a `Student` to a `StudentGroup` **for one `StudyBlock`**. A unique index on
  `(StudentId, StudyBlockId)` guarantees at most one active group per block, while allowing as many
  blocks as needed per student.
- `VirtualCategory` — an administrative tag (e.g. "working student", "reduced load"), never a real teaching group.
- `ChangeRequest` — a request to move one specific assignment to another group of the same block.

## Security — authentication, roles, authorization

- **Roles**: `Student` and `Admin` only. Every protected controller declares its policy at the class
  level; a project-wide fallback policy requires authentication by default, so a new controller
  cannot accidentally be left unprotected.
- **JWT**: signed with `Jwt:Key` (user-secrets), validated on every request for signature, issuer,
  audience and expiry, with no clock-skew tolerance. Tokens expire after `Jwt:ExpirationMinutes`
  (60 by default).
- **Passwords**: hashed with ASP.NET Core's `PasswordHasher<User>` (PBKDF2), never stored in clear
  text. Login failures return one generic message regardless of whether the username exists, and a
  precomputed fake hash equalizes the response time to avoid username enumeration by timing.
- **Rate limiting**: the login endpoint is limited to 5 attempts per minute per IP address.
- **Ownership, not just role**: a student's identity is always read from their JWT
  (`ClaimTypes.NameIdentifier`), never from a client-supplied id. Cancelling or reading another
  student's change request returns 404, not 403, so it never confirms that the resource exists.
- **SignalR**: the hub (`/hubs/notifications`) requires a valid JWT to connect; on connection, the
  server — never the client — assigns the connection to the `admins` group or to `student-{id}`
  based on the token's role claim.

### Rights matrix (server-enforced, from the actual `[Authorize]` policies)

| Route prefix | Policy | Who |
| --- | --- | --- |
| `api/auth/login` | none (public) | Anyone |
| `api/me/**` | `StudentOnly` | The authenticated student, for their own data only |
| `api/students`, `api/student-groups`, `api/blocks`, `api/categories`, `api/admins`, `api/change-requests`, `api/swaps`, `api/distribution`, `api/settings/ai`, `api/files/students` | `AdminOnly` | Administrator only |
| `api/change-requests/{id}/analysis`, `.../timetable-check`, `.../solutions` | `AdminOnly` | Administrator only (AI help, schedule check, solution search) |
| `api/hyperplanning/**` (read) | `AdminOrStudent` | Any authenticated user |
| `api/hyperplanning/**` (import actions) | `AdminOnly` | Administrator only |
| everything else | `FallbackPolicy` = authenticated | Any authenticated user |

This matrix is verified by automated tests, not only read from the code: see
`GroupSwitch.Tests/Api/*AuthorizationTests.cs` for 401 (no token), 403 (wrong role) and ownership
checks (one student acting on another's data).

## AI integration

The AI analyzes the free-text reason of a change request into a structured result (summary,
preferences, declared mandatory constraints, mentioned activities, points to verify, missing
information). It is Admin-only, never decides anything by itself, and its unavailability never
blocks ordinary request handling. Its structured output also feeds a solution search
(`GET /api/change-requests/{id}/solutions`): candidate groups and swap cycles are checked
deterministically against the real Hyperplanning timetable before being shown as compatible — the AI
never computes that check itself. Full details, configuration, data sent to the provider, failure
behavior and known limits: **`docs/ai-integration.md`**.

## Hyperplanning: scraping and conflict detection

A dedicated service (`GroupSwitch.Business/Scraping/`) drives a real headless browser (Microsoft
Playwright) against the configured Hyperplanning instance to retrieve schedules, isolated from every
business rule. The raw responses are classified and correlated to the requested group/week/year
before being converted into a stable internal model (`ParsedSession`, `WeekSchedule`). Missing or
unverified coverage is reported as *unknown*, never silently treated as "no conflict". Schedule
overlap detection itself runs entirely in deterministic C# (`TimetableOverlapRules`) — the AI never
takes part in it. Details: **`docs/timetable-check.md`**.

## SignalR — real-time updates

The hub `NotificationsHub` (`/hubs/notifications`) publishes `requestsChanged` (after a change
request is created, approved, rejected or involved in a swap) and a generic `dataChanged` event
(after any other successful write), always **after** the business operation has been persisted,
never before. The frontend (`core/realtime/realtime.service.ts`) subscribes, reconnects
automatically and refreshes only the data concerned, without a manual page reload.

## Chain swaps (3+ student exchanges)

When a student's requested group is full, the backend searches pending requests of the same block
for a closed cycle (A→B, B→C, C→A, ...) involving **three students or more**. A cycle is applied
atomically — every assignment moves, or none does — in a single `SaveChangesAsync`. Details:
**`docs/chain-swaps.md`**.

## Initial distribution

A deterministic, seeded initial distribution respects each group's capacity and balances students
across declared virtual categories before filling the rest at random (same seed → same result, so it
stays testable). Details: **`docs/distribution.md`**.

## CSV / PDF exports

Group exports (`GET /api/files/students/export/csv` and `.../export/pdf`, Admin only) include every
group of a block, even empty ones, with headcount, capacity and the student list. The CSV uses `;`
as separator, UTF-8 with a BOM (so accented names open correctly in Excel), and neutralizes any value
starting with `=`, `+`, `-` or `@` by prefixing it with `'`, so a tampered name can never execute as a
spreadsheet formula.

## Further documentation

**`docs/README.md`** is the full documentation index (start there) — API reference, data model, setup,
dependencies, diagrams, sample data, AI integration, Hyperplanning, swaps, distribution, the
course-requirements matrix, and the illustrated Word document. This section used to repeat that list by
hand; it now just points to it, so adding a doc only means updating `docs/README.md`.

## Screenshots

### Admin

**1. Login** — single login form for both roles; the backend decides Student vs. Admin from the JWT,
the frontend never self-assigns a role.
![Login page](docs/screenshots/01-login.jpg)

**2. Dashboard** — counts are computed on every load, not hardcoded: total students, pending requests,
detected swap cycles, and pending requests with a schedule overlap. The "Proposed swap cycle" panel and
per-block capacity cards come from the same backend data used elsewhere in the app.
![Dashboard](docs/screenshots/02-dashboard.jpg)

**3. Students list** — Camille Aerts, Arthur Claes, Sarah De Smet, Noah Dubois and Theo Hermans each
show two blocks: direct evidence that one student can hold assignments in several study blocks at the
same time (see "Data model" below).
![Students list](docs/screenshots/03-students.jpg)

**4. Change requests** — the 4 pending demo requests, each tied to one assignment in one block. The
Timetable and AI Summary columns are empty until an admin runs an analysis.
![Requests list](docs/screenshots/04-requests.jpg)

**5. Request detail — AI analysis** — the AI reads only the free-text reason (no student name or id)
and returns a structured result: summary, preferences, declared mandatory constraints, mentioned
activities, points to verify, missing information. It never approves anything and never computes a
conflict.
![Request detail — AI analysis](docs/screenshots/05-request-detail.jpg)

**5b. Request detail — timetable check and candidate solutions** — both computed deterministically in
C# (`TimetableOverlapRules`), independent of the AI call above. Here schedule coverage for the two
groups is incomplete, so the result is reported as "Unknown", never as "no conflict" — a missing or
stale import must never be read as conflict-free.
![Request detail — timetable check](docs/screenshots/05b-request-timetable-solutions.jpg)

**6. Chain swaps** — a closed cycle among 3 pending requests of the same block (Alice Jacobs → Noah
Dubois → Louis Maes → Alice Jacobs). The "Assignments before / after" table and the "Atomic
transaction: if one step fails, no assignment is modified" note describe the actual apply behavior.
![Swap cycle](docs/screenshots/06-swaps.jpg)

**7. Blocks & groups** — group capacities and current headcount for block IODA B1 (5 groups, 21
students, 150 total capacity). Admins manage blocks/groups and export CSV/PDF here.
![Blocks and groups](docs/screenshots/07-groups.jpg)

### Student

**8. Student dashboard** — the same student shown earlier (`waldyr`) sees only their own data: 2
current groups (IODA B3 and IODA B2), 1 pending request, and the week's imported classes. A student
cannot see other students' requests or assignments.
![Student dashboard](docs/screenshots/08-student-dashboard.jpg)

**9. New change request (student)** — a request always targets one assignment and a same-block
destination group; the form only offers groups from that block. The notice makes clear the AI may read
the reason but never decides.
![Student new request form](docs/screenshots/09-student-new-request.jpg)

## Known limits (honestly, for the demonstration)

- The AI's free-text `Preferences`/`MentionedActivities` are shown to the coordinator but never
  matched automatically to a specific course — that judgment call stays with the coordinator, by
  design (the AI must never decide a schedule conflict).
- `POST /api/swaps/apply` does not itself re-run the timetable check at application time; the check
  is available per request through `GET /api/change-requests/{id}/solutions`.
- No optimistic concurrency token on `Assignment`: two admins applying conflicting changes at the
  same moment are protected only by the revalidation done right before saving.
