# Tasks: Accurio AR Tasks / Claims Management

**Input**: Design documents from `/specs/001-accurio-ar-tasks/`
**Prerequisites**: plan.md, research.md, data-model-revised.md, contracts/, quickstart.md

## Execution Flow (main)
```
1. Load plan.md from feature directory
   → ✅ Loaded: .NET 8 backend + React 18 frontend
   → ✅ Extract: tech stack, Azure PaaS, Bicep deployment
2. Load design documents:
   → ✅ data-model-revised.md: 8 entities (ClaimLineTask with 88 columns)
   → ✅ contracts/: 4 OpenAPI specs (file-ingestion, task-management, activity-logging, escalations)
   → ✅ quickstart.md: 8 acceptance test scenarios
   → ✅ research.md: 6 technology decisions (SqlBulkCopy, SignalR, EF Core, etc.)
3. Generate tasks by category:
   → Setup: .NET solution, React app, dependencies
   → Tests: 4 contract tests, 8 integration tests
   → Core: 8 entity models, 6 services, 4 API controllers
   → Integration: DbContext, migrations, middleware, SignalR
   → Frontend: 8 component groups, API client, routing
   → Polish: Unit tests, performance tests, load testing
   → Deployment: 7 Bicep modules, azd config
4. Apply task rules:
   → Different files = mark [P] for parallel
   → Same file = sequential (no [P])
   → Tests before implementation (TDD)
5. Total tasks: 62 numbered tasks (T001-T062)
6. Validation:
   → ✅ All 4 contracts have tests
   → ✅ All 8 entities have model tasks
   → ✅ All tests come before implementation
   → ✅ Scale-critical tasks included (SqlBulkCopy, partitioning, load tests)
```

## Format: `[ID] [P?] Description`
- **[P]**: Can run in parallel (different files, no dependencies)
- **[SCALE]**: Critical for handling 500K+ records
- Include exact file paths in descriptions

## Path Conventions
**Web app structure**: `backend/src/` and `frontend/src/`
- Backend: Clean Architecture (Core, Infrastructure, Api projects)
- Frontend: Component-based React with feature folders
- Infrastructure: `infra/` for Bicep templates

---

## Phase 3.1: Setup & Project Initialization

- [ ] **T001** Create solution structure with `backend/`, `frontend/`, `infra/` directories per plan.md
  ```
  Create:
  - backend/src/AccurioAR.Api/
  - backend/src/AccurioAR.Core/
  - backend/src/AccurioAR.Infrastructure/
  - backend/src/AccurioAR.Shared/
  - backend/tests/AccurioAR.Api.Tests/
  - backend/tests/AccurioAR.Core.Tests/
  - backend/tests/AccurioAR.Infrastructure.Tests/
  - frontend/src/
  - frontend/tests/
  - infra/modules/
  - shared/contracts/
  ```

- [ ] **T002** Initialize .NET 8 solution with 4 projects (Api, Core, Infrastructure, Shared) and 3 test projects
  ```
  Run from backend/:
  dotnet new sln -n AccurioAR
  dotnet new webapi -n AccurioAR.Api -o src/AccurioAR.Api
  dotnet new classlib -n AccurioAR.Core -o src/AccurioAR.Core
  dotnet new classlib -n AccurioAR.Infrastructure -o src/AccurioAR.Infrastructure
  dotnet new classlib -n AccurioAR.Shared -o src/AccurioAR.Shared
  dotnet new xunit -n AccurioAR.Api.Tests -o tests/AccurioAR.Api.Tests
  dotnet new xunit -n AccurioAR.Core.Tests -o tests/AccurioAR.Core.Tests
  dotnet new xunit -n AccurioAR.Infrastructure.Tests -o tests/AccurioAR.Infrastructure.Tests
  Add all projects to solution
  ```

- [ ] **T003** [P] Install backend dependencies: EF Core 8, FluentValidation, CsvHelper, Azure SDKs, SignalR
  ```
  Package references for AccurioAR.Infrastructure:
  - Microsoft.EntityFrameworkCore.SqlServer (8.x)
  - Microsoft.EntityFrameworkCore.Design (8.x)
  - Azure.Storage.Blobs
  - Azure.Storage.Queues
  - Azure.Identity
  - CsvHelper
  Package references for AccurioAR.Api:
  - Microsoft.AspNetCore.SignalR (8.x)
  - FluentValidation.AspNetCore
  - Microsoft.AspNetCore.Authentication.JwtBearer
  Package references for tests:
  - FluentAssertions
  - Moq
  - Microsoft.AspNetCore.Mvc.Testing
  ```

- [ ] **T004** [P] Initialize React 18 frontend with Vite, TypeScript, TanStack Query, Zustand
  ```
  Run from root:
  npm create vite@latest frontend -- --template react-ts
  cd frontend
  npm install @tanstack/react-query zustand axios react-router-dom @microsoft/signalr
  npm install -D vitest @testing-library/react @testing-library/jest-dom
  ```

