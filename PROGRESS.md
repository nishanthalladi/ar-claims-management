# Implementation Progress

**Project**: Accurio AR Tasks / Claims Management
**Date Started**: 2025-10-04
**Last Updated**: 2025-10-04

## Quick Start for Next Session

### What's Been Done ✅

1. **Complete Project Setup** (T001-T005)
   - .NET 8 solution with 7 projects created
   - All NuGet packages installed (EF Core, SignalR, FluentValidation, JWT, Azure SDKs, CsvHelper, test packages)
   - React 18 + TypeScript frontend created with Vite
   - All frontend packages installed (TanStack Query, Zustand, axios, react-router-dom, @microsoft/signalr, Vitest, Testing Library)
   - ESLint/Prettier configured

2. **All 8 Entity Models Created** (T018-T025)
   - ✅ ClaimLineTask.cs (88 columns - full schema)
   - ✅ User.cs
   - ✅ Tenant.cs
   - ✅ UserTenant.cs
   - ✅ ActivityLog.cs
   - ✅ TimeEntry.cs
   - ✅ AssignmentRule.cs
   - ✅ FileUpload.cs

   Location: `backend/src/AccurioAR.Core/Models/`

### What's Next 🚧

**Priority 1: Core Infrastructure** (T026-T030)
- [x] T026: Create AppDbContext with DbSet configuration
- [ ] T027: Add table partitioning for ClaimLineTask (critical for scale)
- [ ] T028: Verify 8 composite indexes work correctly
- [ ] T029: Create EF Core migration
- [ ] T030: Seed test data (2 tenants, 5 users, 1 assignment rule)

**Priority 2: Repositories** (T031-T034)
- [ ] T031: IRepository<T> generic interface
- [ ] T032: Repository<T> implementation with tenant filtering
- [ ] T033: IClaimLineTaskRepository interface with query methods
- [ ] T034: ClaimLineTaskRepository implementation

**Priority 3: Services** (T035-T038)
- [ ] T035: FileIngestionService with SqlBulkCopy (CRITICAL for performance)
- [ ] T036: AssignmentService (RoundRobin, Weighted, LeastLoaded)
- [ ] T037: NotificationService
- [ ] T038: AuditLogService

**Priority 4: Middleware & Background Services** (T039-T042)
- [ ] T039: TenantResolutionMiddleware (subdomain → TenantId)
- [ ] T040: AuditLoggingMiddleware (capture IP, UserAgent)
- [ ] T041: FileProcessingBackgroundService (IHostedService)
- [ ] T042: SignalR DashboardHub

**Priority 5: API Controllers** (T043-T046)
- [ ] T043: FileIngestionController
- [ ] T044: TaskManagementController
- [ ] T045: ActivityLoggingController
- [ ] T046: EscalationsController

**Priority 6: Frontend** (T047-T057)
- [ ] T047: API client (axios)
- [ ] T048: SignalR client service
- [ ] T049: React Router setup
- [ ] T050: Sidebar navigation
- [ ] T051: TaskList component (matches mockup Screenshot 1)
- [ ] T052: TaskDetailModal component (matches mockup Screenshots 3 & 4)
- [ ] T053: Timer component
- [ ] T054: MyWorkspace dashboard (matches mockup Screenshot 2)
- [ ] T055: FileUpload component
- [ ] T056: TenantAdmin component
- [ ] T057: UserAdmin component

**Priority 7: Performance & Testing** (T058-T061)
- [ ] T058: Load test 50K records < 1 min
- [ ] T059: Load test 500K records < 3 min
- [ ] T060: Query performance test < 500ms
- [ ] T061: Concurrent user test (1,000 users)

**Priority 8: Azure Deployment** (T062-T068)
- [ ] T062: main.bicep with all resources
- [ ] T063: sql-database.bicep (TDE, Always Encrypted, audit logs)
- [ ] T064: storage.bicep (Blob + Queue)
- [ ] T065: app-service.bicep (health checks, managed identity)
- [ ] T066: networking.bicep (VNet, NSGs, hub-spoke)
- [ ] T067: azure.yaml (azd config)
- [ ] T068: Parameter files (dev/prod)

### Commands to Run

**Backend:**
```bash
cd backend
export PATH="/opt/homebrew/opt/dotnet@8/bin:$PATH"
export DOTNET_ROOT="/opt/homebrew/opt/dotnet@8/libexec"

# Build solution
dotnet build

# Run API
dotnet run --project src/AccurioAR.Api/AccurioAR.Api.csproj

# Run tests
dotnet test
```

