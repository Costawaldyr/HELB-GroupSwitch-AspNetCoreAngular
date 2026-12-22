# GroupSwitch documentation index

Technical documentation for the GroupSwitch backend/frontend. Written from direct inspection of the
repository (controllers, entities, migrations, configuration), not from the external specification alone.

## Requirements compliance

- [`REQUIREMENTS.md`](./REQUIREMENTS.md) — every requirement of the course specification (sections 2–10),
  mapped to its actual implementation status with file/test evidence, including the gaps that are still
  open (not hidden).
- [`GroupSwitch_Documentation_Complete.docx`](./GroupSwitch_Documentation_Complete.docx) — the same
  technical content (architecture, authentication, endpoints, data model, errors, UML/Merise diagrams) as
  one illustrated Word document.

## Setup and architecture

- [`setup.md`](./setup.md) — prerequisites, database migration, backend/frontend run instructions,
  configuration keys (JWT, CORS, AI, Hyperplanning, admin seed), what `run.bat`/`run.sh` actually do.
- [`frontend.md`](./frontend.md) — Angular frontend setup, scripts, routes, code organization,
  authentication and SignalR synchronization.

## API

- [`api.md`](./api.md) — every controller in `GroupSwitch.Api/Controllers`: routes, request/response DTOs,
  authorization policy, observed HTTP status codes.
- [`API_GUIDE.md`](./API_GUIDE.md) — how to open and authenticate against Swagger UI, a complete manual
  walkthrough (login, create a block/groups/student, submit and approve a change request), and the HTTP
  status/error-payload reference; points to `api.md` for the endpoint-by-controller tables instead of
  repeating them.

## Data model

- [`data-dictionary.md`](./data-dictionary.md) — every EF Core entity and enum: columns, SQL types,
  nullability, primary/foreign keys, unique indexes, check constraints, delete behaviors. Inferred from
  entity mappings and migrations, not a live database inspection.
- [`DATABASE.md`](./DATABASE.md) — the practical companion to the data dictionary: how `GroupSwitchDb` is
  owned and created locally, the relationship map grouped by feature area, and how to inspect the schema
  with `sqlcmd`; points to `data-dictionary.md` for the column-by-column tables, delete behaviors and enums
  instead of repeating them.
- [`diagrams/class-diagram.drawio`](./diagrams/class-diagram.drawio) — UML class diagram of the main
  business entities (editable drawio XML).
- [`diagrams/mcd.drawio`](./diagrams/mcd.drawio) — Conceptual Data Model (MCD), entities/associations with
  Merise (min,max) cardinalities, no keys (editable drawio XML).
- [`diagrams/mld.drawio`](./diagrams/mld.drawio) — Logical Data Model (MLD) with Merise-style (min,max)
  cardinalities, derived from the EF Core model (editable drawio XML).
- [`diagrams/sequence-change-request.drawio`](./diagrams/sequence-change-request.drawio) — UML sequence
  diagram of the group change-request workflow: student request, optional AI analysis, deterministic
  timetable check, admin approval/rejection, SignalR notification (editable drawio XML).
- [`DIAGRAMS.md`](./DIAGRAMS.md) — the same architecture, workflows and entity relationships as inline
  Mermaid diagrams (system architecture, change-request lifecycle and sequence, atomic chain-swap apply,
  Hyperplanning import decision flow, two ER diagrams), readable directly in this file without opening
  drawio.

## Dependencies

- [`DEPENDENCIES.md`](./DEPENDENCIES.md) — every backend NuGet package and frontend npm package actually
  declared, by project and role, plus build/restore commands; points to [`setup.md`](./setup.md) for
  configuration-related issues (EF Core CLI tool, CORS) instead of repeating them.

## Feature notes (existing, unmodified by this pass)

- [`distribution.md`](./distribution.md) — initial rule-based distribution of students into groups
  (`api/distribution/preview`, `api/distribution/apply`).
- [`timetable-check.md`](./timetable-check.md) — deterministic timetable overlap check for a change
  request (`api/change-requests/{id}/timetable-check`).
- [`chain-swaps.md`](./chain-swaps.md) — chain/cycle swaps between pending requests of the same block
  (`api/swaps/*`).
- [`ai-integration.md`](./ai-integration.md) — AI analysis of change-request reasons, admin AI settings,
  and how the analysis feeds the candidate-solution search.

## Samples

- `samples/` — demo CSVs (`etudiants.csv`, `groupes.csv`, `affectations.csv`) and demo SQL scripts
  (`demo-swap-cycle.sql`, `demo-conflicts-and-swaps.sql`) referenced by the feature notes above.

## Not yet covered in this documentation pass

- No installation troubleshooting guide or maintenance/backup-restore guide exists yet in `docs/`.
- DTO field-level validation rules (beyond what mirrors an entity) are not expanded in `api.md`.
- The academic illustrated summary (5–6 pages) mentioned in project rules has not been produced in this
  pass.
- See `REQUIREMENTS.md`'s own "Known, named gaps" section for the specific, currently open gaps against
  the course specification (export-route authorization test, screenshots, frontend test depth).
