# KRS API

ASP.NET Core MVC and Web API application for KRS Training & Projects.

## Technology

- .NET 9
- ASP.NET Core MVC and API controllers
- Entity Framework Core 9
- SQL Server
- ASP.NET Core Identity
- JWT Bearer authentication

## Current domain foundation

- Learners and learner status
- Course categories, courses and course modules
- Learner applications and application statuses
- Private application document metadata and file storage

Programme types include Learnership, Short Course, Skills Programme, Qualification and Other.

## Authentication and roles

The API issues JWT Bearer access tokens. Send the token on protected requests using:

`Authorization: Bearer {access-token}`

Authentication endpoints:

| Method | Route | Purpose |
|---|---|---|
| POST | `/api/auth/login` | Sign in with email and password and receive a JWT |
| GET | `/api/auth/me` | Return the signed-in user's ID, email and roles |
| GET | `/api/admin/users` | List users; supports `search`, `role`, `page` and `pageSize` filters (System Administrator only) |
| GET | `/api/admin/users/{id}` | View a user account (System Administrator only) |
| POST | `/api/admin/users` | Create a user and assign one or more roles (System Administrator only) |
| PUT | `/api/admin/users/{id}/roles` | Replace a user's role assignments (System Administrator only) |
| POST | `/api/admin/users/{id}/activate` | Activate a user account (System Administrator only) |
| POST | `/api/admin/users/{id}/deactivate` | Deactivate a user account (System Administrator only) |
| POST | `/api/admin/users/{id}/reset-password` | Set a new password for a user (System Administrator only) |
| GET | `/api/admin/users/roles` | List the available KRS roles (System Administrator only) |

Access tokens expire after 30 minutes by default. A stateless JWT cannot be invalidated by a server-side logout call unless token revocation is added; clients should discard the token when signing out. Refresh tokens and revocation are not part of this initial authentication foundation.

The following roles are seeded when the application starts:

- System Administrator
- Training Coordinator
- Administrator
- Assessor
- Learner

Role-based authorization policies protect learner management, course management, application review, assessment and learner-portal access. The user-management endpoints described below are restricted to the System Administrator role.

### JWT configuration

Configure these settings:

- `Jwt:Issuer`
- `Jwt:Audience`
- `Jwt:AccessTokenMinutes`
- `Jwt:Key` — a random secret of at least 32 bytes

Do not commit production secrets. Set `Jwt__Key` as an environment variable in production. For local development, use .NET user secrets:

```powershell
cd src/KRS.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "replace-with-a-random-secret-of-at-least-32-characters"
```

Bootstrap administrator accounts are configured under `BootstrapAdmins`. Each entry requires an `Email` value in appsettings and a matching `Password` supplied through user secrets locally or secure environment variables in production. The current configured entries are `KatlegoTraining` and `RenayTraining`. When both values are supplied for an entry, startup creates that account if it does not exist and ensures it has the System Administrator role. Never put bootstrap passwords in source control.

## API endpoints

The health endpoint is public. All management endpoints require an authenticated user.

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
4. Configure a local JWT key using the user-secrets commands above.
5. Restore NuGet packages and build the solution.
6. Run the project.

The health endpoint is available at `/api/health`. In Development, the OpenAPI document is available at `/openapi/v1.json`.

## Database safety

The application does not run migrations automatically. Create and review KRS migrations explicitly before applying them to a KRS database.

## Project boundary

This project owns its models, DbContext, migrations, Identity configuration and database. Thuto Ke Matla is a read-only reference; this project does not reference its assemblies or database.
