# Taskflow

Project management system: projects with statuses, tasks inside them, later shared projects with roles, live updates, document upload and document Q&A.

- Backend: ASP.NET Core Web API, .NET 10, EF Core 10, PostgreSQL (Npgsql)
- Frontend: Angular, not built yet. It will live in `taskflow-web/`, next to `Taskflow.Api/`

## README

`README.md` is the public description. For how the app behaves today, trust the code, then this file, then the README.

- Update it in the same PR when an endpoint, status value, setup step or roadmap item changes.
- List a feature as done only once it works.

## Workflow

1. Agree the design and its main trade-off before building a feature.
2. Split the work into small steps that can be built and tested on their own.
3. Reproduce a bug with a failing test before fixing it.
4. In reviews, report correctness first, then security, performance and style.

## Git

Commits are made by the maintainer. AI assistants must not run `git add`, `commit`, `push`, `merge`, `rebase`, `reset`, `checkout`, `restore` or `stash`. Read-only commands are fine.
Commit messages are short and imperative, e.g. `Add JWT login endpoint`.

### Branches and CI

- One branch per feature or fix, then a pull request into `main`. Never work directly on `main`.
- GitHub Actions (`.github/workflows/ci.yml`) restores, builds and tests on every pull request and every push to `main`. Merge only when it passes.
- Run the same build, tests and format check locally before committing.
- New test projects must be added to `Taskflow.slnx`, or CI won't run them.

## Commands

Run from the repo root:

```bash
dotnet build Taskflow.slnx
dotnet test Taskflow.slnx
dotnet format Taskflow.slnx   # CI fails if the code isn't formatted
dotnet run --project Taskflow.Api --launch-profile https   # https://localhost:7190, http://localhost:5130
dotnet ef migrations add <Name> --project Taskflow.Api
dotnet ef database update --project Taskflow.Api
```

- Swagger UI and the OpenAPI document (Development only): `https://localhost:7190/swagger` and `/openapi/v1.json`. Open Swagger UI over `https`, because requests from the `http` page are redirected and the browser blocks them.
- Manual requests: `Taskflow.Api/Taskflow.Api.http`
- Tests: `Taskflow.Api.Tests` (NUnit). Integration tests need Docker running.

## Backend conventions

Request flow: Controller -> Service (behind an interface) -> `TaskflowDbContext`.

- **Controllers** map DTOs to entities and back (`MapToResponse`) and choose the status code. No `DbContext` or business rules here.
- **Services** take and return entities. "Not found" is `null` or `false`, which the controller turns into a 404. Register them as scoped in `Program.cs`.
- **No repository layer.** `DbContext` already does that job.
- **Never return entities from the API.** Use `XxxRequest` / `XxxResponse` in `DTOs/<Feature>/`, validated with data annotations.
- **Responses** are the DTO itself, with no wrapper. Lists that can grow use `PagedResponse<T>`: take a `PaginationParameters` and end the ordered query with `ToPagedResponseAsync`. Deletes return 204. For a 404, return `Problem(detail: ..., statusCode: ...)`, not `NotFound()`.
- **API docs:** every action has an `[EndpointSummary]` and a `[ProducesResponseType]` for each status code except 500. Add a new endpoint to the list in `OpenApiDocumentTests`, or the test fails.
- **Nested resources** must be queried by both IDs (`taskItemId` and `projectId`), as `TaskItemService` does.
- **EF Core:** async calls only, `AsNoTracking()` for reads, filter and page in the database, and always order before paging.
- **Cancellation:** every async action and service method takes a `CancellationToken` as its last parameter, with no default value, and passes it on to EF Core.
- **Input rules for every endpoint**, registered in `Program.cs`: enums in query strings must be a single name (`EnumNameModelBinder`), and text can't contain null characters, which PostgreSQL can't store (`NullCharacterValidationProvider`).
- **Dates:** moments in time are UTC and stored as `timestamp with time zone`. Calendar days, such as due dates, are `DateOnly` and stored as `date`.
- **Style:** follow `.editorconfig` and the surrounding code: file-scoped namespaces, `_camelCase` fields, explicit types for built-ins (`int`, `string`, `bool`). Don't restyle code unrelated to the task.

### Error shapes

Every error is `ProblemDetails` (`application/problem+json`) with the correlation ID as `traceId`. The frontend must handle:

