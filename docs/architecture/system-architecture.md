# ShareCircle - System Architecture

## Architecture Overview

ShareCircle uses Clean Architecture within a Modular Monolithic
backend architecture.

The application is organized into logical modules while
remaining a single deployable backend application.

Microservices are intentionally excluded.

## Technology Stack

| Component | Technology |
|---|---|
| Frontend | React, TypeScript |
| Styling | Tailwind CSS |
| Build Tool | Vite |
| Navigation | React Router |
| HTTP Client | Axios |
| Icons | Lucide React |
| Backend | ASP.NET Core Web API (.NET 10) |
| Database | PostgreSQL 17 |
| ORM | Entity Framework Core |
| Authentication | ASP.NET Core Identity and JWT |
| Backend Testing | xUnit |
| Frontend Testing | Vitest and React Testing Library |
| Containers | Docker and Docker Compose |
| Version Control | Git and GitHub |
| CI/CD | GitHub Actions |

## System Overview

```mermaid
flowchart TD
    Client[React Frontend]
    API[ASP.NET Core Web API]
    Application[Application Layer]
    Domain[Domain Layer]
    Infrastructure[Infrastructure Layer]
    Database[(PostgreSQL)]
    Storage[Image Storage]
    Jobs[Background Jobs]

    Client -->|REST API| API
    API --> Application
    API --> Infrastructure
    Application --> Domain
    Infrastructure --> Application
    Infrastructure --> Domain
    Infrastructure --> Database
    Infrastructure --> Storage
    Infrastructure --> Jobs
```

## Architecture Layers

### Domain

Contains entities, enums and core business rules.
Does not depend on other application layers.

### Application

Contains use cases, DTOs, interfaces, services and validation.
Depends on Domain.

### Infrastructure

Implements database persistence, authentication,
image storage and external service integrations.
Depends on Application and Domain.

### API

Handles HTTP requests, middleware, controllers,
authorization and dependency injection.
Depends on Application and Infrastructure.

## Project Dependencies

```mermaid
flowchart TD
    API --> Application
    API --> Infrastructure
    Infrastructure --> Application
    Infrastructure --> Domain
    Application --> Domain
```

## Application Modules

- Authentication
- User Management
- Item Management
- Item Discovery
- Borrowing
- Donations
- Exchanges
- Messaging
- Notifications
- Reviews
- Wishlists
- Administration
- Analytics
- QR Verification
- Community Requests
- Condition Passport

## Architecture Decisions

- Use a Modular Monolith instead of microservices.
- Keep business logic outside controllers.
- Use PostgreSQL as the relational database.
- Use dependency injection.
- Use REST APIs for frontend communication.
- Store credentials outside source control.
- Implement features incrementally.

## Current Status

The authentication module connects the React frontend to ASP.NET Core Identity and PostgreSQL. It manages onboarding, contact verification, JWT access tokens, rotating refresh tokens, password recovery, and protected user and administrator routes. See the [authentication guide](../authentication.md) for the session model, local setup, and deployment checks.
