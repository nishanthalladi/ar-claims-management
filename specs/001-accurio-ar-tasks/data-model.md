# Data Model: Accurio AR Tasks / Claims Management

**Feature**: 001-accurio-ar-tasks
**Date**: 2025-10-04
**Status**: Phase 1 Design

## Entity Relationship Diagram (ERD)

```
┌─────────────────┐         ┌──────────────────┐
│     Tenant      │◄────────┤  ClaimLineTask   │
│  (Client/Org)   │ 1     * │   (Core Entity)  │
└────────┬────────┘         └────────┬─────────┘
         │                           │
         │ 1                         │ *
         │                           │
         │ *                         │ 1
┌────────▼────────┐         ┌───────▼──────────┐
│      User       │─────────►│   ActivityLog    │
│ (Multi-tenant)  │ 1     * │  (Audit Trail)   │
└────────┬────────┘         └──────────────────┘
         │
         │ *     ┌──────────────────┐
         │       │   TimeEntry      │
         └──────►│ (Work Duration)  │
           1   * └──────────────────┘
                          │
                          │ *
                          │
                          │ 1
                 ┌────────▼─────────┐
                 │ ClaimLineTask    │
                 │  (Parent Task)   │
                 └──────────────────┘

┌─────────────────┐         ┌──────────────────┐
│ AssignmentRule  │         │   FileUpload     │
│(Auto-assign cfg)│         │ (Ingestion Batch)│
└─────────────────┘         └──────────────────┘
         │                           │
         │ * (per Tenant)            │ * (per Tenant)
         │                           │
         └───────────┬───────────────┘
                     │
                     │ 1
            ┌────────▼────────┐
            │     Tenant      │
            └─────────────────┘
```

---

## Entities

### 1. Tenant (Client/Organization)

**Purpose**: Represents a single client organization with isolated configuration and data.

**Attributes**:

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `Id` | Guid | PK, NOT NULL | Unique tenant identifier |
| `Name` | string(200) | NOT NULL, UNIQUE | Client organization name (e.g., "Lincare") |
| `Subdomain` | string(50) | NOT NULL, UNIQUE | URL subdomain (e.g., "lincare" → lincare.app.com) |
| `LogoUrl` | string(500) | NULL | Azure Blob Storage URL for client logo |
| `PrimaryColor` | string(7) | NULL, DEFAULT '#0066cc' | Hex color code for branding |
| `SecondaryColor` | string(7) | NULL, DEFAULT '#ffffff' | Hex color code for secondary branding |
| `IsActive` | bool | NOT NULL, DEFAULT true | Soft-delete flag; inactive tenants block all user access |
| `CreatedAt` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | Audit: creation timestamp |
| `CreatedBy` | Guid | FK → User.Id, NOT NULL | Audit: system admin who created tenant |
| `UpdatedAt` | DateTime | NULL | Audit: last modification timestamp |
| `UpdatedBy` | Guid | FK → User.Id, NULL | Audit: who modified tenant config |

**Validation Rules**:
- `Subdomain` must match regex `^[a-z0-9-]{3,50}$` (lowercase alphanumeric + hyphens)
- `PrimaryColor` and `SecondaryColor` must be valid hex codes (`^#[0-9A-Fa-f]{6}$`)

**Relationships**:
- 1 Tenant → Many Users (via UserTenant join table)
- 1 Tenant → Many ClaimLineTasks
- 1 Tenant → Many AssignmentRules
- 1 Tenant → Many FileUploads

**Indexes**:
- UNIQUE INDEX on `Subdomain` (tenant resolution from HTTP request)
- INDEX on `IsActive` (filter inactive tenants)

---

### 2. User

**Purpose**: Represents both internal users (AR Specialists, Managers, Admins) and external users (Client Users, Auditors).

