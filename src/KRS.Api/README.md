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
- Course categories, courses and course modules
- Learner applications and application statuses
- Private application document metadata and file storage

Programme types include Learnership, Short Course, Skills Programme, Qualification and Other.

## API endpoints

All management endpoints require an authenticated user. The health endpoint is public.

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/health` | Public API health check |
| GET/POST | `/api/learners` | List/search and register learners |
| GET/PUT/DELETE | `/api/learners/{id}` | View, update or delete learner |
| GET/POST | `/api/course-categories` | List and create categories |
| GET/PUT/DELETE | `/api/course-categories/{id}` | View, update or delete category |
| GET/POST | `/api/courses` | List/filter and create courses |
| GET/PUT/DELETE | `/api/courses/{id}` | View, update or delete course |
| GET/POST | `/api/courses/{courseId}/modules` | List and add course modules |
| GET/PUT/DELETE | `/api/courses/{courseId}/modules/{moduleId}` | View, update or delete module |
| GET/POST | `/api/applications` | List/filter and create learner applications |
| GET | `/api/applications/{id}` | View application |
| PATCH | `/api/applications/{id}/status` | Update application review status and internal notes |
| GET | `/api/applications/{applicationId}/documents` | List application documents |
| POST | `/api/applications/{applicationId}/documents` | Upload a document using multipart/form-data |
| GET | `/api/applications/{applicationId}/documents/{documentId}/download` | Download a private document |
| DELETE | `/api/applications/{applicationId}/documents/{documentId}` | Delete a document |

Application filters include learner ID, course ID and status. Course filters include search term, category, programme type and active status.

Document upload accepts PDF, JPG, JPEG, PNG and DOCX files up to 10 MB. Files are stored under the application's private `App_Data/KrsDocuments` directory, outside `wwwroot`, and are served only through the authenticated download endpoint. The API checks the file extension and basic file signature. Production deployments should additionally run malware scanning and enforce appropriate backup and retention policies.

## Local setup

1. Open the root `krs-training-site.sln` solution in Visual Studio.
2. Set `src/KRS.Api` as the startup project.
3. Update the `KrsConnection` connection string in user secrets or local development configuration to point to your local SQL Server instance.
4. Restore NuGet packages and build the solution.
5. Run the project.

The health endpoint is available at `/api/health`. In Development, the OpenAPI document is available at `/openapi/v1.json`.

## Authentication note

Management controllers use ASP.NET Core `[Authorize]`. Identity storage is configured, but dedicated login/token endpoints and role-based permissions are a subsequent implementation step. Do not expose management endpoints publicly before the authentication flow is complete.

## Database safety

The application does not run migrations automatically at startup. Create and review KRS migrations explicitly before applying them to a KRS database.

## Project boundary

This project owns its models, DbContext, migrations, Identity configuration and database. Thuto Ke Matla is a read-only reference; this project does not reference its assemblies or database.
