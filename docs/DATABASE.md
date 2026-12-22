# Database

Source: `backend/GroupSwitch.Api/appsettings.json`, `backend/GroupSwitch.Data/Entities/*.cs`, and
`backend/GroupSwitch.Data/Migrations/GroupSwitchDbContextModelSnapshot.cs` (the final cumulative EF Core
model, SQL Server provider). Types, nullability, keys and delete behaviors below are inferred from this
model, not from a live database inspection — no authorization was given to query a running instance
directly. For the exhaustive, column-by-column version of every table, see
[data-dictionary.md](data-dictionary.md); this document is the practical companion: what the database is,
how to create it locally, and how the tables relate to each other.

## Database ownership

GroupSwitch is a single ASP.NET Core API backed by a single SQL Server database, `GroupSwitchDb`. There is
no microservices split and no per-feature database: `GroupSwitch.Api` is the only process that talks to it,
through one `GroupSwitchDbContext` registered in `GroupSwitch.Data` and injected via dependency injection —
never a second, competing context.

## Creating the local database

The connection string lives in `backend/GroupSwitch.Api/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=GroupSwitchDb;Trusted_Connection=True"
}
```

`Program.cs` registers `UseSqlServer(...)` only — no other EF Core provider, and no automatic
`Database.Migrate()` call at startup. The schema must be created or updated manually before the first run:

```powershell
dotnet ef database update --project GroupSwitch.Data --startup-project GroupSwitch.Api
```

(`dotnet tool install --global dotnet-ef` first if the tool is missing.) Any reachable SQL Server instance
works if the connection string is changed; LocalDB is only the default for local development. Migrations
present in `backend/GroupSwitch.Data/Migrations/`: `InitialUsers`, `InitialCreate`, `StudentGroupsPerBlock`,
`HyperplanningBlocksAndSubGroups` — applied in that order, cumulatively.

Identity columns (`int IDENTITY`) can have gaps once rows are deleted; code and manual testing should always
use the id a create response actually returned, never an assumed sequential number.

## Entity relationships

The column-by-column table for every entity (type, nullability, keys, constraints), the full delete-behavior
summary, and the enum list are maintained once, in [data-dictionary.md](data-dictionary.md), not repeated
here. What follows is the relationship map grouped by feature area, for orientation before opening that file.

- **Identity and ownership** — `Users` (no FK out) and `Students` (FK → `Users.UserId`, unique, `RESTRICT`): a
  `Student` is always a `User`; the reverse is not true. Deleting a `User` that still has a `Students` row is
  blocked, not cascaded.
- **Study structure and assignments** — `StudyBlocks` (no FK out) → `StudentGroups` (FK → `StudyBlocks`,
  nullable, `RESTRICT`) → `Assignments` (FK → `Students` `CASCADE`, → `StudentGroups`/`StudyBlocks`
  `RESTRICT`). A unique index on `Assignments` (`StudentId`, `StudyBlockId`) is the schema-level basis for "a
  student can hold assignments in several blocks, but only one group inside each block".
- **Change requests and swaps** — `ChangeRequests` (FK → `Assignments`, `Students` `CASCADE`, and twice into
  `StudentGroups` as `FromGroup`/`ToGroup`, `RESTRICT`). No row-version/concurrency column exists on
  `Assignments` or `ChangeRequests`: approval and swap application re-read `Assignment.StudentGroupId` and
  compare it against `FromGroupId` at the moment of the decision instead, to detect a request that became
  stale because the assignment moved in the meantime (see [DIAGRAMS.md](DIAGRAMS.md) for the exact sequence).
  A swap cycle updates every `Assignment` and every `ChangeRequest` involved inside one `SaveChanges` call —
  one database transaction, so every assignment in the cycle moves or none does; see
  [chain-swaps.md](chain-swaps.md). `VirtualCategories` is a separate many-to-many with `Students` through the
  EF-generated `StudentVirtualCategory` join table (both sides `CASCADE`); it is an administrative label, never
  a substitute for a real `Assignment` row.
- **Hyperplanning import and schedule** — `Activities` (no FK out) → `ScheduledSessions` (FK → `Activities`,
  `StudyBlocks` `CASCADE`, nullable `StudentGroups`: `null` means the session concerns the whole promotion,
  not one sub-group). `ScheduleCoverages` (FK → `StudyBlocks` `CASCADE`, unique on block + year + week) is one
  row per (block, year, week) actually retrieved and validated; the absence of a row for a given week is
  "unknown coverage", never treated as conflict-free (see [timetable-check.md](timetable-check.md)). Its
  `LastImportRunId` column is a plain integer, **not** declared as a foreign key in the EF model. `ImportRuns`
  (no FK out) owns `ImportLogEntries` (FK → `ImportRuns`, `CASCADE`). A failed or rejected week never deletes
  an already-persisted week's sessions for the same group: each accepted week replaces only its own exact
  (group, year, week) scope (`ReplaceWeekAsync`); three consecutively failed groups abort the whole run as
  `Failed` rather than continuing silently (`HyperplanningImportService.ConsecutiveFailedGroupsLimit`, see
  [DIAGRAMS.md](DIAGRAMS.md)).

Two destructive paths worth knowing before deleting data: deleting a `Student` cascades their `Assignments`
and `ChangeRequests`; deleting a `StudyBlock` cascades its `ScheduledSessions` and `ScheduleCoverages`. In
contrast, deleting a `StudyBlock` or `StudentGroup` that still has assignments is blocked (`RESTRICT`), not
silently cascaded — matching the rule that editing or removing one assignment must never silently destroy
unrelated data. See [data-dictionary.md](data-dictionary.md) for the complete delete-behavior table and the
full enum list (`UserRole`, `ChangeRequestStatus`, `ImportStatus`); all three are stored as `int` and
serialized by the API as their name (`JsonStringEnumConverter` in `Program.cs`), so a response shows
`"Pending"`, never `0`.

## Inspecting the schema

With `sqlcmd` (or SQL Server Object Explorer in Visual Studio / Azure Data Studio, pointed at the same
instance):

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -d GroupSwitchDb -Q "SELECT name FROM sys.tables ORDER BY name;"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d GroupSwitchDb -Q "EXEC sp_columns Students;"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d GroupSwitchDb -Q "SELECT TOP 20 * FROM Assignments;"
```

## Limits of this document

- Everything above is inferred from the EF Core model snapshot (the final, cumulative state after all four
  migrations), not from a live database query — no authorization was given to inspect a running instance
  directly in this pass. If migrations were ever applied with a manual, out-of-band schema edit afterward,
  this document would not reflect that drift.
- `ScheduleCoverage.LastImportRunId` is confirmed as a plain column with no EF-level foreign key; whether a
  database-level `FOREIGN KEY` constraint exists outside of what EF generated was not checked against the
  raw migration SQL for that specific column.
- See [data-dictionary.md](data-dictionary.md) for the exhaustive version of every table, including the C#
  type alongside the SQL type for each column, and for the same limits stated in more detail.
