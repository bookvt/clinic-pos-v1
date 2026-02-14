# AI Prompts — Clinic POS Platform (v1)

This document lists the prompts and logic refinements used to generate this codebase.

---

## Early Prompts (Conversation Flow)

### Prompt 1 — Initial Request

> Build "Clinic POS Platform (v1)" with strict Tenant Isolation using the following stack:
> - .NET 10 Web API with Entity Framework Core
> - PostgreSQL for database
> - Next.js (App Router) with Tailwind CSS for frontend
> - Redis for caching
> - RabbitMQ for messaging
> - Docker Compose for orchestration
>
> Requirements:
> 1. Multi-tenant architecture with strict data isolation
> 2. Patient management (CRUD) with unique phone validation per tenant
> 3. JWT-based authentication with Role-Based Access Control (Admin, User, Viewer)
> 4. Redis caching for patient lists with tenant-scoped keys
> 5. Database seeding with default tenant, branches, and users
> 6. Comprehensive documentation (README.md, AI_PROMPTS.md)
> 7. Automated unit tests

### Prompt 2 — Architecture Clarification

> Use Clean Architecture with 4 layers:
> - **Domain** — Entities, Enums, Interfaces (zero dependencies)
> - **Application** — DTOs, Services, Business Logic (depends on Domain)
> - **Infrastructure** — EF Core, Redis, Repositories (depends on Application + Domain)
> - **API** — Controllers, Middleware (depends on all layers)
>
> Enforce tenant isolation via EF Core Global Query Filters, not manual WHERE clauses.

### Prompt 3 — Frontend Design Direction

> Create a premium, modern UI with:
> - Dark theme with glassmorphism effects
> - Gradient accents (indigo to purple palette)
> - RBAC-aware rendering (hide action buttons based on user role)
> - Quick-fill credential buttons on login page for easy testing

### Prompt 4 — Docker & Deployment

> Orchestrate everything with Docker Compose:
> - PostgreSQL, Redis, RabbitMQ as infrastructure services
> - .NET API and Next.js frontend as application services
> - Health checks and dependency ordering
> - Multi-stage Dockerfiles for optimized images

### Prompt 5 — Testing Requirements

> Write 3 xUnit tests with NSubstitute mocks covering:
> 1. Tenant scoping — GetAll only returns current tenant's patients
> 2. Same-tenant phone duplication — should be rejected
> 3. Cross-tenant phone duplication — should be allowed

### Prompt 6 — Follow-up Fixes

> During Docker verification, the following issues were encountered and fixed iteratively:
> - "Port 5000 is already in use" → Changed API host port to 5001 (macOS AirPlay conflict)
> - "Relation 'Tenants' does not exist" → Replaced `MigrateAsync` with `EnsureCreatedAsync` + `IgnoreQueryFilters`
> - "Failed to fetch" in browser → Created Next.js API route handler proxy (`src/app/api/[...path]/route.ts`) to replace `rewrites()` which don't support runtime env vars in standalone mode
> - "Missing /app/public" → Created `public/manifest.json`

---

## Primary Prompt

> **Role:** Expert Full-Stack Developer (.NET 10, Next.js, Multi-tenancy)
>
> **Task:** Build a "Clinic POS Platform (v1)" with strict Tenant Isolation.
>
> **Technical Stack:** .NET 10 Web API, Entity Framework Core, PostgreSQL, Next.js (App Router), Tailwind CSS, Redis, RabbitMQ, Docker Compose.
>
> **Core Requirements:**
> - Tenant-Safe Architecture with EF Core Global Query Filters
> - Patient Management CRUD with duplicate phone validation per tenant
> - JWT-based Auth & RBAC (Admin, User, Viewer)
> - Database seeder (1 Tenant, 2 Branches, 3 Users)
> - Redis caching with key pattern `tenant:{id}:patients`
> - Docker Compose orchestrating App, DB, Redis, RabbitMQ
> - 3 xUnit/NSubstitute tests for tenant scoping and phone validation
> - README with architecture, API docs, and default credentials
> - AI_PROMPTS.md documenting the generation process

---

## Logic Refinements Made by AI