- [ ] **T005** [P] Configure ESLint, Prettier for backend (dotnet format) and frontend (ESLint + Prettier)
  ```
  Backend: Create .editorconfig with C# coding standards
  Frontend: Create .eslintrc.json and .prettierrc.json
  Add format scripts to package.json
  ```

---

## Phase 3.2: Tests First (TDD) ⚠️ MUST COMPLETE BEFORE 3.3

**CRITICAL: These tests MUST be written and MUST FAIL before ANY implementation**

### Contract Tests (from contracts/)

- [ ] **T006** [P] Contract test for file-ingestion.yaml: POST /api/uploads, GET /api/uploads/{id}/status
  ```
  File: backend/tests/AccurioAR.Api.Tests/ContractTests/FileIngestionContractTests.cs
  - Test POST /api/uploads with valid CSV (multipart/form-data)
  - Test GET /api/uploads/{id}/status returns processing status
  - Assert request/response schemas match OpenAPI spec
  - Use WebApplicationFactory for integration testing
  ```

- [ ] **T007** [P] Contract test for task-management.yaml: GET /api/tasks, PATCH /api/tasks/{id}, POST /api/tasks/bulk-update
  ```
  File: backend/tests/AccurioAR.Api.Tests/ContractTests/TaskManagementContractTests.cs
  - Test GET /api/tasks with filters (TenantId, Status, AssignedTo, Priority)
  - Test PATCH /api/tasks/{id} updates status/priority
  - Test POST /api/tasks/bulk-update with 10 task IDs
  - Assert response schemas match OpenAPI spec
  ```

- [ ] **T008** [P] Contract test for activity-logging.yaml: POST /api/tasks/{id}/time-entries, POST /api/tasks/{id}/comments
  ```
  File: backend/tests/AccurioAR.Api.Tests/ContractTests/ActivityLoggingContractTests.cs
  - Test POST /api/tasks/{id}/time-entries creates time entry
  - Test POST /api/tasks/{id}/comments adds comment to task
  - Assert audit log entries created
  ```

- [ ] **T009** [P] Contract test for escalations.yaml: POST /api/tasks/{id}/escalate, DELETE /api/tasks/{id}/escalate
  ```
  File: backend/tests/AccurioAR.Api.Tests/ContractTests/EscalationsContractTests.cs
  - Test POST /api/tasks/{id}/escalate with justification
  - Test DELETE /api/tasks/{id}/escalate (de-escalate)
  - Assert escalation timestamps and user IDs recorded
  ```

### Integration Tests (from quickstart.md)

- [ ] **T010** [P] Integration test: Scenario 1 - File ingestion and auto-assignment (50K records in < 5 min)
  ```
  File: backend/tests/AccurioAR.Api.Tests/IntegrationTests/FileIngestionIntegrationTests.cs
  - Upload test CSV with 50K rows
  - Verify processing completes in < 5 minutes
  - Assert all tasks created and assigned via round-robin rule
  - Use SqlBulkCopy performance target
  ```

- [ ] **T011** [P] Integration test: Scenario 2 - Task filtering and bulk updates (200 tasks)
  ```
  File: backend/tests/AccurioAR.Api.Tests/IntegrationTests/TaskFilteringIntegrationTests.cs
  - Create 200 test tasks
  - Filter by Priority=High, Client=Lincare
  - Bulk update 10 tasks to InProgress status
  - Assert audit log entries created
  ```

- [ ] **T012** [P] Integration test: Scenario 3 - Time tracking with timer (duration-based)
  ```
  File: backend/tests/AccurioAR.Api.Tests/IntegrationTests/TimeTrackingIntegrationTests.cs
  - Start timer on task
  - Wait 86 seconds (simulated)
  - Stop timer and save time entry
  - Assert duration = 86 seconds, Type = Timer
  ```

- [ ] **T013** [P] Integration test: Scenario 4 - Escalation workflow with shared access
  ```
  File: backend/tests/AccurioAR.Api.Tests/IntegrationTests/EscalationWorkflowIntegrationTests.cs
  - Escalate task with justification
  - Assert manager can view escalated task
  - Assert specialist still sees task in "My Tasks"
  - Verify notification sent
  ```

- [ ] **T014** [P] Integration test: Scenario 5 - Manager dashboard real-time metrics
  ```
  File: backend/tests/AccurioAR.Api.Tests/IntegrationTests/DashboardIntegrationTests.cs
  - Request manager dashboard for "This Week" + "Client: Lincare"
  - Assert metrics: task volumes, completion rate, throughput, escalations
  - Test SignalR push updates when task status changes
  ```

- [ ] **T015** [P] Integration test: Scenario 6 - Audit trail immutability
  ```
  File: backend/tests/AccurioAR.Api.Tests/IntegrationTests/AuditTrailIntegrationTests.cs
  - Create task, update status, add time entry
  - Query audit log
  - Assert all actions logged with timestamps, user IDs, IP addresses
  - Verify no DELETE/UPDATE APIs for audit entries
  ```

