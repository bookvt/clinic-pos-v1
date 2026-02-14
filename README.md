# 🏥 Clinic POS Platform (v1)

A production-ready, multi-tenant Clinic POS Platform with strict tenant isolation, JWT-based RBAC, and Redis caching.

---

## Architecture Overview

This project follows **Clean Architecture** principles with 4 distinct layers:

```mermaid
graph TB
    subgraph Presentation["🌐 Presentation Layer"]
        API["ClinicPOS.Api<br/>Controllers, Middleware"]
        FE["Next.js Frontend<br/>App Router, Tailwind CSS"]
    end

    subgraph Application["⚙️ Application Layer"]
        SVC["Services<br/>PatientService, AuthService"]
        DTO["DTOs & Interfaces"]
    end

    subgraph Domain["🏛️ Domain Layer"]
        ENT["Entities<br/>Tenant, Branch, User, Patient"]
        INT["Interfaces<br/>ITenantService"]
    end

    subgraph Infrastructure["🔧 Infrastructure Layer"]
        DB["EF Core + PostgreSQL<br/>Global Query Filters"]
        CACHE["Redis Cache<br/>tenant:{id}:patients"]
        SEED["Database Seeder"]
    end

    subgraph External["🐳 Docker Services"]
        PG["PostgreSQL 16"]
        RD["Redis 7"]
        RMQ["RabbitMQ 3"]
    end

    FE --> API
    API --> SVC
    SVC --> DTO
    SVC --> INT
    SVC --> DB
    SVC --> CACHE
    DB --> PG
    CACHE --> RD
```

### Tenant Isolation Strategy

Every request flows through this pipeline:

1. **JWT Authentication** → Validates token and extracts claims
2. **TenantMiddleware** → Reads `TenantId` from JWT claims (or `X-Tenant-Id` header fallback)
3. **ITenantService** → Stores the tenant ID for the current request scope
4. **EF Core Global Query Filters** → Automatically appends `WHERE TenantId = @currentTenantId` to every query

This ensures **zero possibility of cross-tenant data leakage** at the database level.

---

## How to Run

### Prerequisites