### 1. Tenant Resolution Strategy
**Decision:** Extract TenantId from JWT claims (primary) with `X-Tenant-Id` header fallback.
**Rationale:** JWT claims are the secure default for production. The header fallback enables testing without auth (e.g., Postman, integration tests). The middleware sets the tenant early in the pipeline so EF Core's Global Query Filters have the context they need.

### 2. Login Cross-Tenant Search
**Decision:** Use `IgnoreQueryFilters()` during login to search across all tenants.
**Rationale:** At login time, the user hasn't been authenticated yet, so no TenantId is available. We intentionally bypass the query filter for username lookup only, then include TenantId in the JWT claims for all subsequent requests.

### 3. EF Core Global Query Filters vs. Manual Filtering
**Decision:** Apply `HasQueryFilter(e => e.TenantId == _tenantService.GetCurrentTenantId())` on all tenant-scoped entities.
**Rationale:** Global Query Filters enforce isolation at the ORM level, making it impossible for developers to accidentally query cross-tenant data. This is more secure than manual `WHERE` clauses in repositories.

### 4. Phone Uniqueness — Composite Index
**Decision:** Created a composite unique index on `(TenantId, Phone)` rather than just `Phone`.
**Rationale:** The business rule is "no duplicate phone within the same tenant." A composite index enforces this at the database level (defense in depth), while the application-level check in `PatientService` provides a user-friendly error message.

### 5. Redis Cache Key Design
**Decision:** Key pattern `tenant:{tenantId}:patients` with 10-minute TTL and aggressive invalidation.
**Rationale:** Tenant-scoped keys prevent cache poisoning across tenants. The short TTL balances freshness vs. performance. Any mutation (create/update/delete) invalidates the cache immediately to prevent stale reads.

### 6. RBAC Role Hierarchy
**Decision:** Three roles with incremental permissions:
- **Viewer:** Read-only (GET endpoints)
- **User:** CRUD minus delete (GET, POST, PUT)
- **Admin:** Full control (GET, POST, PUT, DELETE)

**Rationale:** Follows principle of least privilege. Delete is destructive and should be admin-only. Viewers are commonly used for reporting or audit roles.

### 7. Frontend Dark Glassmorphism Theme
**Decision:** Used a dark theme with glassmorphism cards, gradient accents, and Inter font.
**Rationale:** Modern medical/clinic software benefits from a premium feel. Dark themes reduce eye strain during extended use. Glassmorphism adds depth without heavy drop shadows.

### 8. Password Hashing
**Decision:** Used BCrypt with default work factor.
**Rationale:** BCrypt is the industry standard for password hashing, with built-in salt and configurable work factor. This is preferred over SHA-256 or HMAC-based approaches for password storage.

### 9. Docker Health Checks & Dependency Order
**Decision:** Added health checks to PostgreSQL, Redis, and RabbitMQ with `condition: service_healthy` on the API service.
**Rationale:** Prevents the API from starting before its dependencies are ready, which would cause connection failures during database seeding and initial requests.

### 10. Test Design — Three Core Scenarios
**Decision:** Three focused unit tests covering:
1. Tenant data isolation via GetAll
2. Same-tenant phone duplication rejection
3. Cross-tenant phone duplication allowance

**Rationale:** These tests cover the two most critical business invariants (tenant isolation and phone uniqueness). NSubstitute mocks allow testing service logic without a real database.

### 11. User Management & UI Polish
**Decision:** Implemented `UserService` with BCrypt hashing and `UsersController` (Admin-only).
**Rationale:** Critical for real-world usage where admins need to onboard staff. 

**Decision:** Polished User Management UI with glassmorphism and gradients.
**Rationale:** Ensures the "Admin" area feels as premium as the rest of the application, maintaining visual consistency (gradients, blurred backdrops).

---

## Iterative Refinements

1. **Initial scaffold** → Created folder structure and solution file
2. **Domain first** → Built entities and interfaces before any infrastructure
3. **Infrastructure** → Implemented EF Core context with query filters, then repositories
4. **Application services** → Business logic with cache integration
5. **API layer** → Controllers with `[Authorize]` attributes for RBAC
6. **Tests** → Verified core invariants with NSubstitute mocks
7. **Frontend** → Premium UI with RBAC-aware rendering
8. **Docker** → Multi-stage builds with health checks
9. **Documentation** → README with full API specs and architecture diagram