- [ ] **T016** [P] Integration test: Scenario 7 - Client user multi-tenancy isolation
  ```
  File: backend/tests/AccurioAR.Api.Tests/IntegrationTests/MultiTenancyIntegrationTests.cs
  - Login as client@lincare.test
  - Assert only Lincare data visible
  - Attempt to access other tenant's data via URL manipulation
  - Assert HTTP 403 Forbidden
  ```

- [ ] **T017** [P] Integration test: Scenario 8 - Tenant branding configuration
  ```
  File: backend/tests/AccurioAR.Api.Tests/IntegrationTests/TenantBrandingIntegrationTests.cs
  - Create new tenant with logo, colors, subdomain
  - Assert branding applied immediately
  - Update tenant colors
  - Assert changes reflected without logout
  ```

---

## Phase 3.3: Core Implementation - Models (ONLY after tests are failing)

- [x] **T018** [P] ClaimLineTask entity model in backend/src/AccurioAR.Core/Models/ClaimLineTask.cs (88 columns from data-model-revised.md)
  ```
  Include all 73 CSV columns + 15 system fields:
  - Patient Info: AccountNumber, CustomerId, CustomerName, DOB, InsuredId, etc.
  - Insurance: PayorGroup, PayorCode, PayorType, etc.
  - Billing: InvoiceNumber, InvoiceDate, ListPrice, AllowedAmount, BalanceDue, etc.
  - Service: ProductCode, ItemCode, HcpcsCode, Modifier1-4, etc.
  - Status: InvoiceStatus, LastTransaction, AuditFlag, ErrorFile, etc.
  - Denials: Denial1 through Denial13 (13 fields)
  - System: Id, TenantId, ClaimStatus, Priority, Escalated, CreatedAt, UpdatedAt, etc.
  Add computed properties: InvoiceAge, DosAge
  ```

- [x] **T019** [P] User entity model in backend/src/AccurioAR.Core/Models/User.cs
  ```
  Fields: Id, Email, FirstName, LastName, PasswordHash, MfaEnabled, CreatedAt, etc.
  Relationships: UserTenants (many-to-many), AssignedTasks (one-to-many)
  ```

- [x] **T020** [P] Tenant entity model in backend/src/AccurioAR.Core/Models/Tenant.cs
  ```
  Fields: Id, Name, Subdomain, LogoUrl, PrimaryColor, SecondaryColor, CreatedAt
  Relationships: Users (many-to-many), ClaimLineTasks (one-to-many)
  ```

- [x] **T021** [P] UserTenant join entity in backend/src/AccurioAR.Core/Models/UserTenant.cs
  ```
  Fields: UserId, TenantId, Role (enum: SystemAdmin, Manager, Specialist, ClientUser, Auditor)
  Composite primary key: (UserId, TenantId)
  ```

- [x] **T022** [P] ActivityLog entity model in backend/src/AccurioAR.Core/Models/ActivityLog.cs
  ```
  Fields: Id, TenantId, EntityType, EntityId, Action, UserId, Timestamp, OldValues (JSON), NewValues (JSON), IPAddress, UserAgent
  Immutable: No navigation properties for UPDATE/DELETE
  ```

- [x] **T023** [P] TimeEntry entity model in backend/src/AccurioAR.Core/Models/TimeEntry.cs
  ```
  Fields: Id, ClaimLineTaskId, UserId, DurationSeconds, Type (Timer/Manual), Notes, CreatedAt
  Relationship: ClaimLineTask (many-to-one)
  ```

- [x] **T024** [P] AssignmentRule entity model in backend/src/AccurioAR.Core/Models/AssignmentRule.cs
  ```
  Fields: Id, TenantId, Name, Method (enum: RoundRobin, Weighted, LeastLoaded), TargetUserIds (JSON array), IsActive, CreatedAt
  ```

- [x] **T025** [P] FileUpload entity model in backend/src/AccurioAR.Core/Models/FileUpload.cs
  ```
  Fields: Id, TenantId, FileName, BlobUri, Status (Pending/Processing/Completed/Failed), TotalRecords, SuccessfulRecords, FailedRecords, UploadedBy, UploadedAt, ProcessedAt, ErrorDetails (JSON)
  ```

---

## Phase 3.4: Core Implementation - Infrastructure

### Database Context & Migrations

- [x] **T026** Create AppDbContext in backend/src/AccurioAR.Infrastructure/Data/AppDbContext.cs
  ```
  Configure:
  - DbSet<ClaimLineTask>, DbSet<User>, DbSet<Tenant>, etc. for all 8 entities
  - Global query filter for TenantId on all tenant-scoped entities
  - EF Core interceptor for ActivityLog (SaveChanges override)
  - Fluent API configurations for relationships, indexes, encryption
  Dependencies: T018-T025 (all models must exist)
  ```