**Attributes**:

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `Id` | Guid | PK, NOT NULL | Unique user identifier |
| `Email` | string(320) | NOT NULL, UNIQUE | User email address (used for login) |
| `PasswordHash` | string(500) | NULL | Hashed password (NULL if SSO-only) |
| `FirstName` | string(100) | NOT NULL | User's first name |
| `LastName` | string(100) | NOT NULL | User's last name |
| `Role` | enum | NOT NULL | Values: `ARSpecialist`, `Manager`, `SystemAdmin`, `ClientUser`, `Auditor` |
| `AuthProvider` | enum | NOT NULL | Values: `Local`, `Microsoft`, `Google` |
| `MfaEnabled` | bool | NOT NULL, DEFAULT false | Whether MFA is configured |
| `MfaSecret` | string(100) | NULL | TOTP secret (encrypted at rest) |
| `IsActive` | bool | NOT NULL, DEFAULT true | Soft-delete flag |
| `LastLoginAt` | DateTime | NULL | Last successful login timestamp |
| `CreatedAt` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | Audit: creation timestamp |
| `CreatedBy` | Guid | FK → User.Id, NULL | Audit: who created user (admin) |
| `UpdatedAt` | DateTime | NULL | Audit: last modification timestamp |
| `UpdatedBy` | Guid | FK → User.Id, NULL | Audit: who modified user |

**Validation Rules**:
- `Email` must match RFC 5322 email format
- `MfaEnabled = true` requires `MfaSecret` NOT NULL (enforced via CHECK constraint or application logic)

**Relationships**:
- Many Users → Many Tenants (via UserTenant join table)
  - Internal users (ARSpecialist, Manager) can access multiple tenants
  - External users (ClientUser, Auditor) restricted to 1 tenant
- 1 User → Many ClaimLineTasks (assigned_to)
- 1 User → Many TimeEntries
- 1 User → Many ActivityLogs (actor)

**Indexes**:
- UNIQUE INDEX on `Email`
- INDEX on `IsActive`
- INDEX on `Role` (filter by role for admin queries)

---

### 3. UserTenant (Join Table)

**Purpose**: Many-to-many relationship between Users and Tenants.

**Attributes**:

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `UserId` | Guid | FK → User.Id, NOT NULL | User ID |
| `TenantId` | Guid | FK → Tenant.Id, NOT NULL | Tenant ID |
| `AssignedAt` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | When user was granted access to tenant |
| `AssignedBy` | Guid | FK → User.Id, NOT NULL | Admin who granted access |

**Validation Rules**:
- CHECK constraint: If `User.Role = ClientUser OR User.Role = Auditor`, user can have at most 1 tenant assignment
- Enforced via application logic or database trigger

**Indexes**:
- PRIMARY KEY on (UserId, TenantId)
- INDEX on `TenantId` (reverse lookup: all users for a tenant)

---

### 4. ClaimLineTask

**Purpose**: Core entity representing a single claim line item to be worked by AR Specialists.

**Attributes**:

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `Id` | Guid | PK, NOT NULL | Unique task identifier |
| `TenantId` | Guid | FK → Tenant.Id, NOT NULL | Tenant isolation |
| `ClaimId` | string(50) | NOT NULL | External claim identifier (from client system) |
| `ClaimLineId` | string(50) | NOT NULL | External claim line identifier |
| `PatientName` | string(200) | NOT NULL | Patient name (PHI - encrypted column) |
| `PatientDOB` | Date | NOT NULL | Patient date of birth (PHI - encrypted column) |
| `ServiceDate` | Date | NOT NULL | Date of service |
| `BilledAmount` | decimal(18,2) | NOT NULL, CHECK > 0 | Amount billed |
| `ClaimStatus` | enum | NOT NULL, DEFAULT `Pending` | Values: `Pending`, `InProgress`, `Completed`, `Escalated`, `Rejected` |
| `Priority` | enum | NOT NULL, DEFAULT `Normal` | Values: `Low`, `Normal`, `High`, `Urgent` |
| `AssignedTo` | Guid | FK → User.Id, NULL | Assigned AR Specialist (NULL = unassigned) |
| `DueDate` | DateTime | NULL | SLA due date (calculated on assignment) |
| `ResolutionCategory` | string(100) | NULL | Configurable dropdown value (e.g., "Claim Resubmitted") |
| `Escalated` | bool | NOT NULL, DEFAULT false | Escalation flag |
| `EscalationJustification` | string(1000) | NULL | Required when `Escalated = true` |
| `EscalatedAt` | DateTime | NULL | Timestamp of escalation |
| `EscalatedBy` | Guid | FK → User.Id, NULL | Who escalated the task |
| `CreatedAt` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | Audit: creation timestamp (file ingestion) |
| `CreatedBy` | Guid | FK → User.Id, NOT NULL | Audit: who uploaded file |
| `UpdatedAt` | DateTime | NULL | Audit: last modification timestamp |
| `UpdatedBy` | Guid | FK → User.Id, NULL | Audit: who last modified task |

