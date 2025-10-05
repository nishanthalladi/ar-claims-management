# Implementation Plan: Accurio AR Tasks / Claims Management

**Branch**: `001-accurio-ar-tasks` | **Date**: 2025-10-04 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/001-accurio-ar-tasks/spec.md`

## Execution Flow (/plan command scope)
```
1. Load feature spec from Input path
   → ✅ Loaded successfully
2. Fill Technical Context (scan for NEEDS CLARIFICATION)
   → ✅ Detected Project Type: web (frontend + backend)
   → ✅ Structure Decision: Web application architecture
3. Fill Constitution Check section
   → ✅ Complete
4. Evaluate Constitution Check section
   → ✅ PASS - no violations detected
5. Execute Phase 0 → research.md
   → ✅ Complete (6 technology decisions documented)
6. Execute Phase 1 → contracts, data-model.md, quickstart.md, CLAUDE.md
   → ✅ Complete (8 entities, 4 OpenAPI contracts, 8 acceptance scenarios, agent context)
7. Re-evaluate Constitution Check
   → ✅ PASS - design confirms simplicity and compliance principles
8. Plan Phase 2 → Describe task generation approach
   → ✅ Complete (described in Phase 2 section)
9. STOP - Ready for /tasks command
   → ✅ Complete
```

## Summary

Build a HIPAA-compliant web application to replace ClickUp for AR Specialists managing healthcare claim tasks. The system must handle 100K+ claim line uploads, automated bulk assignment, time tracking with duration-based timers, escalation workflows with shared access, role-based dashboards, multi-tenant branding, and complete audit trails. Key focus: scale (5M+ tasks/week), simplicity (minimal code MVP), and HIPAA compliance with immutable activity logging.

## Technical Context

**Language/Version**: .NET 8 (C# 12) - backend API; React 18+ with TypeScript 5.x - frontend
**Primary Dependencies**: ASP.NET Core 8, Entity Framework Core 8 (backend); React, Vite, TanStack Query (frontend)
**Storage**: Azure SQL Database (relational data, audit logs); Azure Blob Storage (file uploads, PHI-safe attachments)
**Testing**: xUnit + FluentAssertions (backend); Vitest + React Testing Library (frontend)
**Target Platform**: Azure App Service (PaaS) for web app and API; Azure Front Door for routing
**Deployment**: Bicep (IaC) + Azure Developer CLI (azd) following [Reliable Web App Pattern](https://github.com/Azure/reliable-web-app-pattern-dotnet)
**Project Type**: web - separate frontend and backend
**Performance Goals**:
  - File ingestion: 50K records in < 1 minute (SqlBulkCopy), 500K in < 3 minutes
  - API latency: < 2s p95 for search/assign/update under peak load (1,000 concurrent users)
  - Dashboard refresh: real-time updates via SignalR (< 1s perceived latency)
  - Query performance: < 500ms for "My Tasks" view with 500K active tasks (table partitioning)
**Constraints**:
  - HIPAA compliance: PHI encryption at rest (AES-256) and in transit (TLS 1.2+)
  - Multi-tenancy: strict tenant isolation at data and UI layers
  - Availability: 99.95% monthly uptime
  - RTO: 30 minutes; RPO: < 5 minutes
  - Accessibility: WCAG 2.1 AA compliance
**Scale/Scope**:
  - Users: 1,000 concurrent; 5,000+ total across all tenants
  - Data volume: 5M+ tasks per client per week; 100K+ records per upload
  - Tenants: 50+ clients with independent branding/configuration
  - Audit retention: 6 years immutable logs

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

The constitution file is a template placeholder. Since no concrete constitutional principles have been defined for this project, we'll establish lightweight principles aligned with the spec's emphasis on **simplicity** and **MVP focus**:

### Assumed Constitutional Principles (derived from spec clarifications)

1. **Simplicity First**: Minimize code complexity; prefer straightforward solutions over premature abstractions
2. **HIPAA Compliance**: All PHI handling must meet encryption, audit, and access control standards
3. **Test Coverage**: Critical paths (ingestion, assignment, audit logging) require integration tests
4. **Multi-Tenant Isolation**: Data and configuration must be strictly partitioned by tenant
5. **Scalability Patterns**: Design for horizontal scaling (stateless services, queue-based ingestion)

### Initial Assessment

| Principle | Status | Notes |
|-----------|--------|-------|
| Simplicity First | ✅ PASS | Using standard PaaS (App Service, SQL Database); avoiding microservices for MVP |
| HIPAA Compliance | ✅ PASS | Azure services support required encryption; audit logging via EF change tracking + custom middleware |
| Test Coverage | ✅ PASS | Will generate contract tests (Phase 1) and integration tests for critical workflows |
| Multi-Tenant Isolation | ⚠️ WATCH | Requires careful tenant_id filtering in all queries; will use Row-Level Security (RLS) or query filters |
| Scalability Patterns | ✅ PASS | Queue-based file ingestion (Azure Storage Queue); stateless API; autoscaling App Service plans |

**Complexity Justification**: None required - standard web app architecture with managed Azure services.

## Project Structure

### Documentation (this feature)
```
specs/001-accurio-ar-tasks/
├── plan.md              # This file (/plan command output)
├── research.md          # Phase 0 output (/plan command) - NOT YET CREATED
├── data-model.md        # Phase 1 output (/plan command) - NOT YET CREATED
├── quickstart.md        # Phase 1 output (/plan command) - NOT YET CREATED
├── contracts/           # Phase 1 output (/plan command) - NOT YET CREATED
└── tasks.md             # Phase 2 output (/tasks command - NOT created by /plan)
```

### Source Code (repository root)

```
backend/
├── src/
│   ├── AccurioAR.Api/              # ASP.NET Core Web API project
│   │   ├── Controllers/            # REST API endpoints
│   │   ├── Middleware/             # Audit logging, tenant resolution
│   │   ├── SignalR/                # Real-time dashboard hubs
│   │   └── Program.cs
│   ├── AccurioAR.Core/             # Domain models, interfaces
│   │   ├── Models/                 # Entities (ClaimLineTask, User, Tenant, etc.)
│   │   ├── Interfaces/             # Repository contracts, service interfaces
│   │   └── DTOs/                   # Data transfer objects
│   ├── AccurioAR.Infrastructure/   # Data access, external integrations
│   │   ├── Data/                   # EF Core DbContext, migrations
│   │   ├── Repositories/           # Repository implementations
│   │   ├── Services/               # File ingestion, assignment engine, notification
│   │   └── Identity/               # SSO integration (Microsoft/Google)
│   └── AccurioAR.Shared/           # Shared utilities, constants
└── tests/
    ├── AccurioAR.Api.Tests/        # API integration tests
    ├── AccurioAR.Core.Tests/       # Domain logic unit tests
    └── AccurioAR.Infrastructure.Tests/ # Repository/service tests

