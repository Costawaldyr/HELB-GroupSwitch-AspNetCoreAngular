# Architecture and Workflow Diagrams

Source: `backend/GroupSwitch.Api/Program.cs`, `backend/GroupSwitch.Business/Requests/Services/ChangeRequestService.cs`,
`backend/GroupSwitch.Business/Swaps/Services/SwapService.cs`,
`backend/GroupSwitch.Business/Scraping/Services/HyperplanningImportService.cs`, and
`backend/GroupSwitch.Api/Hubs/NotificationsHub.cs`. These diagrams show the actual source and the intended
successful path for each workflow; failure branches are shown only where the service code itself has an
explicit check for them. Editable, full-detail versions of the class diagram and the Merise models also
exist as drawio files in [`diagrams/`](diagrams/) (`class-diagram.drawio`, `mcd.drawio`, `mld.drawio`,
`sequence-change-request.drawio`); the Mermaid diagrams below are the same information kept readable
directly in this file.

## System architecture

```mermaid
flowchart TD
    StudentBrowser["Student browser"] -->|HTTP + JWT| Angular["Angular 21 frontend"]
    AdminBrowser["Admin browser"] -->|HTTP + JWT| Angular
    Angular -->|"HTTP/JSON, Authorization: Bearer"| Api["GroupSwitch.Api"]
    Angular <-->|"WebSocket, /hubs/notifications"| Hub["NotificationsHub"]
    Api --> Business["GroupSwitch.Business"]
    Business --> Data["GroupSwitch.Data (EF Core)"]
    Data --> Db[("SQL Server LocalDB: GroupSwitchDb")]
    Business -->|"Playwright scraping"| Hyperplanning["Hyperplanning timetable portal"]
    Business -->|"change-request reason text only"| Ai["AI provider (Groq or Fake, Admin workflow only)"]
    Api --> Hub
```

The AI provider only ever receives the free-text reason of one change request to analyze; it has no access
to the database, to assignments, or to approval decisions, and conflict detection never calls it — see
[ai-integration.md](ai-integration.md). `NotificationsHub` only tells connected clients that something
changed (`requestsChanged`, `dataChanged`); clients then reload the affected data through the normal REST
API, they never receive the actual payload over the socket.

## Change-request lifecycle

```mermaid
stateDiagram-v2
    [*] --> Pending: student submits a request
    Pending --> Approved: admin approves (assignment still at FromGroup)
    Pending --> Rejected: admin rejects
    Pending --> Cancelled: student cancels their own pending request
    Approved --> [*]
    Rejected --> [*]
    Cancelled --> [*]
```

`Approved`, `Rejected` and `Cancelled` are terminal: `ChangeRequestService` rejects any further decision on a
request that is not `Pending` (`ChangeRequestAlreadyDecidedException`), enforced on the server, not only
hidden from the Admin UI once a decision has been made.

## Submit and approve a change request: sequence

```mermaid
sequenceDiagram
    participant S as Student (Angular)
    participant A as Admin (Angular)
    participant Api as GroupSwitch.Api
    participant Svc as ChangeRequestService
    participant Hub as NotificationsHub
    participant Db as SQL Server

    S->>Api: POST /api/me/requests {studyBlockId, targetGroupId, reason}
    Api->>Svc: CreateAsync(studentId from JWT, ...)
    Svc->>Db: find the current Assignment for (student, block)
    Svc->>Db: find the target StudentGroup, check it belongs to the block
    Svc->>Db: check there is no other Pending request for this (student, block)
    Svc->>Db: insert ChangeRequest (Status = Pending)
    Api->>Hub: requestsChanged (admins group, student's own group)
    Api-->>S: 201 ChangeRequestResponse

    A->>Api: GET /api/change-requests/{id}/timetable-check
    Api-->>A: deterministic conflict result (or Unknown if coverage is missing)
    A->>Api: POST /api/change-requests/{id}/analysis (optional)
    Api-->>A: AI summary/preferences/constraints, or 503 (never blocks the rest)
    A->>Api: POST /api/change-requests/{id}/approve

    Api->>Svc: ApproveAsync(id)
    Svc->>Db: reload the ChangeRequest, re-check Assignment.StudentGroupId == FromGroupId
    alt assignment unchanged since the request was created
        Svc->>Db: update Assignment.StudentGroupId = ToGroupId
        Svc->>Db: Status = Approved, DecidedAtUtc = now
        Api->>Hub: requestsChanged (admins group, student's group)
        Api-->>A: 204
    else the assignment moved in the meantime
        Svc-->>Api: ChangeRequestOutdatedException
        Api-->>A: 409 Conflict
    end
```

## Chain swap: atomic apply

```mermaid
sequenceDiagram
    participant A as Admin (Angular)
    participant Api as GroupSwitch.Api
    participant Svc as SwapService
    participant Finder as SwapCycleFinder
    participant Db as SQL Server

    A->>Api: GET /api/swaps/proposals
    Api->>Svc: FindProposalsAsync()
    Svc->>Db: load every Pending request with its assignment details
    Svc->>Finder: FindCycles(pendingRequests)
    Finder-->>Svc: closed cycles of 3 or more requests
    Svc-->>Api: SwapProposal[]
    Api-->>A: 200

    A->>Api: POST /api/swaps/apply {changeRequestIds}
    Api->>Svc: ApplyAsync(ids)
    Svc->>Svc: reject duplicate ids, require at least 3 distinct requests
    Svc->>Db: reload the requests by id
    Svc->>Svc: re-check each request is still Pending and its assignment still at FromGroup
    Svc->>Finder: IsClosedCycle(requests)
    alt still a valid, unbroken cycle, same study block
        loop each request in the cycle
            Svc->>Svc: Assignment.StudentGroupId = ToGroupId; Status = Approved
        end
        Svc->>Db: SaveChangesAsync (one transaction: every assignment moves, or none does)
        Api->>Hub: requestsChanged (admins group, every student's group)
        Api-->>A: 204
    else the cycle is broken, stale, or already decided
        Svc-->>Api: InvalidSwapProposalException or ChangeRequestAlreadyDecidedException
        Api-->>A: 400 or 409
    end
```