- [x] **T027** [SCALE] Configure table partitioning for ClaimLineTask in AppDbContext.OnModelCreating
  ```
  Add raw SQL migration for:
  - CREATE PARTITION FUNCTION PF_ClaimLineTask_InvoiceDate (monthly partitions for 6 years)
  - CREATE PARTITION SCHEME PS_ClaimLineTask_InvoiceDate
  - CREATE TABLE ClaimLineTask with CLUSTERED PK on (Id, InvoiceDate)
  See data-model-revised.md for full SQL script
  Dependencies: T026
  ```

- [x] **T028** [SCALE] Add 8 composite indexes for ClaimLineTask query optimization
  ```
  Indexes (see data-model-revised.md):
  1. IX_ClaimLineTask_TenantId_Status_AssignedTo_InvoiceDate
  2. IX_ClaimLineTask_TenantId_Priority_ClaimStatus
  3. IX_ClaimLineTask_TenantId_PayorCode_InvoiceStatus
  4. IX_ClaimLineTask_TenantId_Escalated_EscalatedAt
  5. IX_ClaimLineTask_InvoiceNumber_TenantId (UNIQUE)
  6. IX_ClaimLineTask_AccountNumber_TenantId
  7. IX_ClaimLineTask_LastWorkedDate (for hot/cold separation)
  8. IX_ActivityLog_TenantId_EntityId_Timestamp
  Use EF Core HasIndex() in AppDbContext
  Dependencies: T027
  ```

- [x] **T029** Create initial EF Core migration with all 8 entities + partitioning + indexes
  ```
  Run from backend/src/AccurioAR.Infrastructure:
  dotnet ef migrations add InitialCreate --startup-project ../AccurioAR.Api
  Review generated migration file
  Dependencies: T028
  ```

- [x] **T030** Seed test data: 2 tenants, 5 users, 1 assignment rule
  ```
  Create backend/src/AccurioAR.Infrastructure/Data/SeedData.cs
  Add tenants: Lincare, Test Hospital
  Add users: admin@accurioar.test, specialist@accurioar.test, manager@accurioar.test, client@lincare.test, auditor@accurioar.test
  Add assignment rule: Lincare Round-Robin
  Call from Program.cs on startup (dev environment only)
  Dependencies: T029
  ```

### Repositories

- [x] **T031** [P] IRepository<T> generic interface in backend/src/AccurioAR.Core/Interfaces/IRepository.cs
  ```
  Methods: GetByIdAsync, GetAllAsync, AddAsync, UpdateAsync, DeleteAsync, SaveChangesAsync
  ```

- [x] **T032** [P] Repository<T> generic implementation in backend/src/AccurioAR.Infrastructure/Repositories/Repository.cs
  ```
  Implement IRepository<T> with EF Core DbContext
  Apply tenant filter automatically via ITenantContext
  Dependencies: T031
  ```

- [x] **T033** [P] IClaimLineTaskRepository interface in backend/src/AccurioAR.Core/Interfaces/IClaimLineTaskRepository.cs
  ```
  Extend IRepository<ClaimLineTask> with:
  - GetByFiltersAsync(TenantId, Status, AssignedTo, Priority, PayorCode, InvoiceDateRange)
  - BulkUpdateStatusAsync(List<Guid> taskIds, ClaimStatus newStatus)
  - GetMyTasksAsync(UserId, TenantId) with pagination
  ```

- [x] **T034** ClaimLineTaskRepository implementation in backend/src/AccurioAR.Infrastructure/Repositories/ClaimLineTaskRepository.cs
  ```
  Implement IClaimLineTaskRepository
  Use LINQ with indexes for filter queries
  Optimize GetMyTasksAsync with field projection (return only 12 visible columns)
  Dependencies: T033
  ```

### Services

- [x] **T035** [SCALE] FileIngestionService in backend/src/AccurioAR.Infrastructure/Services/FileIngestionService.cs
  ```
  Methods:
  - UploadFileAsync(Stream, TenantId, UserId) → saves to Azure Blob, enqueues message
  - ProcessFileAsync(FileUploadId) → parses CSV with CsvHelper, uses SqlBulkCopy for insert
  - Use SqlBulkCopy instead of EF Core AddRange (5-6x faster)
  - Map all 73 CSV columns to ClaimLineTask columns
  - See research.md for SqlBulkCopy code pattern
  Performance target: 50K records in < 1 minute
  Dependencies: T026, T030
  ```

- [x] **T036** AssignmentService in backend/src/AccurioAR.Infrastructure/Services/AssignmentService.cs
  ```
  Methods:
  - AutoAssignAsync(List<ClaimLineTask>, TenantId) → applies assignment rules
  - Supports RoundRobin, Weighted, LeastLoaded methods
  - Updates AssignedTo field on tasks
  Called after file ingestion completes
  Dependencies: T035
  ```

