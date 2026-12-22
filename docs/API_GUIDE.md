# API and Swagger Guide

## Open the interactive documentation

Start the backend and the database following the root [README](../README.md) ("Run the backend") or
[setup.md](setup.md) ("Run") — this guide assumes the API is already running with the `http` launch profile.

| API | Swagger UI | OpenAPI JSON |
| --- | --- | --- |
| GroupSwitch.Api | [http://localhost:5254/swagger](http://localhost:5254/swagger) | [http://localhost:5254/swagger/v1/swagger.json](http://localhost:5254/swagger/v1/swagger.json) |

Swagger UI is registered only when `ASPNETCORE_ENVIRONMENT=Development` (`Program.cs`, `app.UseSwagger()` /
`app.UseSwaggerUI()` guarded by `app.Environment.IsDevelopment()`), which is the default for the `http`
profile. It is not available in a Production build.

Swagger UI lists the operations generated from the actual controllers and DTOs. Expand an operation, select
**Try it out**, fill in the parameters or the JSON body, then select **Execute**. The response code and body
shown below the request are the real response from the running API against the real database, not a
simulation.

### Authenticating from Swagger UI

Every route except `POST api/auth/login` requires a JWT bearer token (see
[ai-integration.md](ai-integration.md) for what the AI-related routes additionally restrict, and the
authentication flow described in the technical documentation for the full detail of token issuance and
verification). To call a protected route from Swagger UI:

1. Execute `POST api/auth/login` with a valid `username`/`password` and copy the `token` field from the
   response body.
2. Select the **Authorize** button at the top of the page (padlock icon).
3. Paste the raw token value in the dialog, without typing `Bearer` yourself — Swagger UI adds that prefix
   automatically because the security scheme is declared as HTTP Bearer in `Program.cs`.
4. Select **Authorize**, then **Close**. Every subsequent request from the UI carries the
   `Authorization: Bearer <token>` header until the token expires (60 minutes) or the page is reloaded.

A token issued for a Student account returns 403 on every Admin-only route, and conversely, regardless of
what the Swagger document shows as available: the policy check happens on the server for every request (see
`Security/Policies.cs` and the `[Authorize(Policy = ...)]` attributes on each controller), not in the
Swagger UI itself.

## Endpoints by controller

The exhaustive, per-controller endpoint reference (every route, request/response DTO, exact status code and
authorization policy, across all 18 controllers) lives in [api.md](api.md); this guide does not repeat it.
The notes below cover what `api.md` does not: how to exercise those endpoints interactively through Swagger
UI, and a worked end-to-end scenario.

A few cross-cutting facts worth repeating here because they govern how you read the Swagger document itself:
all paths are relative to `http://localhost:5254`; the **Auth** values in `api.md` name the policy actually
declared in the code (`AdminOnly`, `StudentOnly`, `AdminOrStudent`, or an explicit
`[Authorize]`/`[AllowAnonymous]`); the fallback policy configured in `Program.cs` requires at minimum an
authenticated user on anything not explicitly marked otherwise.

## Complete manual scenario

This scenario exercises the full Admin/Student lifecycle of one group-change request. Run every step in
Swagger UI unless stated otherwise, re-authorizing (see above) each time the active account changes.

### 1. Log in as an Admin

Execute `POST /api/auth/login`:

```json
{
  "username": "<an existing Admin username>",
  "password": "<its password>"
}
```

Expect 200 and a body shaped like:

```json
{
  "token": "eyJhbGciOi...",
  "expiresAtUtc": "2026-12-22T15:00:00Z",
  "username": "<the same Admin username>",
  "firstName": "...",
  "lastName": "...",
  "role": "Admin"
}
```

Copy `token` and authorize Swagger UI with it (see above). Every request below until step 6 uses this Admin
session.

### 2. Create a study block

Execute `POST /api/blocks`:

```json
{ "name": "IODA B1" }
```

Expect 201 and copy the returned `id`.

### 3. Create two groups in that block

Execute `POST /api/student-groups` twice, replacing `studyBlockId` with the block's real id:

```json
{ "studyBlockId": 1, "name": "groupe 1", "capacity": 30 }
```

```json
{ "studyBlockId": 1, "name": "groupe 2", "capacity": 30 }
```

Expect 201 each time; copy both returned `id` values.

### 4. Create a student already assigned to the first group

Execute `POST /api/students`, replacing the `studyBlockId`/`studentGroupId` pair with the real ids from
steps 2 and 3:

```json
{
  "studentNumber": "E2026001",
  "username": "jdupont",
  "email": "jdupont@example.com",
  "firstName": "Jean",
  "lastName": "Dupont",
  "password": "ChangeMe123!",
  "assignments": [
    { "studyBlockId": 1, "studentGroupId": 1 }
  ]
}
```

Expect 201, `StudentResponse`, with one entry in `assignments`.

### 5. Verify the group's assigned count

Execute `GET /api/student-groups/{id}` for `groupe 1`. `assignedCount` should now read `1`.

### 6. Log in as the student

Execute `POST /api/auth/login` with the credentials from step 4 (`jdupont` / `ChangeMe123!`). Re-authorize
Swagger UI with the Student's token. Every request below until step 9 uses this Student session.

### 7. Submit a change request

Execute `POST /api/me/requests`:

```json
{
  "studyBlockId": 1,
  "targetGroupId": 2,
  "reason": "I need to move to the group that ends earlier because of a work schedule conflict."
}
```

Expect 201, `ChangeRequestResponse`, with `status` equal to `"Pending"`. Copy the returned `id`.

### 8. List the student's own requests

Execute `GET /api/me/requests`. The request from step 7 appears with the same id and status.

### 9. Switch back to the Admin session

Re-authorize Swagger UI with the Admin token from step 1 (login again first if it expired).

### 10. Review the pending request

Execute `GET /api/change-requests`. The request from step 7 is listed. Optionally execute
`GET /api/change-requests/{changeRequestId}/timetable-check` and
`GET /api/change-requests/{changeRequestId}/solutions` to read the deterministic conflict check and the
candidate solutions before deciding.

### 11. Approve the request

Execute `POST /api/change-requests/{changeRequestId}/approve` with no body. Expect 204.

### 12. Verify the assignment actually moved

Execute `GET /api/students/{studentId}/assignments` for the student from step 4. The entry for this study
block now points to `groupe 2`, not `groupe 1`. `GET /api/student-groups/{id}` for each group confirms
`assignedCount` moved accordingly.

To reject instead of approving, execute `POST /api/change-requests/{changeRequestId}/reject` at step 11; the
assignment is left untouched and the request's `status` becomes `"Rejected"`.

## HTTP status codes and error payloads

| Code | Meaning in this API |
| --- | --- |
| 200 | Successful read or update that returns a body |
| 201 | Successful creation |
| 202 | A Hyperplanning import was accepted and queued, not completed synchronously |
| 204 | Successful update, delete, approval/rejection, or cancellation with no response body |
| 400 | Invalid DTO (model validation), an invalid operation the business layer refused, or an invalid CSV |
| 401 | Missing, invalid, or expired JWT |
| 403 | Authenticated, but the policy or the server-side ownership check refused the action |
| 404 | A requested resource was not found |
| 409 | A conflicting business rule: duplicate value, capacity exceeded, nonempty block/group on delete, or an outdated/already-decided request |
| 429 | Login rate limit exceeded (more than 5 attempts per minute from the same IP) |
| 503 | The configured AI provider did not answer (analysis only; it never blocks the rest of the workflow) |
| 500 | Unhandled failure; read the server logs rather than assuming the request was well-formed |

A business exception produces this shape (`BusinessExceptionHandler`, every property serialized exactly as
shown, the unused ones included):

```json
{
  "type": null,
  "title": "A human-readable message describing the refused operation.",
  "status": 409,
  "detail": null,
  "instance": null
}
```

Model-validation failures (`[ApiController]`'s automatic 400) use ASP.NET Core's own
`ValidationProblemDetails` shape instead, with an `errors` object keyed by field name. An unmapped exception
type falls through to the framework's generic `AddProblemDetails()` handling and a 500 response with no
further detail; see the exception-to-status mapping in the technical documentation for the exhaustive list
of which exception produces which of the codes above.

## Optional: raw HTTP requests

The repository does not ship a `.http` file. The requests below are a convenience for a REST client that
reads one (the IntelliJ HTTP Client, the VS Code REST Client extension, or equivalent); they call the exact
same controllers as Swagger UI.

```http
### Log in
POST http://localhost:5254/api/auth/login
Content-Type: application/json

{
  "username": "<an existing Admin username>",
  "password": "<its password>"
}

### Create a study block (replace the token below with the one just received)
POST http://localhost:5254/api/blocks
Content-Type: application/json
Authorization: Bearer <token>

{ "name": "IODA B1" }

### Submit a change request as a Student
POST http://localhost:5254/api/me/requests
Content-Type: application/json
Authorization: Bearer <student-token>

{
  "studyBlockId": 1,
  "targetGroupId": 2,
  "reason": "I need to move to the group that ends earlier."
}

### Approve it as an Admin
POST http://localhost:5254/api/change-requests/1/approve
Authorization: Bearer <admin-token>
```
