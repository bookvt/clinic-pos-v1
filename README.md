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

### How Tenant Safety Works

Every request flows through a 4-step pipeline that guarantees tenant isolation:

```
Request → JWT Auth → TenantMiddleware → ITenantService → EF Core Global Query Filter
```

1. **JWT Authentication** — Validates the Bearer token and extracts claims (including `TenantId`)
2. **TenantMiddleware** — Reads `TenantId` from JWT claims (fallback: `X-Tenant-Id` header for testing)
3. **ITenantService** — Stores the tenant ID in a scoped service for the current HTTP request
4. **EF Core Global Query Filters** — Automatically appends `WHERE TenantId = @currentTenantId` to **every** database query on tenant-scoped entities (`Patient`, `User`, `Branch`)

**Result:** It is impossible for any API call to read, update, or delete data belonging to another tenant. The filter is enforced at the ORM level — even if a developer forgets to add a WHERE clause, the filter is still active.

**Login exception:** During authentication, `IgnoreQueryFilters()` is used to search usernames across all tenants (since no TenantId is known yet). The TenantId is then embedded into the JWT for all subsequent requests.

---

## Assumptions and Trade-offs

### Assumptions
- **Single database, shared schema** — All tenants share the same PostgreSQL database and tables. Isolation is enforced via `TenantId` column + EF Core Global Query Filters, not via separate databases per tenant.
- **No EF Migrations** — Database schema is created via `EnsureCreatedAsync()` at startup. This is simpler for v1 but means schema changes require dropping and recreating the database.
- **Seeded data only** — The system starts with 1 tenant, 2 branches, and 3 users. There is no tenant registration or user self-service in v1.
- **RabbitMQ reserved** — RabbitMQ is included in Docker Compose for future use (e.g., async notifications, audit logging) but is not actively consumed in v1.

### Trade-offs
| Decision | Pro | Con |
|----------|-----|-----|
| Global Query Filters for isolation | Zero chance of cross-tenant leakage; automatic at ORM level | Requires `IgnoreQueryFilters()` for cross-tenant ops (login) |
| Shared database per tenant | Simple to deploy and manage; easy joins | Not suitable for very large tenants needing dedicated DB |
| `EnsureCreatedAsync` vs Migrations | Faster startup, no migration files to manage | Cannot do incremental schema updates without data loss |
| BCrypt for passwords | Industry-standard, built-in salt | Slower than SHA-based hashing (intentionally, for security) |
| JWT in claims (not DB lookup) | Fast auth, no DB hit per request | Token revocation requires waiting for expiry (8h TTL) |
| Redis cache with aggressive invalidation | Always-fresh data after mutations | Cache is invalidated on every write (could be optimized with partial invalidation) |
| Next.js API route handler as proxy | Works in Docker standalone mode with runtime env vars | Adds one extra hop for API requests |

---

## How to Run

### One Command

```bash
docker compose up -d --build
```

That's it. This starts 5 services: PostgreSQL, Redis, RabbitMQ, .NET API, and Next.js frontend.

| Service | URL |
|---------|-----|
| Frontend | http://localhost:3000 |
| API (Swagger) | http://localhost:5001/swagger |
| RabbitMQ Management | http://localhost:15672 (guest/guest) |

### Stop

```bash
docker compose down          # Keep data
docker compose down -v       # Wipe database
```

---

## Environment Variables

All variables are pre-configured in `docker-compose.yml`. For local development or custom deployment, here is the complete reference:

### `.env.example`

```env
# ─── PostgreSQL ─────────────────────────────────────────
POSTGRES_DB=clinicpos
POSTGRES_USER=postgres
POSTGRES_PASSWORD=postgres123

# ─── .NET API ───────────────────────────────────────────
ASPNETCORE_ENVIRONMENT=Production
ConnectionStrings__DefaultConnection=Host=db;Port=5432;Database=clinicpos;Username=postgres;Password=postgres123
ConnectionStrings__Redis=redis:6379

# ─── JWT ────────────────────────────────────────────────
Jwt__Key=ClinicPOS-SecretKey-2024-MustBe32CharsLong!
Jwt__Issuer=ClinicPOS
Jwt__Audience=ClinicPOS-Client
Jwt__ExpireHours=8

# ─── RabbitMQ ───────────────────────────────────────────
RabbitMQ__Host=rabbitmq
RabbitMQ__Port=5672
RabbitMQ__Username=guest
RabbitMQ__Password=guest

# ─── Next.js Frontend ──────────────────────────────────
API_PROXY_URL=http://api:5000
```

| Variable | Description | Default |
|----------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string | `Host=db;Port=5432;...` |
| `ConnectionStrings__Redis` | Redis host:port | `redis:6379` |
| `Jwt__Key` | JWT signing key (min 32 chars) | `ClinicPOS-SecretKey-2024-MustBe32CharsLong!` |
| `Jwt__ExpireHours` | Token expiry in hours | `8` |
| `API_PROXY_URL` | Backend URL for Next.js proxy (server-side only) | `http://api:5000` |