| Case                                   | Body                                     |
| -------------------------------------- | ---------------------------------------- |
| 404, from a controller                 | `ProblemDetails` with `detail`           |
| 404 or 405, no matching endpoint       | `ProblemDetails` without `detail`        |
| 400 validation, from `[ApiController]` | `ValidationProblemDetails` with `errors` |
| 500, from `GlobalExceptionHandler`     | `ProblemDetails` with a generic `detail` |

## Migrations and secrets

- Never edit or delete a migration that has been applied. Add a new one.
- Review the generated migration before applying it. Check whether it can lose data or fail on existing rows.
- Never run `database update` or `database drop` without approval.
- The repo is public. Connection strings, JWT keys and passwords go in user-secrets locally and environment variables elsewhere, never in `appsettings*.json`, code or the `.http` file. Never print secret values.

## Angular conventions

- Current stable Angular with strict TypeScript. Check the installed version before suggesting an API.
- Standalone components, signals for state, `inject()`, built-in control flow (`@if`, `@for`), lazy-loaded routes, typed reactive forms. No NgModules.
- HTTP calls go in services, not components. Use functional interceptors and guards.
- API types must match the backend DTOs. No `any`.
- Angular Material and its CDK for UI, `angular-eslint` for linting, Vitest for unit tests, and Playwright for a few full journeys once the pages work.
- No state library, Tailwind or server-side rendering. Ask before adding any other library.

## Roadmap

Each item is one small PR with tests, or a few if it grows. Work in this order. Mark an item done in the PR that finishes it.

**Phase 1: backend**

1. UUIDv7 IDs, keeping existing rows (done)
2. Due dates: fix the 500 (done)
3. Database limits: column lengths and valid statuses (done)
4. Search and filters, in two PRs (done)
   - Search projects by name or description and tasks by title, filter tasks by status, sort tasks by title or due date
   - Reject numeric enum values and null characters with a 400, and cancel queries when the client disconnects
5. Change a task's status without resending the whole task (done)
6. Swagger UI on the built-in OpenAPI document, Development only, with the real response codes (done)

**Phase 2: users, sharing and security**

7. Register and log in with JWT, with a limit on attempts
8. Ownership through a `ProjectMembers` table: users see and search only their own projects and tasks, with a cap on owned projects per user and tasks per project
9. Sharing: Owner, Editor and Viewer roles, and invite links
10. Edit conflicts: a row version on projects and tasks, and 409 when it is outdated. Fixes lost updates (see Known issues)
11. Task status history: who changed it, from what, to what and when, with an optional comment
12. Rate limiting for the whole API
13. CI checks: CodeQL code scanning, then a coverage report and minimum-coverage rule

**Phase 3: Angular app**

14. Setup and login, with a `frontend` CI job (install, lint, test, build) that becomes a required check
15. First deployment to a free host, from `main` after CI passes, with `/health/live` and `/health/ready` (checks the database)
16. Project screens, with a filter for all, owned and shared projects
17. Task screens with status history and comments, a demo account that a background job resets every night, and README screenshots
18. Sharing screen: members, roles and invite links
19. Task board with drag and drop, and Playwright tests
20. Live updates with SignalR: members see task changes without refreshing

**Phase 4: documents.** Do not build or scaffold these early.

21. Document upload: upload, list, download and delete files in a project, with size and storage limits
22. Document Q&A (RAG) over the uploaded documents, processed by a background job, with sources in the answers and daily limits

**Maybe later:** transferring ownership, email reminders, general task comments, pinned project notes, team chat.

Finished: CI, test project, status enums, code style, `ProblemDetails` errors, unwrapped responses, versioned routes, list queries.

### Decisions made

