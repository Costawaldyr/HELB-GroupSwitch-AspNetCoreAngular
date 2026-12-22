# Data dictionary

**Inferred from EF Core entity mappings and migration files — not a live database inspection.** No
authorization was given to query the actual running database; every type, length, nullability, key, index
and delete behavior below comes from `backend/GroupSwitch.Data/Entities/*.cs` and
`backend/GroupSwitch.Data/Migrations/GroupSwitchDbContextModelSnapshot.cs` (the final cumulative model, SQL
Server provider, `Microsoft.EntityFrameworkCore` 8.0.11 annotation in the snapshot). Column SQL types are
EF Core's own `HasColumnType` output, not reverse-engineered from `sys.columns`.

## Users

Table `Users`. No foreign keys out.

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `Guid` | `uniqueidentifier` | no | primary key, generated client-side (`Guid.NewGuid()` default) |
| Username | `string` | `nvarchar(50)` | no | unique index |
| Email | `string` | `nvarchar(100)` | no | unique index |
| FirstName | `string` | `nvarchar(100)` | no | |
| LastName | `string` | `nvarchar(100)` | no | |
| PasswordHash | `string` | `nvarchar(256)` | no | written by `IPasswordHasher<User>` (ASP.NET Core Identity hasher), never the plaintext |
| Role | `UserRole` (enum: `Student = 0`, `Admin = 1`) | `int` | no | |

## Students

Table `Students`. FK → Users (`UserId`).

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| StudentNumber | `string` | `nvarchar(20)` | no | unique index |
| UserId (FK → Users.Id) | `Guid` | `uniqueidentifier` | no | unique index (one user ↔ at most one student), `ON DELETE RESTRICT` |

Navigation-only, not columns: `Assignments` (1,N), `VirtualCategories` (M,N via `StudentVirtualCategory`),
`ChangeRequests` (1,N).

## StudyBlocks

Table `StudyBlocks`. No foreign keys out.

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| Name | `string` | `nvarchar(50)` | no | unique index |

## StudentGroups

Table `StudentGroups`. FK → StudyBlocks (`StudyBlockId`, nullable).

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| Name | `string` | `nvarchar(100)` | no | unique together with `StudyBlockId` (filtered index, `WHERE StudyBlockId IS NOT NULL`) |
| Capacity | `int?` | `int` | yes | check constraint `CK_StudentGroups_Capacity_Positive`: `Capacity IS NULL OR Capacity > 0` |
| StudyBlockId (FK → StudyBlocks.Id) | `int?` | `int` | yes | `ON DELETE RESTRICT` |

A `StudentGroup` with `StudyBlockId = null` is allowed by the schema (comment in the entity: "Groups come
from Hyperplanning sub-groups ... and always belong to the block they were read in" — the nullable FK and
filtered unique index exist in the model regardless; no migration-level `NOT NULL` constraint was found).

## Assignments

Table `Assignments`. FK → Students, StudentGroups, StudyBlocks.

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| StudentId (FK → Students.Id) | `int` | `int` | no | index, `ON DELETE CASCADE` |
| StudentGroupId (FK → StudentGroups.Id) | `int` | `int` | no | index, `ON DELETE RESTRICT` |
| StudyBlockId (FK → StudyBlocks.Id) | `int` | `int` | no | index, `ON DELETE RESTRICT` |

Unique index on (`StudentId`, `StudyBlockId`): one assignment per student per block — this is the schema
basis for "a student can hold assignments in multiple blocks, but only one group per block".

## ChangeRequests

Table `ChangeRequests`. FK → Assignments, Students, StudentGroups (twice: `FromGroup`, `ToGroup`).

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| StudentId (FK → Students.Id) | `int` | `int` | no | index, `ON DELETE CASCADE` |
| AssignmentId (FK → Assignments.Id) | `int` | `int` | no | index, `ON DELETE RESTRICT` |
| FromGroupId (FK → StudentGroups.Id) | `int` | `int` | no | index, `ON DELETE RESTRICT` |
| ToGroupId (FK → StudentGroups.Id) | `int` | `int` | no | index, `ON DELETE RESTRICT` |
| Reason | `string` | `nvarchar(1000)` | no | free text, see `docs/ai-integration.md` for how it is used |
| Status | `ChangeRequestStatus` (enum: `Pending = 0`, `Approved = 1`, `Rejected = 2`, `Cancelled = 3`) | `int` | no | |
| CreatedAtUtc | `DateTime` | `datetime2` | no | |
| DecidedAtUtc | `DateTime?` | `datetime2` | yes | set on approval/rejection, still null while `Pending` |