**Validation Rules**:
- CHECK constraint: `Escalated = true` requires `EscalationJustification` NOT NULL AND `EscalatedAt` NOT NULL AND `EscalatedBy` NOT NULL
- `ClaimStatus = Completed` requires `ResolutionCategory` NOT NULL (enforced via application logic)

**Relationships**:
- Many ClaimLineTasks → 1 Tenant
- Many ClaimLineTasks → 1 User (assigned_to)
- 1 ClaimLineTask → Many TimeEntries
- 1 ClaimLineTask → Many ActivityLogs

**Indexes**:
- INDEX on `TenantId` (global query filter)
- INDEX on (`TenantId`, `AssignedTo`, `ClaimStatus`) for "My Tasks" queries
- INDEX on (`TenantId`, `Escalated`) for escalation dashboard
- INDEX on (`TenantId`, `DueDate`) for SLA queries
- INDEX on (`ClaimId`, `ClaimLineId`) for external system correlation

**Encryption**:
- `PatientName` and `PatientDOB` use SQL Server Always Encrypted (deterministic for exact match queries)

---

### 5. TimeEntry

**Purpose**: Tracks work duration on a claim line task (start/stop timer or manual entry).

**Attributes**:

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `Id` | Guid | PK, NOT NULL | Unique time entry identifier |
| `TenantId` | Guid | FK → Tenant.Id, NOT NULL | Tenant isolation |
| `ClaimLineTaskId` | Guid | FK → ClaimLineTask.Id, NOT NULL | Associated task |
| `UserId` | Guid | FK → User.Id, NOT NULL | Who logged the time |
| `DurationSeconds` | int | NOT NULL, CHECK > 0 | Elapsed time in seconds (e.g., 86 seconds = "1m 26s") |
| `EntryType` | enum | NOT NULL | Values: `Timer` (automatic), `Manual` (user-entered) |
| `ReasonCode` | string(50) | NULL | Required if editing existing entry (e.g., "Correction") |
| `Notes` | string(500) | NULL | Optional notes |
| `CreatedAt` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | Audit: when time was logged |
| `UpdatedAt` | DateTime | NULL | Audit: last edit timestamp |
| `UpdatedBy` | Guid | FK → User.Id, NULL | Audit: who edited time entry |

**Validation Rules**:
- CHECK constraint: `UpdatedAt` NOT NULL requires `ReasonCode` NOT NULL (edits require justification)

**Relationships**:
- Many TimeEntries → 1 ClaimLineTask
- Many TimeEntries → 1 User

**Indexes**:
- INDEX on `TenantId`
- INDEX on (`ClaimLineTaskId`, `UserId`) for task detail view

---

### 6. ActivityLog (Audit Trail)

**Purpose**: Immutable audit log for all actions on claim line tasks (HIPAA compliance).