---

## Seeded Users & How to Login

The database is **automatically seeded** on first startup with:

- **1 Tenant:** Aura Clinic (`aura-clinic`)
- **2 Branches:** Downtown, Riverside
- **3 Users:**

| Role | Username | Password | What They Can Do |
|------|----------|----------|------------------|
| **Admin** | `admin` | `P@ssw0rd123` | Full CRUD + Delete patients |
| **User** | `user` | `P@ssw0rd123` | Create, Read, Update patients |
| **Viewer** | `viewer` | `P@ssw0rd123` | Read-only access |

### How to Login

**Via Frontend:** Go to http://localhost:3000 → click "Admin" / "User" / "Viewer" quick-fill button → Sign In

**Via API:**
```bash
curl -s -X POST http://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"P@ssw0rd123"}'
```

The response includes a `token` field — use it as `Authorization: Bearer <token>` in subsequent requests.

---

## API Examples (curl)

### 1. Login (get JWT token)

```bash
# Login as admin
TOKEN=$(curl -s -X POST http://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"P@ssw0rd123"}' | grep -o '"token":"[^"]*"' | cut -d'"' -f4)

echo $TOKEN
```

### 2. List all patients

```bash
curl -s http://localhost:5001/api/patients \
  -H "Authorization: Bearer $TOKEN" | python3 -m json.tool
```

### 3. Create a patient

```bash
curl -s -X POST http://localhost:5001/api/patients \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Somchai",
    "lastName": "Jaidee",
    "phone": "089-123-4567",
    "email": "somchai@email.com",
    "dateOfBirth": "1990-05-15",
    "gender": "Male",
    "address": "123 Sukhumvit Road, Bangkok",
    "medicalNotes": "Allergic to penicillin"
  }' | python3 -m json.tool
```

### 4. Get a patient by ID

```bash
# Replace <patient-id> with the actual UUID from step 3
curl -s http://localhost:5001/api/patients/<patient-id> \
  -H "Authorization: Bearer $TOKEN" | python3 -m json.tool
```

### 5. Update a patient

```bash
curl -s -X PUT http://localhost:5001/api/patients/<patient-id> \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Somchai",
    "lastName": "Jaidee",
    "phone": "089-123-4567",
    "email": "somchai.updated@email.com",
    "dateOfBirth": "1990-05-15",
    "gender": "Male",
    "address": "456 Silom Road, Bangkok",
    "medicalNotes": "Allergic to penicillin, Diabetic"
  }' | python3 -m json.tool
```

### 6. Delete a patient (Admin only)

```bash
curl -s -X DELETE http://localhost:5001/api/patients/<patient-id> \
  -H "Authorization: Bearer $TOKEN"
```

### Error Examples

```bash
# Duplicate phone (409 Conflict)
# → {"message":"A patient with phone number '089-123-4567' already exists in this clinic."}

# Wrong password (401 Unauthorized)
# → {"message":"Invalid username or password."}

# Viewer tries to create (403 Forbidden)
# → {"message":"Invalid username or password."}

# Viewer tries to create (403 Forbidden)
# → 403 status code

### 7. Create a User (Admin only)
```bash
curl -s -X POST http://localhost:5001/api/users \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "newdoctor",
    "password": "DoctorPassword1!",
    "fullName": "Dr. Strange",
    "role": 1,
    "branchIds": ["b2c3d4e5-f6a7-8901-bcde-f12345678901"]
  }' | python3 -m json.tool
```
```

---

## How to Run Tests

```bash
# Via Docker (no local SDK needed)
docker compose run --rm api dotnet test /src/ClinicPOS.Tests/

# Or locally (requires .NET 10 SDK)
cd src/backend
dotnet test
```

### What the tests cover

| Test | What it verifies |
|------|-----------------|
| `GetAll_Returns_Only_Current_Tenant_Patients` | Tenant A cannot see Tenant B's patients |
| `Create_Rejects_Duplicate_Phone_Within_Same_Tenant` | Same phone in same clinic → 409 error |
| `Create_Allows_Duplicate_Phone_Across_Different_Tenants` | Same phone in different clinics → allowed |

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
| Auth | JWT Bearer | — |
| Tests | xUnit + NSubstitute | — |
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
    │   ├── ClinicPOS.Application/     # DTOs, Services, Business Logic
    │   ├── ClinicPOS.Infrastructure/  # EF Core, Redis, Seeder
    │   ├── ClinicPOS.Api/             # Controllers, Middleware
    │   └── ClinicPOS.Tests/           # xUnit + NSubstitute
    └── frontend/
        ├── Dockerfile
        └── src/
            ├── app/                   # Next.js App Router pages
            │   └── api/[...path]/     # API proxy route handler
            └── lib/                   # API client & auth helpers
```

---

## License

MIT
