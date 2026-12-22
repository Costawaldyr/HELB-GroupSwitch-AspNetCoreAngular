# AI integration: analysis of change-request reasons

Status labels: **implemented** (code exists and is covered by tests), **not implemented** (described in the specification, absent from the code).

## Purpose and limits

The AI helps the coordinator (Admin role) read the free-text reason of a change request.
It turns the text into a structured analysis. It never approves or rejects a request, never computes
capacity or timetable conflicts, never changes an assignment, and has no chatbot interface.
Students have no access to it: the route is `AdminOnly`, enforced by the backend.

## Where the code is

| Layer | Path | Role |
| --- | --- | --- |
| Business | `Business/AI/Interfaces/IRequestAnalyzer.cs` | Contract every provider implements |
| Business | `Business/AI/Interfaces/IRequestAnalysisService.cs`, `Services/RequestAnalysisService.cs` | Use case: loads the request, sends **only its reason** to the analyzer |
| Business | `Business/AI/Models/RequestAnalysis.cs` | Structured result |
| Business | `Business/AI/Services/RequestAnalysisParser.cs` | Validates, bounds and normalizes any provider JSON |
| Business | `Business/AI/Providers/Groq/*` | Groq adapter, options, options validator |
| Business | `Business/AI/Providers/Fake/FakeRequestAnalyzer.cs` | Deterministic provider (default, tests, degraded mode) |
| Business | `Business/AI/Exceptions/AiAnalysisUnavailableException.cs` | Single failure type (mapped to HTTP 503) |
| Api | `Controllers/RequestAnalysisController.cs` | `POST api/change-requests/{id}/analysis`, Admin only |
| Api | `Dto/ChangeRequests/RequestAnalysisResponse.cs` | HTTP shape |
| Api | `Extensions/AiServiceCollectionExtensions.cs` | Chooses the provider from `Ai:Mode` |
| Api | `ErrorHandling/BusinessExceptionHandler.cs` | `AiAnalysisUnavailableException` -> 503 |
| Frontend | `features/requests/request-detail/*`, `core/requests/change-requests.service.ts` | "AI analysis" card on the request page |
| Business | `Business/Requests/Interfaces/ISolutionSearchService.cs`, `Services/SolutionSearchService.cs`, `Models/CandidateSolution.cs` | Solution search informed by the analysis (see "Feeding the solution search" below) |
| Api | `Controllers/RequestSolutionsController.cs` | `GET api/change-requests/{id}/solutions`, Admin only |
| Tests | `GroupSwitch.Tests/AI/*`, `Api/RequestAnalysisAuthorizationTests.cs`, `Requests/SolutionSearchServiceTests.cs` | See below |

## Output format (implemented)

```json
{
  "summary": "string",
  "preferences": ["wished but not declared mandatory"],
  "mandatoryConstraints": ["explicitly required by the student"],
  "mentionedActivities": ["courses named in the text"],
  "pointsToVerify": ["facts the system should check"],
  "missingInformation": ["ambiguities, e.g. is a wish negotiable"]
}
```

`RequestAnalysisParser` rejects anything that is not valid JSON or has no summary, trims every value,
drops empty items, keeps at most 5 items per list and 300 characters per text. The model output is treated as untrusted
data; the frontend prints it as text (Angular escapes it).

## Configuration

| Setting | Default | Meaning |
| --- | --- | --- |
| `Ai:Mode` | `Fake` | `Fake` (no key, simulated analysis) or `Groq` |
| `Groq:BaseUrl` | `https://api.groq.com/openai/v1/` | Must be https and end with `/` |
| `Groq:Model` | `openai/gpt-oss-20b` | Chat model; JSON object mode is requested |
| `Groq:TimeoutSeconds` | `20` | HTTP timeout |
| `Groq:ApiKey` | none | **Secret**: never in Git |

Enable Groq on a developer machine (key created in the Groq console):

```powershell
dotnet user-secrets set "Groq:ApiKey" "<your key>" --project backend/GroupSwitch.Api
dotnet user-secrets set "Ai:Mode" "Groq" --project backend/GroupSwitch.Api
```

In Groq mode the options are validated at startup (`ValidateOnStart`): without a key the API refuses to start
with an explicit message. Restart the API after changing a secret.

## Data sent to the provider

Only the free-text `Reason` (at most 1000 characters). No student name, number, identifier, group name or assignment.
The request goes from the backend; the frontend never holds a key.