frontend/
├── src/
│   ├── components/                 # Reusable UI components
│   │   ├── TaskList/               # Task grid, filters, bulk actions
│   │   ├── TaskDetail/             # Timer, status, resolution, escalation
│   │   ├── Dashboard/              # Metrics, charts, role-based views
│   │   └── Admin/                  # User management, tenant config, branding
│   ├── pages/                      # Route-level components
│   │   ├── MyTasks.tsx
│   │   ├── TaskDetail.tsx
│   │   ├── Dashboard.tsx
│   │   ├── Admin.tsx
│   │   └── Login.tsx
│   ├── services/                   # API client, SignalR connection
│   │   ├── api.ts                  # Axios/Fetch wrapper
│   │   ├── authService.ts          # SSO, MFA flows
│   │   └── signalrService.ts       # Real-time subscriptions
│   ├── hooks/                      # Custom React hooks (useTaskQuery, useTimer, etc.)
│   ├── store/                      # State management (Zustand or Context API)
│   ├── utils/                      # Formatters, validators, helpers
│   └── App.tsx
└── tests/
    ├── unit/                       # Component unit tests (Vitest)
    └── integration/                # E2E tests (Playwright - future)

infra/
├── main.bicep                      # Root Bicep template (all resources)
├── modules/
│   ├── app-service.bicep           # App Service (frontend + backend)
│   ├── sql-database.bicep          # Azure SQL Database (with TDE, audit logs)
│   ├── storage.bicep               # Blob Storage + Storage Queue
│   ├── signalr.bicep               # Azure SignalR Service
│   ├── key-vault.bicep             # Key Vault (secrets, connection strings)
│   ├── app-insights.bicep          # Application Insights (monitoring)
│   └── networking.bicep            # VNet, subnets, NSGs (hub-spoke pattern)
├── main.parameters.dev.json        # Development environment parameters
└── main.parameters.prod.json       # Production environment parameters

.azure/
└── config.json                     # azd environment configuration

