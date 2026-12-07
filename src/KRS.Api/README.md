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

## Local setup

1. Open the root `krs-training-site.sln` solution in Visual Studio.
2. Set `src/KRS.Api` as the startup project.
3. Update the `KrsConnection` connection string in user secrets or local development configuration to point to your local SQL Server instance.
4. Restore NuGet packages and build the solution.
5. Run the project.

The health endpoint is available at `/api/health`. In Development, the OpenAPI document is available at `/openapi/v1.json`.

## Database safety

The application does not run migrations automatically at startup. Create and review KRS migrations explicitly before applying them to a KRS database.

## Project boundary

This project owns its models, DbContext, migrations, Identity configuration and database. Thuto Ke Matla is a read-only reference; this project does not reference its assemblies or database.