**Frontend:**
```bash
cd frontend
npm install  # Already done
npm run dev  # Start Vite dev server
npm test     # Run Vitest tests
```

### Key Files to Reference

- **Task List**: `specs/001-accurio-ar-tasks/tasks.md`
- **Implementation Plan**: `specs/001-accurio-ar-tasks/plan.md`
- **Data Model**: `specs/001-accurio-ar-tasks/data-model-revised.md` (88-column schema)
- **Research Decisions**: `specs/001-accurio-ar-tasks/research.md` (SqlBulkCopy, partitioning, etc.)
- **API Contracts**: `specs/001-accurio-ar-tasks/contracts/*.yaml`
- **Test Scenarios**: `specs/001-accurio-ar-tasks/quickstart.md`
- **UI Mockups**: `mockup-ui-images/*.png`

### Critical Implementation Notes

1. **Table Partitioning** (T027): Essential for handling 500K+ records. See `data-model-revised.md` for full SQL script.

2. **SqlBulkCopy** (T035): Do NOT use EF Core AddRange for bulk inserts. Use SqlBulkCopy for 5-6x performance improvement. See `research.md` for code pattern.

3. **Multi-Tenancy** (T026, T039): Global query filters automatically inject `WHERE TenantId = @CurrentTenantId`. Subdomain resolution in middleware.

4. **HIPAA Compliance** (T026, T038):
   - Always Encrypted on CustomerName, DateOfBirth
   - Immutable ActivityLog (append-only)
   - 6-year retention

5. **Frontend Design** (T051-T054): Match the mockups in `mockup-ui-images/`:
   - Screenshot 1: TaskList with colored badges, progress bars
   - Screenshot 2: MyWorkspace with 4 urgency cards
   - Screenshots 3 & 4: TaskDetailModal with resolution workflow dropdowns

### Package Dependencies Already Installed

**Backend (.NET 8):**
- Microsoft.EntityFrameworkCore.SqlServer 8.0.11
- Microsoft.EntityFrameworkCore.Design 8.0.11
- Microsoft.AspNetCore.SignalR 1.1.0
- FluentValidation.AspNetCore 11.3.0
- Microsoft.AspNetCore.Authentication.JwtBearer 8.0.11
- Azure.Storage.Blobs 12.22.2
- Azure.Storage.Queues 12.20.1
- Azure.Identity 1.11.4
- CsvHelper 33.0.1
- FluentAssertions 6.12.2
- Moq 4.20.72
- Microsoft.AspNetCore.Mvc.Testing 8.0.11

**Frontend (React 18):**
- @tanstack/react-query
- zustand
- axios
- react-router-dom
- @microsoft/signalr
- vitest
- @testing-library/react
- @testing-library/jest-dom
- @testing-library/user-event

### Progress Tracking

**Tasks Completed**: 14/68 (21%)
- ✅ T001-T005: Setup (5 tasks)
- ✅ T018-T025: Entity models (8 tasks)
- ✅ T026: AppDbContext (1 task)

**Tasks Remaining**: 54/68 (79%)

**Estimated Next Session Work**:
- Complete Phase 3.4 Infrastructure (17 tasks)
- Complete Phase 3.5 API Controllers (4 tasks)
- Start Phase 3.6 Frontend (11 tasks)

Target: ~30-35 tasks in next session to reach 60-70% complete.

### Important Context

- User wants **simplicity and MVP focus** (from spec clarifications)
- **Scale is critical**: Must handle 500K records uploaded weekly
- Performance targets:
  - File ingestion: 50K in < 1 min, 500K in < 3 min
  - API latency: < 2s p95 for 1,000 concurrent users
  - Query performance: < 500ms for "My Tasks" with 500K active tasks
- **Deployment**: Using Azure Reliable Web App Pattern (Bicep + azd)
- **Real CSV data**: ARClaimsInputExample.csv shows actual 73-column complexity

### Next Session Prompt

```
Continue implementing Accurio AR Tasks from PROGRESS.md.
Last session completed T001-T005, T018-T026 (setup + all 8 entity models + AppDbContext).
Next: Add table partitioning SQL migration (T027) and verify indexes (T028).
Then create initial migration (T029) and seed data (T030).
See data-model-revised.md for full partitioning SQL script.
```