- **Tests:** NUnit, in one project, `Taskflow.Api.Tests`. Mostly integration tests that call the API over HTTP, because the services are thin EF Core code.
- **Test database:** PostgreSQL 19 through Testcontainers, matching local development. Never the EF in-memory provider, which hides database-specific behaviour. Needs Docker running locally.
- **Response contract:** no `ApiResponse<T>` wrapper. Success returns the resource (or `PagedResponse<T>` for lists); every error, 404 included, is `ProblemDetails` with the correlation ID. Delete returns 204.
- **IDs:** UUIDv7 for projects and tasks, generated by the EF Core PostgreSQL provider, so IDs are hard to guess and stay index-friendly. They do not replace access checks. The `UseUuidIds` migration converted existing rows and cannot be undone.
- **Statuses:** C# enums, serialized and stored as strings. A check constraint built from the enum allows only its names, so a new status needs a migration.
- **Changing a task's status:** only through `PUT .../tasks/{taskItemId}/status`, so the history and its comments have one source. The full task update rejects unknown fields, `status` included, with a 400, so the frontend must send only the editable fields. Any status can change to any other, and creating a task still accepts a starting status. Projects keep their status in the full update.
- **Text lengths:** constants on the entities, such as `Project.NameMaxLength`, used by both the DTOs and the database. Minimum lengths are checked only by the API.
- **Due dates:** a day without a time, so no time zone handling is needed. A value with a time returns 400.
- **Routes:** `/api/v1/...`, lowercase; tasks live at `/api/v1/projects/{projectId}/tasks`.
- **Roles:** one Owner per project (everything, including members and deletion), Editors (change the project and its tasks) and Viewers (read only). The Owner can't leave. Read the role from the database on every request, never from the JWT.
- **Access errors:** 404 for people outside the project, so they can't tell it exists. 403 for members whose role doesn't allow the action.
- **Invites:** a link that works once, expires in 7 days and can be cancelled. Store only a hash of its token. No email service.
- **Status history:** status changes only, saved in the same `SaveChangesAsync` as the change, from one place in the service. Read-only, and deleted with the task. The optional comment is plain text, at most 500 characters.
- **Live updates:** SignalR with one group per project. Check membership before joining, and drop the connection from the group when a member is removed.
- **Background jobs:** .NET's `BackgroundService`. A free host sleeps when idle, so jobs save their last run and catch up at startup. Take a database lock so a job runs only once at a time.
- **Search:** PostgreSQL `ILIKE` with `%`, `_` and `\` escaped by `LikePattern`. A blank search is no filter. No ranking or special index until it is needed.
- **Sorting:** `sortBy` is an enum of allowed fields, with ties broken by ID. Tasks can't be sorted by status, because statuses are text and would sort alphabetically. Tasks without a due date come last in both directions.
- **Swagger:** only `Swashbuckle.AspNetCore.SwaggerUI`, not the full Swashbuckle package, which would add a second document generator.
- **Not used, on purpose:** repository layer, MediatR/CQRS, AutoMapper. They add indirection this size doesn't need.

### Usage limits

Starting values, kept in configuration. The demo account gets stricter ones.

| Limit              | Value                                                              | Item |
| ------------------ | ------------------------------------------------------------------ | ---- |
| Login and register | 5 attempts per minute per IP address                               | 7    |
| Projects and tasks | 50 owned projects per user, 500 tasks per project                  | 8    |
| API requests       | 100 per minute per user                                            | 12   |
| Documents          | 10 MB per file, 20 per project, 50 MB per user                     | 21   |
| Document questions | 10 per user and 400 in total per day                               | 22   |
| AI tokens          | Daily limit per user and a maximum answer length, values to be set | 22   |

- Rate limiting uses the middleware built into ASP.NET Core and returns 429. Going over a quota returns 409. Both are `ProblemDetails`.
- Behind a host's proxy, configure forwarded headers, or every user appears to share one IP address.

### Open decisions

Settle each one before building on it.

- **Auth:** ASP.NET Core Identity or a custom user table. Never hand-roll password hashing.
- **Tokens:** access token lifetime, whether to add refresh tokens, and where the browser keeps them (XSS and CSRF trade-offs). This affects SignalR: a browser WebSocket can't set an `Authorization` header, so the token goes in a cookie or in the URL, where it must be kept out of the logs.
- **Existing projects:** they have no owner today. Decide who gets them when ownership is added.
- **Local frontend calls:** Angular dev proxy or CORS. The API has no CORS policy today.
- **Hosting:** Render and Neon are the candidates. Check that the database host offers PostgreSQL 18 or newer, which the UUIDv7 migration needs.
- **File storage:** where uploaded documents live. Many free hosts wipe their disk on restart. Cloudflare R2 is the candidate.
- **AI provider:** Gemini's free tier is the candidate, behind an interface so it can be swapped. Google may use free-tier content to improve its products, so warn users not to upload private files. Its terms require the paid tier for users in the EEA, UK or Switzerland.

## Known issues

Mostly found by reading the code. Reproduce each with a failing test before fixing it. Remove it from this list once fixed.

- **Combined enum names in request bodies:** `"status": "Planning,Active"` is accepted and saved as `Active`, because the JSON converter combines the names. Query strings reject it with a 400.
- **Lost updates:** no concurrency token, so concurrent `PUT`s silently overwrite each other. Planned as roadmap item 10.

## Keeping this file current

Update this file when a decision is made, a command changes or a roadmap item finishes. Keep it short.