## Hyperplanning import: decision flow

```mermaid
flowchart TD
    Start(["POST /api/hyperplanning/imports"]) --> Running{"An import already Running?"}
    Running -->|yes| Conflict["409 ImportAlreadyRunningException"]
    Running -->|no| Queue["Create ImportRun, Status = Running; 202 Accepted"]
    Queue --> Worker["Background worker starts RunAsync"]
    Worker --> Scrape["Playwright scrapes the next group/week"]
    Scrape --> Assess{"WeekAssessmentService: accepted?"}
    Assess -->|accepted| Replace["ReplaceWeekAsync: upsert sessions for this exact group/year/week only"]
    Assess -->|rejected| Log["Log the rejection, RejectedWeeks++"]
    Replace --> Streak{"3 consecutive fully-failed groups?"}
    Log --> Streak
    Streak -->|yes| Fail["Status = Failed, stop early"]
    Streak -->|no| Cancelled{"Cancellation requested?"}
    Cancelled -->|yes| Interrupted["Status = Cancelled, stop"]
    Cancelled -->|no| More{"More groups/weeks left?"}
    More -->|yes| Scrape
    More -->|no| Finish{"SuccessfulWeeks == 0?"}
    Finish -->|yes| Failed2["Status = Failed"]
    Finish -->|no| Partial{"RejectedWeeks == 0?"}
    Partial -->|yes| Done["Status = Finished"]
    Partial -->|no| PartialDone["Status = PartiallyCompleted"]
```

A rejected or missing week never deletes an already-persisted week's sessions for the same group: every
accepted week replaces only its own exact scope. Absence of a `ScheduleCoverage` row for a given week is
"unknown", never treated as conflict-free by the timetable check; see
[timetable-check.md](timetable-check.md).

## Database relationships

### Core entities

```mermaid
erDiagram
    USERS ||--o| STUDENTS : "is (optionally)"
    STUDENTS ||--o{ ASSIGNMENTS : "holds"
    STUDENTS ||--o{ CHANGE_REQUESTS : "submits"
    STUDENTS }o--o{ VIRTUAL_CATEGORIES : "described by"
    STUDY_BLOCKS ||--o{ STUDENT_GROUPS : "contains"
    STUDY_BLOCKS ||--o{ ASSIGNMENTS : "scopes"
    STUDENT_GROUPS ||--o{ ASSIGNMENTS : "receives"
    ASSIGNMENTS ||--o{ CHANGE_REQUESTS : "is the subject of"
    STUDENT_GROUPS ||--o{ CHANGE_REQUESTS : "is the FromGroup/ToGroup of"

    USERS {
        uniqueidentifier Id PK
        nvarchar Username UK
        nvarchar Email UK
        int Role
    }
    STUDENTS {
        int Id PK
        nvarchar StudentNumber UK
        uniqueidentifier UserId FK
    }
    STUDY_BLOCKS {
        int Id PK
        nvarchar Name UK
    }
    STUDENT_GROUPS {
        int Id PK
        nvarchar Name
        int Capacity
        int StudyBlockId FK
    }
    ASSIGNMENTS {
        int Id PK
        int StudentId FK
        int StudentGroupId FK
        int StudyBlockId FK
    }
    CHANGE_REQUESTS {
        int Id PK
        int StudentId FK
        int AssignmentId FK
        int FromGroupId FK
        int ToGroupId FK
        int Status
    }
    VIRTUAL_CATEGORIES {
        int Id PK
        nvarchar Code UK
        nvarchar Name
    }
```

A unique index on `ASSIGNMENTS (StudentId, StudyBlockId)` enforces one assignment per student per block at
the database level, independently of any application-level check — a student can still hold several
assignments across different blocks.

### Hyperplanning import entities

```mermaid
erDiagram
    STUDY_BLOCKS ||--o{ SCHEDULED_SESSIONS : "scopes"
    STUDY_BLOCKS ||--o{ SCHEDULE_COVERAGES : "scopes"
    STUDENT_GROUPS ||--o{ SCHEDULED_SESSIONS : "optionally scopes"
    ACTIVITIES ||--o{ SCHEDULED_SESSIONS : "is the subject of"
    IMPORT_RUNS ||--o{ IMPORT_LOG_ENTRIES : "writes"

    SCHEDULED_SESSIONS {
        int Id PK
        int StudyBlockId FK
        int StudentGroupId FK "nullable: whole promotion"
        int ActivityId FK
        bit IsCancelled
    }
    SCHEDULE_COVERAGES {
        int Id PK
        int StudyBlockId FK
        nvarchar AcademicYear
        int WeekNumber
        int SessionCount
        int LastImportRunId "not a real FK"
    }
    ACTIVITIES {
        int Id PK
        nvarchar Title UK
    }
    IMPORT_RUNS {
        int Id PK
        int Status
        int SuccessfulWeeks
        int RejectedWeeks
    }
    IMPORT_LOG_ENTRIES {
        int Id PK
        int ImportRunId FK
        nvarchar Level
        nvarchar Message
    }
```

`ScheduleCoverage.LastImportRunId` is a plain integer column, not an EF-mapped foreign key: the link to
`ImportRuns` is informal and not enforced by the database. See [DATABASE.md](DATABASE.md) for the complete
column-by-column reference these diagrams summarize.
