# ShareCircle - Development Log

## Day 7 - Private Demo Deployment Preparation

The first release target is a private portfolio demo with prepared test
accounts. The API now serves the built React app on the same origin, exposes
health endpoints, accepts forwarded headers only from configured proxy IPs,
and requires a persistent Data Protection key ring encrypted with a mounted
certificate. Production registration is closed while SMS delivery remains
development-only. A separate one-time tool provisions verified test accounts.

The [deployment guide](docs/deployment.md) covers packaging, production
settings, migrations, account setup, and smoke checks. Hosting, a domain,
host-level access control, a backup and restore check, and the real-phone
visual pass remain before launch.

Release-mode checks passed: 125 backend integration tests, 44 backend unit
tests, 61 frontend tests, frontend lint and build, and npm and NuGet dependency
audits. The API and frontend release artifact was assembled locally.

## Day 6 - Local Demo Quality Review

Days 3–6 added public discovery and listings, borrowing with reservations and
QR handover and return, donations, exchanges, messaging, notifications,
reviews, wishlist, community needs and offers, member and administrator
dashboards, moderation, trust scores, sharing-impact counts, and item history.
The current implemented scope is summarized in the [README](README.md) and
[API endpoint map](docs/api-reference.md).

Recent interaction fixes unified the dashboard's top navigation, grouped
borrowing requests by progress, and corrected stale-API feedback. This review
batch fixes endless loading after donation, exchange, community request, and
public member listing reads fail. Request pagination now has clearer labels.
The frontend lint and production build passed with 60 frontend tests. The 44
backend unit tests passed. The last pushed GitHub CI workflow before this
batch was #96 and passed; this batch has not rerun PostgreSQL integration tests.

The [quality review checklist](docs/quality-review.md) records the remaining
browser, real-phone, accessibility, security, and deployment checks. Public
signup remains local-demo only while email and SMS use development delivery.

## Day 2 - Authentication and User Management

Implemented registration, email and phone verification, protected onboarding,
JWT authentication, role-based access, refresh-token rotation with reuse detection,
logout, and password recovery. The React frontend now provides the complete
authentication flow and holds refresh tokens in an HttpOnly browser cookie.

The Batch 9 Release backend suite passed all 131 tests against PostgreSQL and Mailpit.
Frontend linting, all nine component tests, and the production build passed. The NuGet
and npm audits reported zero dependency advisories. The security review cleared the
database password field in the tracked environment template and documented the
outstanding deployment requirements in the [authentication guide](docs/authentication.md).

## Day 1 - December 12, 2026

### Objective

Establish the project foundation, architecture,
development environment and testing infrastructure.

### Completed Work

- Defined project requirements and business rules.
- Designed the initial database schema.
- Prepared the initial ER diagram.
- Selected Clean Architecture and Modular Monolith.
- Verified development tools.
- Created the GitHub repository.
- Initialized the ASP.NET Core solution.
- Configured project dependencies.
- Initialized React with TypeScript and Vite.
- Configured Tailwind CSS.
- Installed frontend libraries.
- Configured xUnit and Vitest testing environments.
- Configured PostgreSQL using Docker Compose.
- Verified Git credential file exclusions.

### Development Environment

| Technology | Version |
|---|---|
| .NET SDK | 10.0.400 |
| Node.js | 24.20.0 |
| npm | 12.0.2 |
| Git | 2.55.0 |
| Docker | 29.7.2 |
| Docker Compose | 5.4.0 |
| Vite | 8.4.2 |
| Vitest | 5.1.2 |
| PostgreSQL | 17.12 |

### Verification Results

| Verification | Result |
|---|---|
| Backend Build | Passed |
| Backend Template Tests | 2/2 Passed |
| Frontend Build | Passed |
| Frontend Component Tests | 3/3 Passed |
| ESLint | Passed |
| Docker Container Test | Passed |
| PostgreSQL Health Check | Healthy |
| PostgreSQL SQL Queries | Passed |
| Environment File Exclusion | Passed |

### Issues Resolved

1. GitHub repository authorization initially failed.
   Repository access was subsequently verified.

2. The UnitTests project was initially missing.
   The project was created and added to the solution.

3. A combined npm command caused a missing script error.
   Commands were executed separately to resolve the issue.

4. The default Vite page remained visible.
   Frontend configuration and the test interface were corrected.

5. Docker Compose configuration files were placed inside
   the frontend directory.
   The files were moved to the repository root.

### Architecture Decisions

- Use a Modular Monolith.
- Follow Clean Architecture dependency rules.
- Use PostgreSQL through Docker.
- Store sensitive credentials outside Git.
- Maintain automated testing throughout development.

### Remaining Work

- Save and verify project documentation.
- Create and push the initial Git commit.
- Implement database connectivity and authentication
  during the next development milestone.
