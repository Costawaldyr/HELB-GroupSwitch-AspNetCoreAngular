# API endpoints

Source: every file in `backend/GroupSwitch.Api/Controllers/` (18 controllers, read in full). Authorization
column reports the actual `[Authorize]`/`[AllowAnonymous]` attribute found on the controller or action —
route guards in the frontend are not authorization and are not listed here. Status codes are the ones
present in the code (`ProducesResponseType` attributes and/or the `ActionResult` branches actually
returned), not a guess at what a framework might add.

Policies (`Security/Policies.cs`): `AdminOnly`, `StudentOnly`, `AdminOrStudent`, `Login` (rate-limit policy,
not an authorization policy). Unless stated otherwise, the fallback policy in `Program.cs` requires any
authenticated user.

## AuthController — `api/auth`

| Method & route | Request | Response | Auth | Status codes |
| --- | --- | --- | --- | --- |
| `POST api/auth/login` | `LoginRequest` | `LoginResponse` | `[AllowAnonymous]`, rate-limited (`Policies.Login`, 5/min/IP) | 200, 400 (model binding), 401 (`InvalidCredentialsException`), 429 |
| `GET api/auth/me` | — | `CurrentUserResponse` | `[Authorize]` (any authenticated user) | 200, 401 (missing claims) |

## MeController — `api/me`

Every action resolves the student from the JWT `NameIdentifier` claim (`FindCurrentStudentAsync`); no
route parameter carries a student id. Controller-level `[Authorize(Policy = Policies.StudentOnly)]`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/me/assignments` | — | `MyAssignmentResponse[]` | 200, 403 (no `Student` row for this user) |
| `GET api/me/study-blocks/{studyBlockId}/groups` | — | `MyGroupOptionResponse[]` | 200, 403 (no student, or student has no assignment in that block) |
| `GET api/me/requests` | — | `ChangeRequestResponse[]` | 200, 403 |
| `POST api/me/requests` | `CreateMyChangeRequestRequest` | `ChangeRequestResponse` | 201, 403 |
| `POST api/me/requests/{changeRequestId}/cancel` | — | — | 204, 403 |

`POST`/`cancel` both send a SignalR `requestsChanged` notification (`NotificationsHub`) to the `Admins`
group and to the student's own group after the change.

## AdminsController — `api/admins`

Controller-level `[Authorize(Policy = Policies.AdminOnly)]`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/admins/{id:guid}` | — | `UserResponse` | 200, 404 (`UserNotFoundException`) |
| `POST api/admins` | `CreateAdminRequest` | `UserResponse` | 201, 400 (model binding), 409 (`DuplicateValueException`) |
| `PUT api/admins/me` | `UpdateAdminRequest` | `UserResponse` | 200, 400, 409 — self-service only, id always taken from the JWT, never from the URL |
| `DELETE api/admins/me` | — | — | 204, 409 |

## StudentsController — `api/students`

Controller-level `AdminOnly`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/students` | query `StudentListQuery` | `PagedResponse<StudentResponse>` | 200 |
| `GET api/students/{id}` | — | `StudentResponse` | 200, 404 |
| `POST api/students` | `CreateStudentRequest` | `StudentResponse` | 201, 400, 409 |
| `PUT api/students/{id}` | `UpdateStudentRequest` | — | 204, 400, 404, 409 |
| `DELETE api/students/{id}` | — | — | 204, 404 |

## StudyBlocksController — `api/blocks`

Controller-level `AdminOnly`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/blocks` | — | `StudyBlockResponse[]` | 200 |
| `GET api/blocks/{id}` | — | `StudyBlockResponse` | 200, 404 |
| `POST api/blocks` | `StudyBlockRequest` | `StudyBlockResponse` | 201, 400, 409 |
| `PUT api/blocks/{id}` | `StudyBlockRequest` | — | 204, 404, 409 |
| `DELETE api/blocks/{id}` | — | — | 204, 404, 409 |

## StudentGroupsController — `api/student-groups`

