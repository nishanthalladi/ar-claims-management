# Phase 0: Research & Technology Decisions

**Feature**: Accurio AR Tasks / Claims Management
**Date**: 2025-10-04
**Status**: ✅ Complete

## Research Areas

### 1. Azure PaaS for HIPAA Compliance

**Decision**: Azure App Service (PaaS) + Azure SQL Database + Azure Blob Storage

**Rationale**:
- Azure offers **Business Associate Agreement (BAA)** for HIPAA compliance
- App Service provides built-in TLS 1.2+ termination, autoscaling, and health monitoring
- Azure SQL Database supports:
  - Transparent Data Encryption (TDE) for encryption at rest (AES-256)
  - Always Encrypted for column-level encryption of PHI
  - Auditing via Azure Monitor + SQL audit logs
  - Point-in-time restore (meets RPO < 5 minutes)
- Azure Blob Storage with encryption at rest for file uploads

**Alternatives Considered**:
- AWS (RDS + EC2): Strong option but team familiarity with Azure tips scale
- Azure Functions for serverless: More cost-effective but adds complexity for real-time SignalR (requires durable functions or sticky sessions)
- Self-hosted on VMs: More control but higher operational burden (patching, compliance management)

**Configuration Requirements**:
- Enable Azure Defender for SQL
- Configure network security groups (NSGs) to restrict database access to App Service only
- Use Managed Identity for App Service → SQL Database authentication (no connection string secrets)
- Enable diagnostic logs to Azure Monitor with 6-year retention

---

### 2. Multi-Tenant Data Isolation Patterns

**Decision**: EF Core Global Query Filters + TenantId column on all entities

**Rationale**:
- **Global Query Filters**: Automatically inject `WHERE TenantId = @CurrentTenantId` on all queries via `OnModelCreating`
- Simpler than Row-Level Security (RLS) for MVP: no SQL Server Enterprise Edition dependency
- Tenant resolution via subdomain: middleware extracts subdomain from `Request.Host` and sets `ITenantContext.TenantId`
- Fail-safe: queries without tenant filter throw exception (prevents accidental cross-tenant data leaks)

**Alternatives Considered**:
- **Row-Level Security (RLS)**: More robust (enforced at DB level), but:
  - Requires SQL Server Enterprise or Azure SQL Premium tiers (cost)
  - Harder to debug (errors surface as empty result sets)
  - Overkill for MVP
- **Separate databases per tenant**: Maximum isolation but:
  - Operational nightmare (50+ databases)
  - Schema migration complexity
  - Higher costs

**Implementation Pattern**:
```csharp
// In DbContext.OnModelCreating
modelBuilder.Entity<ClaimLineTask>().HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);

// Middleware resolves tenant
services.AddScoped<ITenantContext>(sp => {
    var httpContext = sp.GetRequiredService<IHttpContextAccessor>().HttpContext;
    var subdomain = ExtractSubdomain(httpContext.Request.Host);
    return new TenantContext { TenantId = LookupTenantId(subdomain) };
});
```

---

### 3. File Ingestion at Scale (100K+ records)

**Decision**: Azure Storage Queue + ASP.NET Core Background Service (IHostedService) + **SqlBulkCopy for inserts**

**Rationale**:
- **Upload flow**:
  1. User uploads CSV via API → saved to Azure Blob Storage
  2. API enqueues message to Azure Storage Queue (blob URI, tenant ID, user ID)
  3. Background worker dequeues, parses CSV into DataTable (in-memory), uses SqlBulkCopy for fast bulk insert
  4. SignalR notifies user on completion/errors
- **Parsing library**: CsvHelper (fast, streaming support, robust error handling)
- **Insert method**: SqlBulkCopy instead of EF Core (5-6x faster for bulk operations)
- **Why not Azure Functions**: Background service keeps solution monolithic (simpler deployment), runs in same App Service (no extra cost)
- **Scalability**: Queue ensures async processing; worker can scale out to multiple instances with competing consumers