**Attributes**:

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `Id` | Guid | PK, NOT NULL | Unique log entry identifier |
| `TenantId` | Guid | FK → Tenant.Id, NOT NULL | Tenant isolation |
| `EntityType` | string(50) | NOT NULL | Entity name (e.g., "ClaimLineTask", "User") |
| `EntityId` | Guid | NOT NULL | ID of affected entity |
| `Action` | enum | NOT NULL | Values: `Created`, `Updated`, `Deleted`, `Escalated`, `DeEscalated` |
| `UserId` | Guid | FK → User.Id, NOT NULL | Who performed the action |
| `Timestamp` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | When action occurred |
| `OldValues` | jsonb | NULL | JSON of field values before change |
| `NewValues` | jsonb | NOT NULL | JSON of field values after change |
| `IPAddress` | string(45) | NOT NULL | User's IP address (IPv4 or IPv6) |
| `UserAgent` | string(500) | NOT NULL | User's browser/client info |

**Validation Rules**:
- Append-only table: No UPDATE or DELETE permissions (enforced via SQL permissions)
- Retention policy: 6 years (automated via Azure SQL long-term retention)

**Relationships**:
- Many ActivityLogs → 1 Tenant
- Many ActivityLogs → 1 User

**Indexes**:
- INDEX on `TenantId`
- INDEX on (`EntityType`, `EntityId`, `Timestamp`) for entity audit history
- INDEX on (`UserId`, `Timestamp`) for user activity reports

---

### 7. AssignmentRule

**Purpose**: Configurable logic for bulk auto-assignment of tasks to AR Specialists.

**Attributes**:

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `Id` | Guid | PK, NOT NULL | Unique rule identifier |
| `TenantId` | Guid | FK → Tenant.Id, NOT NULL | Tenant isolation |
| `Name` | string(200) | NOT NULL | Rule name (e.g., "Lincare Round-Robin") |
| `Priority` | int | NOT NULL, DEFAULT 0 | Execution order (higher priority = earlier) |
| `AssignmentMethod` | enum | NOT NULL | Values: `RoundRobin`, `LeastLoaded`, `SkillBased` |
| `FilterCriteria` | jsonb | NULL | JSON filter (e.g., `{"Priority": "High", "ClaimStatus": "Pending"}`) |
| `TargetUserIds` | jsonb | NOT NULL | JSON array of User IDs in specialist pool |
| `IsActive` | bool | NOT NULL, DEFAULT true | Enable/disable rule |
| `CreatedAt` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | Audit: creation timestamp |
| `CreatedBy` | Guid | FK → User.Id, NOT NULL | Audit: who created rule |
| `UpdatedAt` | DateTime | NULL | Audit: last modification timestamp |
| `UpdatedBy` | Guid | FK → User.Id, NULL | Audit: who modified rule |

**Validation Rules**:
- `TargetUserIds` must contain at least 1 valid User ID with role = `ARSpecialist`

**Relationships**:
- Many AssignmentRules → 1 Tenant

**Indexes**:
- INDEX on (`TenantId`, `IsActive`, `Priority`) for rule execution

---

### 8. FileUpload (Ingestion Batch)

**Purpose**: Tracks CSV/Excel file uploads and their processing status.

**Attributes**:

| Field | Type | Constraints | Description |
|-------|------|-------------|-------------|
| `Id` | Guid | PK, NOT NULL | Unique upload identifier |
| `TenantId` | Guid | FK → Tenant.Id, NOT NULL | Tenant isolation |
| `FileName` | string(500) | NOT NULL | Original file name |
| `BlobUri` | string(1000) | NOT NULL | Azure Blob Storage URI |
| `FileSizeBytes` | long | NOT NULL, CHECK > 0 | File size in bytes |
| `UploadedBy` | Guid | FK → User.Id, NOT NULL | Who uploaded the file |
| `UploadedAt` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | Upload timestamp |
| `Status` | enum | NOT NULL, DEFAULT `Pending` | Values: `Pending`, `Processing`, `Completed`, `Failed` |
| `TotalRecords` | int | NULL | Total claim lines in file |
| `SuccessfulRecords` | int | NULL | Successfully imported claim lines |
| `FailedRecords` | int | NULL | Failed claim lines |
| `ErrorDetails` | jsonb | NULL | JSON array of errors (line number, field, message) |
| `ProcessedAt` | DateTime | NULL | When processing completed |