- [x] **T037** [P] NotificationService in backend/src/AccurioAR.Infrastructure/Services/NotificationService.cs
  ```
  Methods:
  - SendEmailAsync(to, subject, body) → uses Azure SendGrid or SMTP
  - SendEscalationNotificationAsync(taskId, managerId)
  - SendFileProcessingCompleteAsync(uploadId, userId)
  ```

- [x] **T038** [P] AuditLogService in backend/src/AccurioAR.Infrastructure/Services/AuditLogService.cs
  ```
  Methods:
  - LogActivityAsync(entityType, entityId, action, oldValues, newValues, userId, ipAddress, userAgent)
  - GetAuditTrailAsync(entityId) → returns chronological list
  Called automatically by EF Core SaveChanges interceptor
  ```

### Middleware & Background Services

- [x] **T039** TenantResolutionMiddleware in backend/src/AccurioAR.Api/Middleware/TenantResolutionMiddleware.cs
  ```
  Extract subdomain from Request.Host
  Lookup TenantId from Tenant table by subdomain
  Set ITenantContext.TenantId for current request
  Throw 404 if subdomain not found
  Dependencies: T026
  ```

- [x] **T040** AuditLoggingMiddleware in backend/src/AccurioAR.Api/Middleware/AuditLoggingMiddleware.cs
  ```
  Capture HttpContext.Connection.RemoteIpAddress
  Capture HttpContext.Request.Headers["User-Agent"]
  Store in scoped IAuditContext for use by AuditLogService
  Dependencies: T038
  ```

- [x] **T041** FileProcessingBackgroundService in backend/src/AccurioAR.Api/BackgroundServices/FileProcessingBackgroundService.cs
  ```
  Implement IHostedService
  Dequeue messages from Azure Storage Queue
  Call FileIngestionService.ProcessFileAsync for each message
  Notify via SignalR when complete
  Dependencies: T035, T042
  ```

- [x] **T042** Configure SignalR hub in backend/src/AccurioAR.Api/SignalR/DashboardHub.cs
  ```
  Methods:
  - JoinTenantGroup(tenantId)
  - LeaveTenantGroup(tenantId)
  Broadcast task updates to clients subscribed to tenant group
  Use Azure SignalR Service for scale-out (see research.md)
  ```

---

## Phase 3.5: Core Implementation - API Controllers

- [x] **T043** FileIngestionController in backend/src/AccurioAR.Api/Controllers/FileIngestionController.cs
  ```
  Endpoints:
  - POST /api/uploads (multipart/form-data) → calls FileIngestionService.UploadFileAsync
  - GET /api/uploads/{id}/status → returns FileUpload entity with processing status
  Make contract test T006 pass
  Dependencies: T035
  ```

- [x] **T044** TaskManagementController in backend/src/AccurioAR.Api/Controllers/TaskManagementController.cs
  ```
  Endpoints:
  - GET /api/tasks (with filters) → calls IClaimLineTaskRepository.GetByFiltersAsync
  - GET /api/tasks/{id} → returns full 88-column ClaimLineTask
  - PATCH /api/tasks/{id} → updates status, priority, or other fields
  - POST /api/tasks/bulk-update → updates multiple tasks
  Make contract test T007 pass
  Dependencies: T034
  ```

- [x] **T045** ActivityLoggingController in backend/src/AccurioAR.Api/Controllers/ActivityLoggingController.cs
  ```
  Endpoints:
  - POST /api/tasks/{id}/time-entries → creates TimeEntry
  - POST /api/tasks/{id}/comments → creates ActivityLog entry with type=Comment
  - GET /api/tasks/{id}/audit-trail → returns ActivityLog entries for task
  Make contract test T008 pass
  Dependencies: T038
  ```

- [x] **T046** EscalationsController in backend/src/AccurioAR.Api/Controllers/EscalationsController.cs
  ```
  Endpoints:
  - POST /api/tasks/{id}/escalate → sets Escalated=true, EscalatedAt, EscalationJustification
  - DELETE /api/tasks/{id}/escalate → sets Escalated=false (de-escalate)
  - GET /api/escalations → returns all escalated tasks for tenant (manager view)
  Send notification via NotificationService
  Make contract test T009 pass
  Dependencies: T037
  ```

---

## Phase 3.6: Frontend Implementation

### API Client & Routing

- [x] **T047** API client with axios in frontend/src/services/api.ts
  ```
  Configure:
  - Base URL from environment variable
  - Tenant context in request headers (from subdomain)
  - JWT token in Authorization header
  - TanStack Query integration
  Export methods: uploadFile, getTasks, updateTask, escalateTask, etc.
  ```

- [x] **T048** SignalR client service in frontend/src/services/signalrService.ts
  ```
  Connect to backend SignalR hub on mount
  Subscribe to tenant-specific groups
  Emit events to React components when task updates received
  Reconnection logic on network failures
  Dependencies: T042
  ```