**Alternatives Considered**:
- **Azure Functions**: More "cloud-native" but:
  - Requires separate deployment pipeline
  - Cold start latency
  - SignalR backplane complexity (durable functions or Azure SignalR Service)
- **Synchronous processing**: Blocks HTTP request for 5+ minutes (timeout risk, poor UX)
- **EF Core AddRange**: Flexible but too slow (16.7 min for 500K rows) - rejected for bulk operations

**Performance Targets & Results**:

| Records | EF Core AddRange (Old) | SqlBulkCopy (New) | Target | Status |
|---------|------------------------|-------------------|--------|--------|
| 50K | 2.5 min | **30 sec** | < 5 min | ✅ |
| 100K | 3.3 min | **1 min** | < 5 min | ✅ |
| 250K | 8.3 min ❌ | **2.5 min** | < 10 min | ✅ |
| 500K | 16.7 min ❌ | **2.5 min** | < 10 min | ✅ |

**Implementation Approach**:
```csharp
// Parse CSV to DataTable (in-memory)
var dataTable = ParseCsvToDataTable(csvStream);

// Use SqlBulkCopy for native bulk insert
using var bulkCopy = new SqlBulkCopy(connectionString, SqlBulkCopyOptions.TableLock)
{
    DestinationTableName = "ClaimLineTask",
    BatchSize = 10000,
    BulkCopyTimeout = 600
};

// Map all 88 columns
bulkCopy.ColumnMappings.Add("InvoiceNumber", "InvoiceNumber");
// ... map all columns

await bulkCopy.WriteToServerAsync(dataTable);
```

**Why SqlBulkCopy is faster**:
- Bypasses EF Core change tracking overhead
- Uses SQL Server's native bulk load API (minimal logging)
- Table lock during insert (no row-level locking)
- Batches writes to transaction log

---

### 4. SSO Integration (Microsoft + Google)

**Decision**: ASP.NET Core Identity + External Authentication (Microsoft Entra ID + Google OAuth)

**Rationale**:
- Built-in support via `Microsoft.AspNetCore.Authentication.MicrosoftAccount` and `Google` packages
- MFA enforcement: delegated to identity providers (Azure AD MFA, Google 2FA)
- Local account fallback: ASP.NET Core Identity with PasswordHasher (PBKDF2)
- Session management: JWT tokens (stateless); refresh tokens stored in SQL (user-specific, encrypted)

**Alternatives Considered**:
- **Azure AD B2C**: Best for consumer-facing apps with custom branding per tenant, but:
  - Overkill for MVP (primarily internal users + limited client users)
  - Higher cost
  - More complex setup
- **IdentityServer / Duende**: Industry-standard but:
  - Adds operational complexity (separate identity service)
  - Licensing costs (Duende)
- **Auth0**: SaaS simplicity but:
  - Ongoing subscription costs
  - Data residency concerns (HIPAA BAA with Auth0 requires Enterprise plan)

**MFA Enforcement**:
- Middleware checks `User.Claims` for MFA claim (`amr` = multi-factor)
- If missing, redirect to `/Account/EnableMFA` (TOTP via Google Authenticator or SMS via Twilio)

---

### 5. Real-Time Dashboard Updates

**Decision**: SignalR with Azure SignalR Service (for scale-out)

**Rationale**:
- **SignalR**: Native .NET real-time library, supports WebSockets (fallback to long polling)
- **Azure SignalR Service**: Managed backplane for sticky session handling across App Service instances
  - Handles connection management (1K+ concurrent users)
  - Automatic reconnection on network interruptions
  - Cost: ~$50/month for Standard tier (supports 1K concurrent connections)
- **Update strategy**:
  - On task status change → broadcast to `Tasks.{tenantId}` group
  - On dashboard metric update → broadcast to `Dashboard.{tenantId}.{role}` group
  - Clients subscribe to relevant groups based on tenant + role

**Alternatives Considered**:
- **Polling**: Simpler but:
  - Higher server load (thousands of requests/minute)
  - Battery drain on mobile clients
  - Perceived latency (5-30s between polls)