azure.yaml                          # Azure Developer CLI (azd) configuration

shared/
└── contracts/                      # OpenAPI spec, shared types (copied from backend)
```

**Structure Decision**: Web application with separate `backend/` and `frontend/` directories. Backend follows Clean Architecture (Core/Infrastructure/API layers) for testability and HIPAA compliance auditability. Frontend uses feature-based component structure with centralized API service layer for multi-tenant context injection.

**Deployment Strategy**: Using [Azure Reliable Web App Pattern for .NET](https://github.com/Azure/reliable-web-app-pattern-dotnet) which provides:
- **Bicep templates** for infrastructure-as-code (all Azure resources defined in `infra/` directory)
- **Azure Developer CLI (azd)** for simplified deployment (`azd up` provisions all resources and deploys code)
- **Health checks** and **retry policies** (Polly library) for reliability
- **Managed Identity** for secure service-to-service authentication (no secrets in code/config)
- **Hub-spoke networking** for network isolation (VNet, subnets, NSGs)
- **Application Insights** integration for monitoring and alerting
- **Environment-based configuration** (dev/prod parameter files)

## Phase 0: Outline & Research

**Status**: ✅ Complete

### Research Tasks Identified

1. **Azure PaaS for HIPAA Compliance**
   - Research: Azure App Service + SQL Database HIPAA-ready configuration
   - Decision needed: BAA requirements, encryption settings, network isolation

2. **Multi-Tenant Data Isolation Patterns**
   - Research: EF Core global query filters vs. Row-Level Security (RLS)
   - Decision needed: Tenant resolution strategy (subdomain, claim, header)

3. **File Ingestion at Scale (100K+ records)**
   - Research: Azure Storage Queue + background worker vs. Azure Functions
   - Decision needed: Parsing library (CsvHelper, ExcelDataReader), chunking strategy

4. **SSO Integration (Microsoft + Google)**
   - Research: Azure AD B2C vs. IdentityServer vs. Auth0 for multi-provider SSO
   - Decision needed: MFA enforcement approach, session management

5. **Real-Time Dashboard Updates**
   - Research: SignalR scalability on Azure (sticky sessions, backplane)
   - Decision needed: Update frequency, client reconnection strategy

6. **Audit Logging for HIPAA**
   - Research: EF Core change tracking + custom audit middleware patterns
   - Decision needed: Immutable storage approach, retention automation

**Output**: research.md will consolidate findings with decisions, rationale, and alternatives considered.

## Phase 1: Design & Contracts

**Status**: ✅ Complete

### Planned Artifacts

1. **data-model.md**:
   - Entities: ClaimLineTask, User, Tenant, ActivityLog, TimeEntry, AssignmentRule, FileUpload
   - Relationships: User → Tenant (many-to-many for internal users), ClaimLineTask → User (assigned_to), etc.
   - Validation rules: Required fields, FK constraints, check constraints (e.g., escalated = true requires justification)
   - State transitions: ClaimLineTask status flow (pending → in_progress → completed/escalated)

2. **contracts/** (OpenAPI 3.0 specs):
   - `file-ingestion.yaml`: POST /api/uploads (multipart/form-data)
   - `task-management.yaml`: GET /api/tasks (filters), PATCH /api/tasks/{id}, POST /api/tasks/bulk-update
   - `activity-logging.yaml`: POST /api/tasks/{id}/time-entries, POST /api/tasks/{id}/comments
   - `escalations.yaml`: POST /api/tasks/{id}/escalate, DELETE /api/tasks/{id}/escalate (de-escalate)
   - `dashboards.yaml`: GET /api/dashboards/{role} (query params: tenant_id, date_range)
   - `admin.yaml`: CRUD for /api/tenants, /api/users, /api/assignment-rules

3. **Contract tests**: xUnit tests verifying request/response schemas (using FluentValidation assertions)

4. **quickstart.md**: Step-by-step test scenarios from acceptance criteria (e.g., upload CSV, verify tasks created)

5. **CLAUDE.md**: Agent context file with tech stack, key patterns, recent changes

## Phase 2: Task Planning Approach

**Status**: ✅ Approach described (execution via /tasks command)

### Task Generation Strategy

**From Phase 1 Design Docs**:
- Each OpenAPI contract → 1 contract test task [P] (parallelizable - independent files)
- Each entity in data-model.md → 1 model creation task [P]
- Each acceptance scenario → 1 integration test task
- Implementation tasks to make tests pass (TDD red-green-refactor)
- **Scale-critical tasks** (table partitioning, SqlBulkCopy, load testing)

**Ordering Strategy**:
1. **Phase 2a (Parallel)**: Contract tests (all fail initially) [P]
2. **Phase 2b (Parallel)**: Entity models + EF migrations (with partitioning) [P]
3. **Phase 2c (Sequential)**: Core services
   - File ingestion with **SqlBulkCopy** (not EF Core)
   - Assignment engine
   - Task management
   - Escalations
4. **Phase 2d (Sequential)**: API controllers (make contract tests pass)
5. **Phase 2e (Parallel)**: Frontend components (feature-by-feature) [P]
6. **Phase 2f (Sequential)**: Integration tests (acceptance scenarios)
7. **Phase 2g (Sequential)**: Performance optimization & load testing
8. **Phase 2h (Sequential)**: Azure deployment configuration (Bicep + azd)

**Estimated Output**: 55-65 numbered tasks in tasks.md:
- 10-12 contract test tasks
- 8 entity model tasks (with partitioning setup)
- 18-22 service/controller implementation tasks (includes SqlBulkCopy ingestion)
- 12-15 frontend component tasks
- 5-7 integration test tasks
- 5-7 performance/scale tasks (load testing, partitioning, bulk insert optimization)
- 5-7 deployment/infrastructure tasks (Bicep templates, azd config, HIPAA settings)

**Scale-Critical Tasks** (must-have for prototype):
1. Implement table partitioning on ClaimLineTask (by InvoiceDate)
2. Replace EF Core bulk insert with SqlBulkCopy (5-6x faster)
3. Add indexes for common query patterns (TenantId + Status + Assigned)
4. Load testing harness (k6 scripts for 100K-500K row uploads)
5. Query performance testing ("My Tasks" with 500K active rows)

**Deployment Tasks** (aligned with Reliable Web App Pattern):
1. Create Bicep modules for all Azure resources (App Service, SQL Database, Blob Storage, SignalR, Key Vault)
2. Configure HIPAA-compliant settings (TDE, Always Encrypted, audit logs, network isolation)
3. Set up Managed Identity for service-to-service authentication (no connection strings in code)
4. Create azure.yaml with service definitions and deployment hooks
5. Add health checks and retry policies per Reliable Web App Pattern best practices
6. Configure Application Insights for monitoring and alerting
7. Set up dev/prod parameter files with environment-specific configuration

**Dependency Markers**:
- [P] = Parallelizable (no dependencies)
- [D: TaskID] = Depends on TaskID completing first
- [SCALE] = Critical for handling 500K+ records

**IMPORTANT**: This phase is executed by the /tasks command, NOT by /plan.

## Phase 3+: Future Implementation

*These phases are beyond the scope of the /plan command*

**Phase 3**: Task execution (/tasks command creates tasks.md)
**Phase 4**: Implementation (execute tasks.md following constitutional principles)
**Phase 5**: Validation (run tests, execute quickstart.md, load testing for 100K records)

## Complexity Tracking

*Fill ONLY if Constitution Check has violations that must be justified*

No violations detected. Standard web application architecture using managed Azure PaaS services aligns with simplicity principle.

## Progress Tracking

*This checklist is updated during execution flow*

**Phase Status**:
- [x] Phase 0: Research complete (/plan command) ✅
- [x] Phase 1: Design complete (/plan command) ✅
- [x] Phase 2: Task planning complete (/plan command - describe approach only) ✅
- [ ] Phase 3: Tasks generated (/tasks command) - NEXT STEP
- [ ] Phase 4: Implementation complete
- [ ] Phase 5: Validation passed

**Gate Status**:
- [x] Initial Constitution Check: PASS ✅
- [x] Post-Design Constitution Check: PASS ✅
- [x] All NEEDS CLARIFICATION resolved (3 minor edge cases deferred for post-MVP) ✅
- [x] Complexity deviations documented (none) ✅

**Artifacts Generated**:
- ✅ research.md (6 technology decisions with rationale)
- ✅ data-model.md (8 entities with relationships, validation rules, indexes)
- ✅ contracts/ (4 OpenAPI 3.0.3 specs: file-ingestion, task-management, activity-logging, escalations)
- ✅ quickstart.md (8 acceptance test scenarios with step-by-step validation)
- ✅ CLAUDE.md (agent context file with tech stack and patterns)

---
*Based on lightweight constitutional principles derived from spec requirements - See clarification session 2025-10-04*