- [x] **T049** React Router setup in frontend/src/App.tsx
  ```
  Routes:
  - /login → Login page
  - / → My Workspace dashboard (specialist view, see mockup Screenshot 2)
  - /tasks → All Tasks list view (see mockup Screenshot 1)
  - /admin → Admin pages (users, tenants, assignment rules)
  - /audit → Audit Trail (auditor view)
  Protected routes with role-based access
  Layout: Left sidebar navigation (Dashboard, Tasks, Audit Log)
  ```

### Components

- [x] **T050** [P] Sidebar navigation in frontend/src/components/Layout/Sidebar.tsx
  ```
  Features (see mockup Screenshot 1):
  - Logo + "Accurio Workflow" branding at top
  - Navigation links: Dashboard, Tasks, Audit Log
  - Active state highlighting
  - Collapsible on mobile
  - Dark background (#1a1a1a or similar)
  Dependencies: T047
  ```

- [x] **T051** [P] TaskList component in frontend/src/components/TaskList/TaskList.tsx
  ```
  Features (see mockup Screenshot 1):
  - Data table with columns: Claim Number, Priority (colored badges), Status (badges), Progress (% bar), Client, Assigned To, Time Spent, Actions (View button)
  - Search bar: "Search by claim number or client..."
  - Client filter dropdown with options (Healthcare Plus, MediCare Services, WellCare Group, Prime Health Network)
  - Status filter dropdown: "All Statuses"
  - Red "Upload Tasks" button (primary action, top right)
  - Top right: Role selector dropdown (Admin/AR Specialist/Manager), dark mode toggle, user icon
  - Priority badges: High (red), Medium (orange), Low (gray)
  - Status badges: Pending (gray), In Progress (orange), Escalated (red), Completed (gray)
  - Progress bars: visual % indicator (0%, 60%, 75%, 100%)
  - Time Spent: duration format (0m, 30m, 95m, 62m, 120m)
  - Pagination (50 tasks per page)
  - Real-time updates via SignalR
  Dependencies: T047
  ```

- [x] **T052** [P] TaskDetailModal component in frontend/src/components/TaskDetail/TaskDetailModal.tsx
  ```
  Features (see mockup Screenshots 3 & 4):
  - Modal overlay (not full page), centered, white background
  - Header shows: Claim Number (CLM-2024-001234), Client (Healthcare Plus)
  - Priority badge (high/red), Status (pending)
  - Timer section: "Time Tracking" label, duration display (0m), red Start button
  - Resolution workflow fields (all dropdowns):
    1. Resolution Category (required, red border when empty)
    2. Root Cause Category
    3. Root Cause Detail
    4. Resolution/Action Taken with options:
       - Corrected and resubmitted
       - Requested from provider
       - Obtained authorization
       - Voided duplicate
       - Updated patient demographics
       - Contacted insurance
  - Notes textarea: "Add notes about this task..."
  - Bottom actions:
    - Escalate button (outline, left)
    - Save Changes button (red, primary, right)
  - Modal closes on Save or outside click
  - All 88 columns accessible via expandable sections (future enhancement)
  Dependencies: T047
  ```

- [x] **T053** [P] Timer component in frontend/src/components/TaskDetail/Timer.tsx
  ```
  Features (see mockup Screenshot 3):
  - Integrated into TaskDetailModal
  - Duration display: "0m" initially, updates every second when running (e.g., "1m 26s")
  - Start button: red background, white text, play icon
  - Stop button (when running): red background, "Stop" text
  - On stop: confirmation dialog "Save time entry of Xm Ys?"
  - Calls POST /api/tasks/{id}/time-entries on save
  - Format: duration-based (not timezone-aware)
  Dependencies: T052
  ```

- [x] **T054** [P] MyWorkspace dashboard in frontend/src/components/Dashboard/MyWorkspace.tsx
  ```
  Features (see mockup Screenshot 2):
  - Page title: "My Workspace"
  - Subtitle: "Quick access to your most urgent tasks"
  - Client filter dropdown: "Healthcare Plus" (top right)
  - 4 urgency cards in horizontal grid:
    1. Due Today (8 tasks) - red circle icon, right arrow
    2. Due Within 3 Days (15 tasks) - yellow circle icon, right arrow
    3. Resubmit Required (12 tasks) - red document icon, right arrow
    4. Payment Follow-up (22 tasks) - green dollar icon, right arrow
  - Each card clickable → navigates to /tasks with filter applied
  - Card styling: white background, rounded corners, shadow, large number display
  - Below cards: "Click on a module above to view and process tasks directly"
  - Role selector: "AR Specialist" (top right)
  - Real-time updates via SignalR (card counts update automatically)
  Dependencies: T047, T048
  ```