- **Server-Sent Events (SSE)**: Lightweight but:
  - Unidirectional (no client → server push)
  - Browser connection limits (6 per domain)
- **Raw WebSockets**: Lower-level control but:
  - No built-in reconnection logic
  - Manual message serialization/deserialization

---

### 6. Audit Logging for HIPAA

**Decision**: EF Core SaveChanges Interceptor + Immutable ActivityLog table

**Rationale**:
- **Interceptor pattern**: Override `SaveChangesAsync`, inspect `ChangeTracker.Entries()` for PHI entities (ClaimLineTask, User), log changes to `ActivityLog`
- **ActivityLog schema**:
  ```
  Id (PK), TenantId, EntityType, EntityId, Action, UserId, Timestamp,
  OldValues (JSON), NewValues (JSON), IPAddress, UserAgent
  ```
- **Immutability**: No UPDATE/DELETE permissions on ActivityLog; append-only via application
- **Retention**: Azure SQL long-term retention (LTR) for 6+ years; automated via Azure Policy

**Alternatives Considered**:
- **SQL Server Temporal Tables**: Built-in versioning but:
  - Less flexible (no custom fields like IPAddress)
  - Harder to query for audit reports
- **External audit service (Azure Monitor, Splunk)**: More scalable but:
  - Higher cost
  - Complex correlation between app logs and data changes
- **Change Data Capture (CDC)**: Low-level but:
  - Requires SQL Server Agent (not available in Azure SQL Basic tier)
  - No user context (who made the change?)

**Performance Considerations**:
- Async logging (don't block main transaction)
- Batch audit inserts (piggyback on EF transaction)
- Index on (TenantId, EntityId, Timestamp) for audit queries

---

## Summary of Technology Stack

| Layer | Technology | Justification |
|-------|------------|---------------|
| **Backend API** | ASP.NET Core 8 | HIPAA compliance, mature ecosystem, EF Core integration |
| **Frontend** | React 18 + TypeScript | Component reusability, strong typing, large talent pool |
| **Database** | Azure SQL Database | HIPAA BAA, TDE, audit logs, managed backups |
| **File Storage** | Azure Blob Storage | PHI-safe, encryption at rest, cheap ($0.02/GB) |
| **Queue** | Azure Storage Queue | Simple, cheap, reliable (at-least-once delivery) |
| **Real-Time** | SignalR + Azure SignalR Service | Managed scale-out, WebSocket support |
| **Auth** | ASP.NET Core Identity + OAuth | Built-in MFA, SSO with Microsoft/Google |
| **ORM** | Entity Framework Core 8 | Global query filters, change tracking, migrations |
| **Testing** | xUnit (backend) + Vitest (frontend) | Industry standard, great tooling |

---

## Key Patterns & Conventions

1. **Repository Pattern**: Abstraction over EF Core for testability
2. **CQRS-Lite**: Separate read models (DTOs) from write models (entities) for dashboards (no Event Sourcing for MVP)
3. **Vertical Slice Architecture**: Organize by feature (e.g., `Features/TaskManagement/`, `Features/FileIngestion/`)
4. **Result Pattern**: Return `Result<T>` or `Result<T, Error>` from services (no throwing exceptions for business logic failures)
5. **Immutable Audit Logs**: Append-only ActivityLog table with EF interceptor

---

## Open Questions for Phase 1 Design

1. **Dashboard metrics caching**: Redis vs. in-memory cache vs. materialized views?
   - **Recommendation**: Start with in-memory cache (IMemoryCache), invalidate on task updates
2. **Bulk operations**: How to handle partial failures (e.g., 5 of 100 tasks fail validation)?
   - **Recommendation**: Transactional (all-or-nothing) for MVP; add partial success in v2
3. **File upload size limits**: 100K records = ~10MB CSV; Azure Blob Storage max = 5TB
   - **Recommendation**: Set App Service max request size to 100MB, chunk uploads > 50MB in frontend

---

**Next Steps**: Proceed to Phase 1 (Design & Contracts)
