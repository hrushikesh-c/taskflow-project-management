# Taskflow

A project management REST API built with **ASP.NET Core (.NET 10)**, **Entity Framework Core** and **PostgreSQL**.
Users can create projects, break them into tasks, and track the status of each.

> **Status:** Backend in active development. Angular frontend and further features are planned (see [Roadmap](#roadmap)).

## Features

- **Projects:** create, read, update and delete projects, each with its own status (`Planning`, `Active`, `Completed`, `OnHold`, `Archived`).
- **Tasks:** each project has its own tasks with independent statuses (`Pending`, `InProgress`, `Completed`, `Cancelled`) and optional due dates.
- **Search, filtering, sorting and pagination:** search projects by name or description and tasks by title, filter both by status, sort them, and page through the results.
- **Request validation:** DTO-level validation with clear error messages.
- **Consistent API responses:** successful requests return the resource itself, and lists include page metadata. Deletes return `204 No Content`.
- **Standard errors:** every error returns RFC 9457 `ProblemDetails` with a trace ID. Exception details are shown only in Development.
- **Correlation IDs:** each request carries an `X-Correlation-ID` header, either from the caller or generated, which is used in logs and returned in the response.

## Tech stack

| Layer     | Technology                                                    |
| --------- | ------------------------------------------------------------- |
| Framework | ASP.NET Core Web API (.NET 10)                                |
| ORM       | Entity Framework Core 10 (code-first migrations)              |
| Database  | PostgreSQL (Npgsql provider)                                  |
| API docs  | OpenAPI (built-in `Microsoft.AspNetCore.OpenApi`), Swagger UI |

## Architecture

```
Taskflow.Api/
├── Controllers/   # HTTP endpoints (Projects, TaskItems)
├── Services/      # Business logic behind interfaces (IProjectService, ITaskItemService)
├── Data/          # TaskflowDbContext and relationship configuration
├── Models/        # EF Core entities (Project, TaskItem)
├── DTOs/          # Request/response contracts, kept separate from entities
├── Extensions/    # Shared paging for database queries
├── Middleware/    # Exception handler and correlation ID middleware
└── Migrations/    # EF Core migrations
```

- **Controllers stay thin.** They validate input and delegate to services, which are registered with dependency injection (scoped lifetime).
- **DTOs separate the API contract from the database model**, so entities can change without breaking clients.
- **Read queries use `AsNoTracking()`** to avoid change-tracking overhead.
- **Project → Task is a one-to-many relationship with cascade delete.** Deleting a project removes its tasks.

## API endpoints

### Projects

| Method | Endpoint                | Description                                |
| ------ | ----------------------- | ------------------------------------------ |
| GET    | `/api/v1/projects`      | List projects (search, filter, sort, page) |
| GET    | `/api/v1/projects/{id}` | Get a project                              |
| POST   | `/api/v1/projects`      | Create a project                           |
| PUT    | `/api/v1/projects/{id}` | Update a project                           |
| DELETE | `/api/v1/projects/{id}` | Delete a project and its tasks             |

**Query parameters for `GET /api/v1/projects`:**

| Parameter    | Example                          | Notes                                                 |
| ------------ | -------------------------------- | ----------------------------------------------------- |
| `search`     | `website`                        | Text in the name or description, up to 100 characters |
| `status`     | `Active`                         | Filters by status                                     |
| `sortBy`     | `name`, `status`, `createdAtUtc` | Defaults to ID order, oldest first                    |
| `sortOrder`  | `asc` / `desc`                   | Default `asc`                                         |
| `pageNumber` | `1`                              | 1–1,000,000, default 1                                |
| `pageSize`   | `10`                             | 1–100, default 10                                     |

Parameters can be combined. Values are case-insensitive, and a blank `search` is ignored. Unknown values, numbers out of range and a `search` that is too long return `400 Bad Request`.

### Tasks

| Method | Endpoint                                                 | Description                                         |
| ------ | -------------------------------------------------------- | --------------------------------------------------- |
| GET    | `/api/v1/projects/{projectId}/tasks`                     | List a project's tasks (search, filter, sort, page) |
| GET    | `/api/v1/projects/{projectId}/tasks/{taskItemId}`        | Get a task                                          |
| POST   | `/api/v1/projects/{projectId}/tasks`                     | Create a task                                       |
| PUT    | `/api/v1/projects/{projectId}/tasks/{taskItemId}`        | Update a task's title, description and due date     |
| PUT    | `/api/v1/projects/{projectId}/tasks/{taskItemId}/status` | Change a task's status                              |
| DELETE | `/api/v1/projects/{projectId}/tasks/{taskItemId}`        | Delete a task                                       |

**Query parameters for `GET /api/v1/projects/{projectId}/tasks`:**

| Parameter                | Example            | Notes                                                    |
| ------------------------ | ------------------ | -------------------------------------------------------- |
| `search`                 | `home page`        | Text in the title, up to 100 characters                  |
| `status`                 | `Pending`          | Filters by status                                        |
| `sortBy`                 | `title`, `dueDate` | Defaults to ID order. Tasks without a due date come last |
| `sortOrder`              | `asc` / `desc`     | Default `asc`                                            |
| `pageNumber`, `pageSize` | `1`, `10`          | Same limits as projects                                  |

A task's status changes only through its own endpoint, with a body such as `{ "status": "InProgress" }`. The full update accepts only `title`, `description` and `dueDate`, and returns `400 Bad Request` for any other field, including `status`.

`dueDate` is optional and is a calendar day, such as `2026-12-15`. A value with a time returns `400 Bad Request`.

Project names and task titles can have up to 100 characters, and descriptions up to 1,000. Task titles need at least 3 characters and task descriptions at least 5.

### Example responses

`GET /api/v1/projects` returns `200 OK`:

```json
{
    "items": [
        {
            "id": "01a1c500-88c8-7d2a-9f06-3b8e51c2a704",
            "name": "Website redesign",
            "description": "Q1 refresh",
            "status": "Active",
            "createdAtUtc": "2026-11-10T10:28:29Z"
        }
    ],
    "pageNumber": 1,
    "pageSize": 10,
    "totalRecords": 1,
    "totalPages": 1,
    "hasPreviousPage": false,
    "hasNextPage": false
}
```

`GET /api/v1/projects/01900000-0000-7000-8000-000000000000` returns `404 Not Found`:

```json
{
    "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
    "title": "Not Found",
    "status": 404,
    "detail": "Project not found.",
    "traceId": "913c096cb7914d37b7917e431b2e4d4f"
}
```

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL 18 or newer (the migrations use `uuidv7()`)
- EF Core CLI: `dotnet tool install --global dotnet-ef`
- [Docker Desktop](https://www.docker.com/products/docker-desktop/), to run the tests

### Setup

```bash
git clone https://github.com/hrushikesh-c/taskflow-project-management.git
cd taskflow-project-management/Taskflow.Api

# Store the connection string outside source control
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Port=5432;Database=taskflow;Username=postgres;Password=<your-password>"

# Create the database schema
dotnet ef database update

# Run the API
dotnet run --launch-profile https
```

The API runs at `https://localhost:7190`. In Development, Swagger UI is at `https://localhost:7190/swagger`, where you can read about and try every endpoint. The OpenAPI document behind it is at `/openapi/v1.json`.

You can try the endpoints with `Taskflow.Api.http` in VS Code (REST Client extension). Run the setup requests at the top first.

### Running tests

Integration tests start a PostgreSQL 19 container with Testcontainers, so Docker must be running.

```bash
dotnet test Taskflow.slnx
```

## Roadmap

**Backend**

- [x] Projects and tasks API with paging, filtering and sorting
- [x] Integration tests against PostgreSQL, run in CI
- [x] UUIDv7 IDs
- [x] Database constraints
- [x] Search, and task filters and sorting
- [x] Separate endpoint for changing a task's status
- [x] Swagger UI
- [ ] Registration and login (JWT), with each user's projects kept private
- [ ] Shared projects with owner, editor and viewer roles
- [ ] Protection against conflicting edits, and task status history with comments
- [ ] Rate limiting and usage limits

**Frontend**

- [ ] Angular app: login, projects and tasks
- [ ] Live deployment with health checks and a demo account
- [ ] Task board with drag and drop
- [ ] Live updates between project members (SignalR)

**Documents**

- [ ] Document upload
- [ ] Question answering over uploaded documents (RAG)

**Maybe later**

- [ ] General task comments
- [ ] Pinned project notes
- [ ] Team chat
