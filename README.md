# ShareCircle

### Share More. Waste Less.

ShareCircle is a community-based sharing platform designed
to help people borrow, lend, donate and exchange everyday
items within their communities.

## Project Status

Under active development.

The project foundation, initial architecture, development
environment and testing infrastructure have been established.

## Planned Features

- User authentication and profiles
- Item listing management
- Search and filtering
- Borrowing and lending
- Donations
- Item exchanges
- Messaging and notifications
- Reviews and ratings
- Wishlist
- User and administrator dashboards
- Community Trust Score
- Sustainability dashboard
- QR handover verification
- Community Request Board
- Digital Condition Passport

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
- GitHub Actions (planned)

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

Create a local `.env` file using `.env.example`
and configure your own PostgreSQL password.

Start PostgreSQL:

```bash
docker compose up -d
```

Build the backend:

```bash
cd backend
dotnet build ShareCircle.slnx
```

Run backend tests:

```bash
dotnet test ShareCircle.slnx
```

Start the frontend from the repository root:

```bash
cd frontend
npm install
npm run dev
```

Run frontend tests:

```bash
npm test
```

## Documentation

- [Functional Requirements](docs/requirements/functional-requirements.md)
- [Non-Functional Requirements](docs/requirements/non-functional-requirements.md)
- [Business Rules](docs/requirements/business-rules.md)
- [System Architecture](docs/architecture/system-architecture.md)
- [Database Design](docs/database/database-design.md)
- [ER Diagram](docs/database/er-diagram.md)
- [Development Roadmap](docs/development-roadmap.md)
- [Development Log](DEVLOG.md)

## Developer

Sakindu Wickramasinghe

GitHub: IT24103737