## Failure behavior

Network error, timeout, HTTP error, 429, empty or malformed answer: the adapter throws
`AiAnalysisUnavailableException` with a fixed, safe message (provider details are only logged, never returned).
The API answers 503 with that message. Approving, rejecting and listing requests do not depend on the AI.

## Tests (executed: `dotnet test backend/GroupSwitch.Tests/GroupSwitch.Tests.csproj`)

- Parser: valid JSON, malformed or incomplete JSON, bounds on lists and texts.
- Groq adapter with a stub HTTP handler (no network): valid answer, request content, malformed answer, empty envelope, 429, network failure.
- Options validator: missing key, invalid base address.
- Service: only the reason is sent, fake provider, provider failure leaves the request untouched.
- API: 401 without token, 403 for a student, 404 for an unknown request.

No test calls Groq. A real call to Groq has to be checked by hand with a key (not covered by automated tests).

## Feeding the solution search (implemented)

`GET /api/change-requests/{id}/solutions` (`RequestSolutionsController`, `SolutionSearchService`) searches candidate
solutions for one change request: its own target group, and any swap cycle (`ISwapService`) that satisfies it. Each
candidate's moves are checked against the student's real timetable with the existing deterministic
`ITimetableCheckService` — the same service used by the "Timetable check" page, never the AI. The request's AI
analysis is fetched alongside (`IRequestAnalysisService`) and returned next to the candidates, so the coordinator sees
both together.

What this uses from the analysis, precisely: whether `MandatoryConstraints` is non-empty changes only the wording of
the explanation shown for a candidate (it states that a declared mandatory constraint was checked against real data
before the candidate was shown as compatible). A candidate is **never** presented as compatible unless its
`TimetableCheckStatus` is `NoOverlap` — this is true whether or not a mandatory constraint was declared, matching the
specification's rule that an imperative constraint must be verified deterministically before a solution is called
compatible. The service does **not** attempt to match the free-text `MentionedActivities`/`Preferences` to specific
courses or groups: that would require guessing meaning from unstructured text, which is exactly the kind of judgment
the specification reserves for the coordinator (and forbids the AI from deciding). The AI being unavailable never
blocks this search (`AiAnalysisAvailable: false`, candidates are still returned).

## Not implemented

The analysis is not stored (no database column, no migration): it is recomputed on each call. Candidates do not yet
re-check group capacity at search time (capacity is enforced again, authoritatively, when a solution is actually
approved or applied). The free-text `Preferences`/`MentionedActivities` are shown to the coordinator but never
matched automatically to a course or a schedule slot.

## Limits

Groq free-tier rate limits were not confirmed; a 429 is reported to the coordinator as "busy".
The model may misread a text: the coordinator remains the decision maker.

## Admin settings (provider, model, API key)

An administrator can change the provider (Fake or Groq), the model and the API key from the frontend (Settings page, admin only).
The change applies immediately, without restarting the API: `ConfiguredRequestAnalyzer` reads the settings at each call.

- **Order of precedence**: settings saved by the admin, then configuration (`Ai:Mode`, `Groq:Model`, `Groq:ApiKey` from appsettings, user-secrets or environment).
- **Storage**: one file outside the repository, `%LOCALAPPDATA%\GroupSwitch\ai-settings.bin` (override with `Ai:SettingsPath`), encrypted with
  ASP.NET Core Data Protection (`EncryptedFileAiSettingsStore`). Written atomically (temp file then move).
  If the key ring is lost or the file is unreadable, a warning is logged, the configured values apply and the admin saves again.
- **The key is write-only**: the API returns only a masked form (`gsk_…abcd`) and where it comes from (`Stored` or `Configuration`);
  it is never logged. A key coming from configuration is never copied into the file.
- **Validation** (`AiSettingsService`): model name pattern, no spaces/quotes/angle brackets in the key, a Groq key must start with `gsk_`, Groq needs a key.
- **Routes** (`AiSettingsController`, `AdminOnly`): `GET/PUT/DELETE /api/settings/ai`, `POST /api/settings/ai/test` (a failing provider answers 200 with `success: false`).
- **Tests**: `AiSettingsServiceTests`, `EncryptedFileAiSettingsStoreTests`, `AiSettingsAuthorizationTests`.
- **Limits**: Data Protection keys are stored in the user profile by default; on another machine or user the file cannot be decrypted. No audit log of who changed the settings.