- [Docker](https://www.docker.com/) & Docker Compose installed

### Step-by-step

```bash
# 1. Clone / navigate to the project
cd "aura online test"

# 2. Start all services (API, Frontend, PostgreSQL, Redis, RabbitMQ)
docker compose up -d --build

# 3. Wait for services to be healthy (about 30 seconds)
docker compose ps

# 4. Access the application
#    Frontend:  http://localhost:3000
#    API:       http://localhost:5000/swagger
#    RabbitMQ:  http://localhost:15672 (guest/guest)
```

### Stop services

```bash
docker compose down          # Stop containers
docker compose down -v       # Stop & remove volumes (wipes DB)
```

### Run Tests

```bash
# Inside Docker
docker compose run --rm api dotnet test /src/ClinicPOS.Tests/

# Or locally (requires .NET 10 SDK)
cd src/backend
dotnet test
```

---

## Default Credentials

The database is automatically seeded with 1 tenant, 2 branches, and 3 users:

| Role | Username | Password | Permissions |
|------|----------|----------|-------------|
| **Admin** | `admin` | `P@ssw0rd123` | Full CRUD + Delete |
| **User** | `user` | `P@ssw0rd123` | Create + Read + Update |
| **Viewer** | `viewer` | `P@ssw0rd123` | Read Only |

**Tenant:** Aura Clinic (`aura-clinic`)
**Branches:** Aura Clinic - Downtown, Aura Clinic - Riverside

---

## API Endpoints

Base URL: `http://localhost:5000`

### Authentication

#### `POST /api/auth/login`

```json
// Request
{
  "username": "admin",
  "password": "P@ssw0rd123"
}

// Response 200
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "username": "admin",
  "fullName": "System Administrator",
  "role": "Admin",
  "tenantId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "expiresAt": "2026-02-15T06:00:00Z"
}
```

### Patients (Requires Bearer Token)

| Method | Endpoint | Role Required | Description |
|--------|----------|---------------|-------------|
| `GET` | `/api/patients` | Any authenticated | List all patients (tenant-scoped) |
| `GET` | `/api/patients/{id}` | Any authenticated | Get patient by ID |
| `POST` | `/api/patients` | Admin, User | Create patient |
| `PUT` | `/api/patients/{id}` | Admin, User | Update patient |
| `DELETE` | `/api/patients/{id}` | Admin only | Delete patient |

#### `POST /api/patients`

```json
// Request (Header: Authorization: Bearer <token>)
{
  "firstName": "Somchai",
  "lastName": "Jaidee",
  "phone": "089-123-4567",
  "email": "somchai@email.com",
  "dateOfBirth": "1990-05-15",
  "gender": "Male",
  "address": "123 Sukhumvit Road, Bangkok",
  "medicalNotes": "Allergic to penicillin"
}

// Response 201
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "firstName": "Somchai",
  "lastName": "Jaidee",
  "phone": "089-123-4567",
  "email": "somchai@email.com",
  "dateOfBirth": "1990-05-15T00:00:00",
  "gender": "Male",
  "address": "123 Sukhumvit Road, Bangkok",
  "medicalNotes": "Allergic to penicillin",
  "isActive": true,
  "createdAt": "2026-02-14T07:00:00Z",
  "updatedAt": "2026-02-14T07:00:00Z"
}
```

#### `PUT /api/patients/{id}`

```json
// Request (same schema as POST)
{
  "firstName": "Somchai",
  "lastName": "Jaidee",
  "phone": "089-123-4567",
  "email": "somchai.updated@email.com",
  "dateOfBirth": "1990-05-15",
  "gender": "Male",
  "address": "456 Silom Road, Bangkok",
  "medicalNotes": "Allergic to penicillin, Diabetic"
}
```

#### Error Responses

```json
// 409 Conflict (Duplicate phone within tenant)
{ "message": "A patient with phone number '089-123-4567' already exists in this clinic." }

// 401 Unauthorized
{ "message": "Invalid username or password." }

// 404 Not Found
{ "message": "Patient with ID '...' not found." }
```

---

## Technology Stack

| Component | Technology | Version |
|-----------|-----------|---------|
| Backend | .NET (Web API) | 10.0 Preview |
| ORM | Entity Framework Core | 10.0 Preview |
| Database | PostgreSQL | 16 |
| Cache | Redis | 7 |
| Message Broker | RabbitMQ | 3 |
| Frontend | Next.js (App Router) | 15.1 |
| Styling | Tailwind CSS | 3.4 |
| Auth | JWT Bearer | - |
| Tests | xUnit + NSubstitute | - |
| Container | Docker Compose | v3.8 |

---

## Project Structure

```
├── docker-compose.yml
├── README.md
├── AI_PROMPTS.md
└── src/
    ├── backend/
    │   ├── ClinicPOS.sln
    │   ├── Dockerfile
    │   ├── ClinicPOS.Domain/          # Entities, Enums, Interfaces
    │   ├── ClinicPOS.Application/     # DTOs, Services, Validators
    │   ├── ClinicPOS.Infrastructure/  # EF Core, Redis, Seeder
    │   ├── ClinicPOS.Api/             # Controllers, Middleware
    │   └── ClinicPOS.Tests/           # xUnit + NSubstitute
    └── frontend/
        ├── Dockerfile
        └── src/
            ├── app/                   # Next.js App Router pages
            └── lib/                   # API client & auth helpers
```

## Redis Caching Strategy

Patient lists are cached using the key pattern: `tenant:{tenantId}:patients`

- **Cache Hit**: Returns cached patient list (10-minute TTL)
- **Cache Miss**: Queries database, caches result, returns data
- **Invalidation**: Cache is invalidated on any Create, Update, or Delete operation

---

## License

MIT