Controller-level `AdminOnly`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/student-groups?studyBlockId=` | query `studyBlockId` | `StudentGroupResponse[]` | 200, 404 |
| `GET api/student-groups/{id}` | — | `StudentGroupResponse` | 200, 404 |
| `POST api/student-groups` | `CreateStudentGroupRequest` | `StudentGroupResponse` | 201, 400, 404, 409 |
| `PUT api/student-groups/{id}` | `UpdateStudentGroupRequest` | — | 204, 400, 404, 409 |
| `DELETE api/student-groups/{id}` | — | — | 204, 404, 409 |

## AssignmentsController — `api/students/{studentId}/assignments`

Controller-level `AdminOnly`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/students/{studentId}/assignments` | — | `AssignmentResponse[]` | 200, 404 |
| `PUT api/students/{studentId}/assignments/{studyBlockId}` | `UpdateAssignmentRequest` | — | 204, 400, 404, 409 |
| `DELETE api/students/{studentId}/assignments/{studyBlockId}` | — | — | 204, 404 |

## VirtualCategoriesController — `api/categories`

Controller-level `AdminOnly`. Virtual categories are administrative descriptors, not real assignments
(controller comment and `docs/distribution.md` agree).

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/categories` | — | `VirtualCategoryDetailResponse[]` | 200 |
| `POST api/categories` | `CreateVirtualCategoryRequest` | `VirtualCategoryDetailResponse` | 201, 400, 409 |
| `PUT api/categories/{id}` | `UpdateVirtualCategoryRequest` | — | 204, 404 |
| `DELETE api/categories/{id}` | — | — | 204, 404, 409 |
| `PUT api/students/{studentId}/categories` (mapped via `~/` route override, still inside `VirtualCategoriesController`) | `SetStudentCategoriesRequest` | — | 204, 404 |

## ChangeRequestsController — `api/change-requests`

Controller-level `AdminOnly` (this controller is the Admin-side change-request workflow; the student-side
one is `MeController`, see above).

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/change-requests` | — | `ChangeRequestResponse[]` (pending only) | 200 |
| `POST api/change-requests` | `CreateChangeRequestRequest` | `ChangeRequestResponse` | 201 |
| `GET api/change-requests/by-student/{studentId}` | — | `ChangeRequestResponse[]` | 200 |
| `POST api/change-requests/{changeRequestId}/approve` | — | — | 204 (no explicit `ProducesResponseType`, action returns `NoContent()`) |
| `POST api/change-requests/{changeRequestId}/reject` | — | — | 204 |

`Create`, `Approve` and `Reject` send a SignalR `requestsChanged` notification to `Admins` and to the
concerned student's group.

## RequestTimetableController — `api/change-requests/{changeRequestId}/timetable-check`

Controller-level `AdminOnly`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/change-requests/{changeRequestId}/timetable-check` | — | `RequestTimetableResponse` | 200 |

Read-only, computed deterministically in C# from imported Hyperplanning data — see `docs/timetable-check.md`.

## RequestAnalysisController — `api/change-requests/{changeRequestId}/analysis`

Controller-level `AdminOnly`. Students never reach this route — enforced server-side, not just hidden in
the frontend. See `docs/ai-integration.md`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `POST api/change-requests/{changeRequestId}/analysis` | — | `RequestAnalysisResponse` | 200, 404, 503 (`AiAnalysisUnavailableException`) |

## RequestSolutionsController — `api/change-requests/{changeRequestId}/solutions`

Controller-level `AdminOnly`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/change-requests/{changeRequestId}/solutions` | — | `CandidateSolutionsResponse` | 200, 404 |

Combines swap-cycle search and the deterministic timetable check with the AI analysis of the request's
reason, see `docs/ai-integration.md` ("Feeding the solution search").

## SwapsController — `api/swaps`

Controller-level `AdminOnly`. See `docs/chain-swaps.md`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/swaps/proposals` | — | `SwapProposalResponse[]` | 200 |
| `POST api/swaps/apply` | `ApplySwapRequest` (`{ changeRequestIds: int[] }`) | — | 204 |

`Apply` notifies, after the transaction commits, every student concerned by the cycle plus the `Admins`
group through `requestsChanged`.

## DistributionController — `api/distribution`

Controller-level `AdminOnly`. Rule-based only, never AI — see `docs/distribution.md`.

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `POST api/distribution/preview` | `PreviewDistributionRequest` (`{ studyBlockId, seed? }`) | `DistributionPlanResponse` | 200, 404 |
| `POST api/distribution/apply` | `ApplyDistributionRequest` (`{ studyBlockId, seed }`) | `DistributionPlanResponse` | 200, 404 |

## AiSettingsController — `api/settings/ai`

Controller-level `AdminOnly`. The API key is write-only: never returned in full. See
`docs/ai-integration.md` ("Admin settings").

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/settings/ai` | — | `AiSettingsResponse` | 200 |
| `PUT api/settings/ai` | `UpdateAiSettingsRequest` | `AiSettingsResponse` | 200, 400 |
| `DELETE api/settings/ai` | — | `AiSettingsResponse` | 200 |
| `POST api/settings/ai/test` | — | `AiConnectionTestResponse` | 200 (a failing provider still answers 200 with `success: false`) |