- [ ] **T055** [P] FileUpload component in frontend/src/components/Admin/FileUpload.tsx
  ```
  Features (from mockup "Upload Tasks" button):
  - Triggered by red "Upload Tasks" button in TaskList header
  - Modal with drag-and-drop zone for CSV files
  - File validation (max 100MB, .csv extension)
  - Upload progress bar
  - Processing status polling (every 5 seconds until complete)
  - Error details display if failed
  - Success message with count of records imported
  Dependencies: T047
  ```

- [ ] **T056** [P] TenantAdmin component in frontend/src/components/Admin/TenantAdmin.tsx
  ```
  Features:
  - CRUD for tenants (create, edit, deactivate)
  - Branding config: Name, Subdomain, Logo upload, Primary/Secondary colors
  - Color picker component
  - Preview pane showing branding changes
  - Immediate application (no logout required)
  - Matches clean, minimal design from mockups
  Dependencies: T047
  ```

- [ ] **T057** [P] UserAdmin component in frontend/src/components/Admin/UserAdmin.tsx
  ```
  Features:
  - CRUD for users (create, edit, deactivate)
  - Multi-tenant assignment (checkboxes for tenants)
  - Role assignment per tenant (SystemAdmin, Manager, Specialist, ClientUser, Auditor)
  - MFA enforcement toggle
  - Send password reset email
  - Matches clean, minimal design from mockups
  Dependencies: T047
  ```

---

## Phase 3.7: Performance Optimization & Load Testing

- [ ] **T058** [SCALE] Load test: 50K record upload completes in < 1 minute
  ```
  File: backend/tests/AccurioAR.Api.Tests/LoadTests/FileIngestionLoadTests.cs
  - Generate test CSV with 50,000 valid claim lines
  - Upload via API
  - Measure processing time (ProcessedAt - UploadedAt)
  - Assert < 60 seconds (target from research.md)
  - Verify SqlBulkCopy performance
  Tools: k6 or custom C# test with Stopwatch
  Dependencies: T035
  ```

- [ ] **T059** [SCALE] Load test: 500K record upload completes in < 3 minutes
  ```
  File: backend/tests/AccurioAR.Api.Tests/LoadTests/FileIngestionLoadTests.cs
  - Generate test CSV with 500,000 valid claim lines
  - Upload via API
  - Measure processing time
  - Assert < 180 seconds (target from research.md)
  Dependencies: T058
  ```

- [ ] **T060** [SCALE] Query performance test: "My Tasks" with 500K active tasks returns in < 500ms
  ```
  File: backend/tests/AccurioAR.Api.Tests/LoadTests/QueryPerformanceTests.cs
  - Seed database with 500,000 ClaimLineTask records (TenantId = test tenant)
  - Query GET /api/tasks?assignedTo={userId}&tenantId={tenantId}
  - Measure p95 response time
  - Assert < 500ms (target from plan.md)
  - Verify partitioning and indexes used
  Dependencies: T028
  ```

- [ ] **T061** [P] Concurrent user load test: 1,000 concurrent users, p95 < 2s
  ```
  File: k6-scripts/concurrent-users-load-test.js
  Simulate 1,000 concurrent users:
  - 70% GET /api/tasks (My Tasks view)
  - 20% PATCH /api/tasks/{id} (update status)
  - 10% GET /api/dashboards (manager view)
  Run for 10 minutes
  Assert p95 latency < 2 seconds, no 500 errors
  Tools: k6 (https://k6.io)
  Dependencies: T044, T045, T046
  ```

---

## Phase 3.8: Azure Deployment Configuration (Bicep + azd)

- [ ] **T062** [P] Create main.bicep in infra/main.bicep with all Azure resources
  ```
  Resources:
  - App Service Plan (Premium tier for scale)
  - App Service (frontend + backend)
  - Azure SQL Database (with TDE enabled)
  - Azure Blob Storage (for file uploads)
  - Azure Storage Queue (for async processing)
  - Azure SignalR Service (Standard tier)
  - Key Vault (for secrets, connection strings)
  - Application Insights (monitoring)
  - Managed Identity (for service-to-service auth)
  Reference: https://github.com/Azure/reliable-web-app-pattern-dotnet
  ```

- [ ] **T063** [P] Create sql-database.bicep module in infra/modules/sql-database.bicep
  ```
  Configure:
  - Transparent Data Encryption (TDE) enabled
  - Always Encrypted for PHI columns (CustomerName, DOB)
  - Audit logs → Azure Monitor (6-year retention)
  - Firewall rules (allow App Service only)
  - Point-in-time restore enabled (RPO < 5 minutes)
  Dependencies: T062
  ```

- [ ] **T064** [P] Create storage.bicep module in infra/modules/storage.bicep
  ```
  Configure:
  - Blob Storage with encryption at rest (AES-256)
  - Storage Queue for async file processing
  - Container: "uploads" (private access)
  - Lifecycle policy: archive blobs > 90 days old
  Dependencies: T062
  ```

