# KRS API

ASP.NET Core MVC and Web API application for KRS Training & Projects.

## Technology

- .NET 9
- ASP.NET Core MVC and API controllers
- Entity Framework Core 9
- SQL Server
- ASP.NET Core Identity

## Current domain foundation

- Learners and learner status
- Course categories
- Courses and programme types
- Course modules

Programme types currently include Learnership, Short Course, Skills Programme, Qualification and Other.

## API endpoints

All management endpoints below require an authenticated user. The health endpoint is public.

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/health` | Public API health check |
| GET | `/api/learners` | List/search learners; supports `search`, `page`, `pageSize` |
| GET | `/api/learners/{id}` | Get one learner |
| POST | `/api/learners` | Create learner |
| PUT | `/api/learners/{id}` | Update learner |
| DELETE | `/api/learners/{id}` | Delete learner |
| GET | `/api/course-categories` | List categories; supports `activeOnly` |
| GET | `/api/course-categories/{id}` | Get one category |
| POST | `/api/course-categories` | Create category |
| PUT | `/api/course-categories/{id}` | Update category |
| DELETE | `/api/course-categories/{id}` | Delete category when no courses use it |
| GET | `/api/courses` | List/filter courses; supports `search`, `categoryId`, `programmeType`, `activeOnly` |
| GET | `/api/courses/{id}` | Get one course |
| POST | `/api/courses` | Create course |
| PUT | `/api/courses/{id}` | Update course |
| DELETE | `/api/courses/{id}` | Delete course |
| GET | `/api/courses/{courseId}/modules` | List course modules |
| GET | `/api/courses/{courseId}/modules/{moduleId}` | Get one module |
| POST | `/api/courses/{courseId}/modules` | Add module to a course |
| PUT | `/api/courses/{courseId}/modules/{moduleId}` | Update course module |
| DELETE | `/api/courses/{courseId}/modules/{moduleId}` | Delete course module |

The API uses request/response DTOs so clients do not write directly to database entities. Learner and course endpoints validate required fields and check unique identifiers before saving.

## Local setup

1. Open the root `krs-training-site.sln` solution in Visual Studio.
2. Set `src/KRS.Api` as the startup project.
3. Update the `KrsConnection` connection string in user secrets or local development configuration to point to your local SQL Server instance.
4. Restore NuGet packages and build the solution.
5. Run the project.

The health endpoint is available at `/api/health`. In Development, the OpenAPI document is available at `/openapi/v1.json`.

## Authentication note

Management controllers are protected with ASP.NET Core `[Authorize]`. The Identity store is configured, but dedicated login/token endpoints and role-based permissions are a subsequent implementation step. Do not expose these management endpoints publicly.

## Database safety

The application does not run migrations automatically at startup. Create and review KRS migrations explicitly before applying them to a KRS database.

## Project boundary

This project owns its models, DbContext, migrations, Identity configuration and database. Thuto Ke Matla is a read-only reference; this project does not reference its assemblies or database.
