# ShareCircle

### Share More. Waste Less.

ShareCircle is a community-based sharing platform designed
to help people borrow, lend, donate and exchange everyday
items within their communities.

## Project Status

The project is under active development on `feature/borrowing`. The local demo
includes authentication, public discovery, listings and photos, borrowing with
handover and return QR codes, donations, exchanges, messaging, notifications,
reviews, wishlists, dashboards, community requests, moderation, trust scores,
sustainability totals, and item condition history.

Phone verification in the local demo uses a simulated SMS sender: the code appears
in the API PowerShell window. Email messages are captured by Mailpit. Public signup
is not ready for production until real delivery services are configured.

## Implemented Features

- Public user profiles
- Borrowing and lending
- Donations
- Item exchanges
- Messaging and notifications
- Reviews and ratings
- User and administrator dashboards
- Community Trust Score
- Sustainability dashboard
- QR handover verification
- Community Request Board
- Digital Condition Passport

These features are available in the local demo. Production delivery services,
deployment, and a final mobile review remain outstanding.

## Technology Stack

### Frontend

- React
- TypeScript
- Vite
- Tailwind CSS
- React Router
- Axios

### Backend

- ASP.NET Core Web API (.NET 10)
- C#
- Entity Framework Core
- PostgreSQL
- Clean Architecture
- Modular Monolith

### Testing and DevOps

- xUnit
- Vitest
- React Testing Library
- Docker
- Docker Compose
- GitHub Actions

## Project Structure

```text
ShareCircle/
├── backend/
├── frontend/
├── docs/
├── .github/
├── docker-compose.yml
├── .env.example
├── DEVLOG.md
└── README.md
```

## Prerequisites

- .NET 10 SDK
- Node.js
- npm
- Git
- Docker Desktop

## Local Setup

Clone the repository:

```bash
git clone https://github.com/IT24103737/ShareCircle.git
cd ShareCircle
```

For a new checkout, copy `.env.example` to `.env` and set a unique PostgreSQL password.
Configure the API and test projects with [.NET User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), then apply the development migrations. The [authentication guide](docs/authentication.md#local-configuration) lists the configuration keys and commands.

From the project root, start PostgreSQL and Mailpit, then launch the API.

```powershell
docker compose up -d
dotnet run --project backend/ShareCircle.API --launch-profile http
```

In a second terminal at the project root, start Vite.

```powershell
npm --prefix frontend ci
npm --prefix frontend run dev
```

Open [ShareCircle at localhost:5173](http://localhost:5173/). Keep both development servers running while using the frontend. Vite forwards `/api` requests to the API at `http://localhost:5273`. Use [Mailpit](http://localhost:8025/) to read development email.

See the [test and security checks](docs/authentication.md#verification) for the backend suite, frontend checks, and dependency audits.

## Documentation

- [Authentication Setup, API, and Security](docs/authentication.md)
- [API Endpoint Map](docs/api-reference.md)
- [Item Listings and Wishlist](docs/item-listings.md)
- [Borrowing Requests and Reservations](docs/borrowing.md)
- [Functional Requirements](docs/requirements/functional-requirements.md)
- [Non-Functional Requirements](docs/requirements/non-functional-requirements.md)
- [Business Rules](docs/requirements/business-rules.md)
- [System Architecture](docs/architecture/system-architecture.md)
- [Database Design](docs/database/database-design.md)
- [ER Diagram](docs/database/er-diagram.md)
- [Development Roadmap](docs/development-roadmap.md)
- [Deployment Preparation](docs/deployment.md)
- [Free Render and Neon Demo](docs/free-demo-deployment.md)
- [Development Log](DEVLOG.md)
- [Quality Review Checkpoint](docs/quality-review.md)

## Developer

Sakindu Wickramasinghe

GitHub: IT24103737