## HyperplanningController — `api/hyperplanning`

Controller-level `[Authorize(Policy = Policies.AdminOrStudent)]`; most actions narrow this to `AdminOnly`
at the action level. `GetGroups` is the only action left at the controller-level policy (readable by both
roles).

| Method & route | Request | Response | Auth | Status codes |
| --- | --- | --- | --- | --- |
| `POST api/hyperplanning/imports` | query `group?`, `firstWeek?`, `lastWeek?` | `ImportRunDto` | `AdminOnly` | 202, 400 (`UnknownGroupException`, `InvalidWeekRangeException`, blank group), 409 (`ImportAlreadyRunningException`) |
| `POST api/hyperplanning/imports/{id}/cancel` | — | — | `AdminOnly` | 202 (cancellation recorded), 404 (`ArgumentException`), 409 (not currently running) |
| `GET api/hyperplanning/imports/{id}` | — | `ImportDetailsDto` | `AdminOnly` | 200, 404 |
| `GET api/hyperplanning/imports` | — | `ImportRunDto[]` (latest 10) | `AdminOnly` | 200 |
| `GET api/hyperplanning/groups` | — | `string[]` (group names) | `AdminOrStudent` | 200 |

## SchedulesController — `api/schedules`

Controller-level `[Authorize]` (any authenticated user); per-request authorization is then enforced in code
(`CanReadGroupAsync`): an Admin can read any group, a Student only a group they are actually assigned to
(checked against persisted assignments, not the client-sent role).

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `GET api/schedules?group=&firstWeek=&lastWeek=` | query | `ScheduleDto` | 200, 400 (blank group, `InvalidWeekRangeException`), 403 (student not assigned to that group), 404 (`UnknownGroupException`) |

## StudentFilesController — `api/files`

Controller-level `AdminOnly`. CSV import size limit `5 MiB` (`MaximumImportBytes`); only `.csv` files are
accepted; export routes stream `byte[]` as a file response (no explicit `ProducesResponseType`, so only 200
is documented in the attributes — error handling for `BadRequest` on invalid import files is in code).

| Method & route | Request | Response | Status codes |
| --- | --- | --- | --- |
| `POST api/files/students/import` | multipart `.csv` file | `CsvImportReport` | 200, 400 (empty file or wrong extension) |
| `POST api/files/groups/import` | multipart `.csv` file | `CsvImportReport` | 200, 400 |
| `POST api/files/assignments/import` | multipart `.csv` file | `CsvImportReport` | 200, 400 |
| `GET api/files/students/export/csv?studyBlockId=&studentGroupId=` | query (both optional) | CSV file (`text/csv`) | 200 |
| `GET api/files/students/export/pdf?studyBlockId=&studentGroupId=` | query (both optional) | PDF file (`application/pdf`) | 200 |

CSV escaping/formula-injection neutralization and PDF pagination/accent handling are implemented in
`GroupSwitch.Business.FileManager` (not re-verified line-by-line here; see that project for the actual
escaping logic before relying on this claim for a security review).

## Not covered / limits

- DTO property-level detail (field names/types/validation attributes) is in `docs/data-dictionary.md` where
  it mirrors an entity, and is otherwise only named here (e.g. `CreateStudentRequest`), not fully expanded —
  expanding every DTO file was out of scope for this pass.
- `StudentFilesController`'s CSV/PDF export authorization was checked at the attribute level
  (`[Authorize(Policy = Policies.AdminOnly)]` on the whole controller) but the actual CSV escaping code was
  not opened in this pass.
- SignalR hub (`NotificationsHub`, mapped at `/hubs/notifications`) is referenced here because controllers
  call it, but its own group-management/authorization code was not inspected in this pass.