- [ ] **T065** [P] Create app-service.bicep module in infra/modules/app-service.bicep
  ```
  Configure:
  - App Service Plan: Premium tier (P1v3) for autoscaling
  - Health checks: /health endpoint
  - HTTPS only (TLS 1.2+)
  - Managed Identity enabled
  - App Settings: Connection strings from Key Vault (reference syntax)
  Dependencies: T062
  ```

- [ ] **T066** [P] Create networking.bicep module in infra/modules/networking.bicep
  ```
  Configure:
  - VNet with subnets (hub-spoke pattern)
  - Network Security Groups (NSGs)
  - Private endpoints for SQL Database (optional for HIPAA)
  - Azure Front Door for CDN + WAF (optional)
  Dependencies: T062
  ```

- [ ] **T067** [P] Create azure.yaml for Azure Developer CLI (azd)
  ```
  Define:
  - Services: backend (AccurioAR.Api), frontend (React app)
  - Environment variables
  - Deployment hooks (run migrations, seed data)
  Commands:
  - azd up (provision + deploy)
  - azd deploy (deploy only)
  - azd down (teardown)
  Reference: https://learn.microsoft.com/en-us/azure/developer/azure-developer-cli/azd-schema
  ```

- [ ] **T068** [P] Create parameter files: main.parameters.dev.json and main.parameters.prod.json
  ```
  Dev environment:
  - SQL tier: Basic (cost savings)
  - App Service tier: B1 (cost savings)
  - No redundancy
  Prod environment:
  - SQL tier: Premium P2 (partitioning support)
  - App Service tier: P1v3 (autoscaling)
  - Geo-redundant storage
  - Read replicas for queries
  Dependencies: T062
  ```

---

## Dependencies Summary

**Critical Paths**:
1. Setup (T001-T005) → Tests (T006-T017) → Models (T018-T025) → Infrastructure (T026-T042) → Controllers (T043-T046) → Frontend (T047-T057)
2. T026 (DbContext) blocks T027-T030 (migrations, partitioning, indexes, seed data)
3. T035 (FileIngestionService) blocks T036 (AssignmentService) and T041 (BackgroundService)
4. T042 (SignalR hub) blocks T048 (frontend SignalR client)
5. Contract tests (T006-T009) must FAIL before controllers (T043-T046) are implemented
6. Integration tests (T010-T017) validate end-to-end flows after all implementation complete
7. Load tests (T058-T061) validate scale requirements after optimization complete

**Parallel Execution Groups**:
- Setup: T003, T004, T005 can run in parallel
- Contract tests: T006-T009 can run in parallel
- Integration tests: T010-T017 can run in parallel
- Models: T018-T025 can run in parallel
- Repositories interfaces: T031, T033 can run in parallel
- Services: T037, T038 can run in parallel (after T026)
- Frontend components: T050-T057 can run in parallel (after T047)
- Bicep modules: T062-T066, T068 can run in parallel
- Load tests: T058, T059, T061 can run in parallel (T060 depends on T028)

---

## Parallel Execution Example

**Launch contract tests (T006-T009) together**:
```bash
# All tests will fail initially (TDD red phase)
dotnet test backend/tests/AccurioAR.Api.Tests/ContractTests/ --parallel
```

**Launch model creation (T018-T025) together** (after tests are written):
```bash
# Create all entity files simultaneously (different files, no conflicts)
# Use multiple terminal windows or parallel IDE file creation
```

**Launch frontend components (T050-T057) together**:
```bash
# Create all component files simultaneously
# Each in separate directory, no file conflicts
```

**Launch Bicep modules (T062-T066) together**:
```bash
# Create all module files simultaneously
# No dependencies between module files
```

---

## Notes

- **[P] tasks**: Different files, no dependencies, can run in parallel
- **[SCALE] tasks**: Critical for handling 500K+ records at speed
- Verify all tests FAIL before implementing (TDD discipline)
- Run `dotnet test` after each controller task to see tests pass
- Commit after completing each phase (not after each task)
- Total estimated tasks: 68 (T001-T068)

---

## Validation Checklist (GATE before Phase 4)

- [x] All 4 contracts have corresponding tests (T006-T009)
- [x] All 8 entities have model tasks (T018-T025)
- [x] All 8 quickstart scenarios have integration tests (T010-T017)
- [x] All tests come before implementation (Phase 3.2 before 3.3)
- [x] Parallel tasks are truly independent (different files)
- [x] Each task specifies exact file path
- [x] No task modifies same file as another [P] task
- [x] Scale-critical tasks included (SqlBulkCopy, partitioning, load tests)
- [x] Deployment tasks aligned with Reliable Web App Pattern (T062-T068)
- [x] HIPAA compliance settings in deployment (TDE, Always Encrypted, audit logs)

---

**Status**: ✅ Ready for Phase 4 (Implementation)
**Next Step**: Execute tasks sequentially by phase, respecting dependencies. Use parallel execution for [P] tasks within each phase.