**Validation Rules**:
- `Status = Completed` requires `TotalRecords` NOT NULL AND `SuccessfulRecords` NOT NULL
- `Status = Failed` requires `ErrorDetails` NOT NULL

**Relationships**:
- Many FileUploads → 1 Tenant
- Many FileUploads → 1 User (uploaded_by)

**Indexes**:
- INDEX on (`TenantId`, `UploadedAt`) for ingestion history
- INDEX on (`Status`) for background worker queue processing

---

## State Transitions

### ClaimLineTask Status Flow

```
┌─────────┐  Assign   ┌────────────┐  Complete   ┌───────────┐
│ Pending ├──────────►│ InProgress ├────────────►│ Completed │
└────┬────┘           └─────┬──────┘             └───────────┘
     │                      │
     │ Escalate             │ Escalate
     │                      │
     ▼                      ▼
┌────────────┐  De-escalate  ┌────────────┐
│ Escalated  │◄──────────────┤ Escalated  │
└────────────┘ (stays assigned) └─────────┘
     │
     │ Complete
     ▼
┌───────────┐
│ Completed │
└───────────┘
```

**Transition Rules**:
- `Pending` → `InProgress`: Requires `AssignedTo` NOT NULL
- Any status → `Escalated`: Sets `Escalated = true`, requires justification
- `Escalated` → original status: Sets `Escalated = false` (de-escalate)
- Any status → `Completed`: Requires `ResolutionCategory` NOT NULL

---

## Calculated Fields

These fields are computed at query time (not stored):

| Entity | Field | Formula |
|--------|-------|---------|
| `ClaimLineTask` | `AgingDays` | `DATEDIFF(day, CreatedAt, GETUTCDATE())` |
| `ClaimLineTask` | `TotalTimeSpent` | `SUM(TimeEntry.DurationSeconds) WHERE ClaimLineTaskId = Id` |
| `ClaimLineTask` | `IsDueSoon` | `DueDate IS NOT NULL AND DueDate < DATEADD(day, 2, GETUTCDATE())` |
| `User` | `ActiveTaskCount` | `COUNT(ClaimLineTask) WHERE AssignedTo = User.Id AND ClaimStatus IN ('Pending', 'InProgress', 'Escalated')` |

---

## Multi-Tenant Isolation Strategy

**Global Query Filter (EF Core)**:
```csharp
modelBuilder.Entity<ClaimLineTask>()
    .HasQueryFilter(e => e.TenantId == _tenantContext.TenantId);

modelBuilder.Entity<User>()
    .HasQueryFilter(u => u.UserTenants.Any(ut => ut.TenantId == _tenantContext.TenantId));
```

**Tenant Resolution Middleware**:
1. Extract subdomain from `HttpContext.Request.Host` (e.g., "lincare" from "lincare.app.com")
2. Lookup `Tenant.Id` where `Subdomain = extracted_subdomain` AND `IsActive = true`
3. Set `ITenantContext.TenantId` for request scope
4. If no tenant found or inactive → HTTP 404

---

## Migration Strategy

1. **Phase 1**: Core entities (Tenant, User, UserTenant, ClaimLineTask)
2. **Phase 2**: Activity tracking (TimeEntry, ActivityLog)
3. **Phase 3**: Automation (AssignmentRule, FileUpload)

Each migration must:
- Include test data seeds for dev/test environments
- Document breaking changes in migration commit message
- Run in transaction (EF Core default)

---

**Next Steps**: Generate API contracts in `contracts/` directory