No row-version/concurrency token column exists on `Assignments` or `ChangeRequests` — consistent with
`docs/chain-swaps.md`'s stated limit ("no row version on assignments").

## VirtualCategories

Table `VirtualCategories`. No foreign keys out; M,N with Students through `StudentVirtualCategory`.

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| Code | `string` | `nvarchar(20)` | no | unique index |
| Name | `string` | `nvarchar(100)` | no | |

### StudentVirtualCategory (join table, EF-generated, implicit many-to-many)

| Column | SQL type | Constraints |
| --- | --- | --- |
| StudentsId (FK → Students.Id) | `int` | part of composite PK, `ON DELETE CASCADE` |
| VirtualCategoriesId (FK → VirtualCategories.Id) | `int` | part of composite PK, index, `ON DELETE CASCADE` |

Virtual categories are administrative descriptors of a student, never a substitute for a real `Assignment`
(see `VirtualCategoriesController` comment and `docs/distribution.md`).

## Activities

Table `Activities`. No foreign keys out.

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| Title | `string` | `nvarchar(300)` | no | unique index |

## ScheduledSessions

Table `ScheduledSessions`. FK → Activities, StudyBlocks, StudentGroups (nullable).

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| WeekNumber | `int` | `int` | no | |
| AcademicYear | `string?` | `nvarchar(20)` | yes | |
| Start | `DateTime` | `datetime2` | no | composite index with `StudyBlockId` |
| End | `DateTime` | `datetime2` | no | |
| Room | `string` | `nvarchar(500)` | no | |
| Teacher | `string` | `nvarchar(500)` | no | |
| Remark | `string` | `nvarchar(500)` | no | |
| IsCancelled | `bool` | `bit` | no | cancelled sessions are ignored by the timetable overlap check, not deleted |
| StudyBlockId (FK → StudyBlocks.Id) | `int` | `int` | no | index (combined with `Start`), `ON DELETE CASCADE` |
| StudentGroupId (FK → StudentGroups.Id) | `int?` | `int` | yes | index; `null` means the session concerns the whole promotion, not one sub-group (comment in entity) |
| ActivityId (FK → Activities.Id) | `int` | `int` | no | index, `ON DELETE CASCADE` |

## ScheduleCoverages

Table `ScheduleCoverages`. FK → StudyBlocks.

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| StudyBlockId (FK → StudyBlocks.Id) | `int` | `int` | no | unique together with `AcademicYear` + `WeekNumber`, `ON DELETE CASCADE` |
| AcademicYear | `string` | `nvarchar(20)` | no | part of the unique index |
| WeekNumber | `int` | `int` | no | part of the unique index |
| LastVerifiedAtUtc | `DateTime` | `datetime2` | no | |
| SessionCount | `int` | `int` | no | a covered week with `SessionCount = 0` is a validated, complete, empty week — not "unknown" (see `docs/timetable-check.md`) |
| LastImportRunId | `int` | `int` | no | **not declared as a foreign key** in the snapshot (no `HasOne`/navigation to `ImportRun` found) — a plain integer reference, so referential integrity to `ImportRuns.Id` is not enforced by the database |

One row per (block, year, week) that has actually been retrieved and validated — absence of a row is
"unknown coverage", per the project's rule that missing data is never treated as conflict-free.

## ImportRuns

Table `ImportRuns`. No foreign keys out (see `ScheduleCoverages.LastImportRunId` note above — the reference
direction is informal only).

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| StartedAt | `DateTime` | `datetime2` | no | |
| FinishedAt | `DateTime?` | `datetime2` | yes | |
| Status | `ImportStatus` (enum: `Running`, `Finished`, `Failed`, `PartiallyCompleted`, `Cancelled`, `Interrupted`) | `int` | no | |
| GroupsImported | `int` | `int` | no | |
| SessionsImported | `int` | `int` | no | |
| RequestedGroupName | `string?` | `nvarchar(100)` | yes | |
| AcademicYear | `string?` | `nvarchar(20)` | yes | |
| FirstWeek | `int?` | `int` | yes | |
| LastWeek | `int?` | `int` | yes | |
| SuccessfulWeeks | `int` | `int` | no | |
| RejectedWeeks | `int` | `int` | no | |
| CancellationRequested | `bool` | `bit` | no | cooperative cancellation flag read by the import worker |

## ImportLogEntries

Table `ImportLogEntries`. FK → ImportRuns.

| Column | C# type | SQL type | Nullable | Constraints |
| --- | --- | --- | --- | --- |
| Id (PK) | `int` | `int` identity | no | |
| ImportRunId (FK → ImportRuns.Id) | `int` | `int` | no | index, `ON DELETE CASCADE` |
| Moment | `DateTime` | `datetime2` | no | |
| Level | `string` | `nvarchar(50)` | no | |
| Message | `string` | `nvarchar(500)` | no | |

## Delete-behavior summary (observed, `GroupSwitchDbContextModelSnapshot.cs`)

| Relationship | Behavior |
| --- | --- |
| Student → User | `Restrict` |
| Assignment → Student | `Cascade` |
| Assignment → StudentGroup | `Restrict` |
| Assignment → StudyBlock | `Restrict` |
| ChangeRequest → Student | `Cascade` |
| ChangeRequest → Assignment / FromGroup / ToGroup | `Restrict` |
| StudentGroup → StudyBlock | `Restrict` |
| ScheduledSession → Activity | `Cascade` |
| ScheduledSession → StudyBlock | `Cascade` |
| ScheduledSession → StudentGroup | not set in the snapshot (nullable FK, default EF behavior for an optional relationship is `ClientSetNull`/`Restrict` depending on provider conventions — not explicitly configured; treat as unconfirmed) |
| ScheduleCoverage → StudyBlock | `Cascade` |
| ImportLogEntry → ImportRun | `Cascade` |
| StudentVirtualCategory → Student / VirtualCategory | `Cascade` (both sides) |

Deleting a `Student` cascades their `Assignments` and `ChangeRequests`; deleting a `StudyBlock` or
`StudentGroup` that still has assignments is blocked (`Restrict`) rather than silently cascading — this
matches the project rule that editing/removing one assignment must not silently destroy unrelated data.
Deleting a `StudyBlock` cascades its `ScheduledSessions` and `ScheduleCoverages` (timetable data), which is
a real destructive path to be aware of operationally.

## Enums (full list observed)

- `GroupSwitch.Data.Entities.Enums.UserRole`: `Student = 0`, `Admin = 1`.
- `GroupSwitch.Data.Entities.Enums.ChangeRequestStatus`: `Pending = 0`, `Approved = 1`, `Rejected = 2`,
  `Cancelled = 3`.
- `GroupSwitch.Data.Enums.ImportStatus`: `Running`, `Finished`, `Failed`, `PartiallyCompleted`, `Cancelled`,
  `Interrupted` (no explicit numeric values in source — default sequential starting at 0).

Enum columns are persisted as `int` in the database; the API serializes them as strings
(`JsonStringEnumConverter` registered in `Program.cs`), so HTTP payloads show `"Pending"`, not `0`.

## Limits of this dictionary

- Types/lengths/keys/indexes/constraints come from the EF Core model snapshot, which is the final,
  cumulative state after all four migrations — it was not cross-checked migration-by-migration for
  historical intermediate states (e.g. a column added in one migration and altered in a later one is only
  shown here in its final form).
- `ScheduleCoverage.LastImportRunId` is a plain `int`, not an EF-mapped navigation/foreign key; whether a
  database-level `FOREIGN KEY` constraint exists outside of what EF generates was not checked against the
  raw migration `Up()` SQL calls for that specific column — only the final snapshot was read for that
  relationship. Treat it as "no FK enforced by the ORM"; a manually added SQL constraint outside of EF
  migrations, if any, would not appear in this document.
- No live database was queried (not authorized for this task); if migrations were applied with manual edits
  afterward, this document would not reflect that drift.
