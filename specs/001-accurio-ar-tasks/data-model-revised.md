# Data Model (REVISED): Accurio AR Tasks / Claims Management

**Feature**: 001-accurio-ar-tasks
**Date**: 2025-10-04
**Status**: Phase 1 Design - REVISED based on ARClaimsInputExample.csv
**Revision**: This replaces the simplified data-model.md with the full 73-column real-world schema

---

## 🔍 Key Insight from Real Data

The CSV contains **73 columns** of detailed claim line data. Rather than simplify, we'll:
1. **Store everything** (full fidelity with ClickUp data)
2. **Group in UI** (tabs/sections so users aren't overwhelmed)
3. **Index smartly** (only columns used in filters/sorting)

---

## Entity Relationship Diagram (ERD)

```
┌─────────────────┐         ┌──────────────────────────────┐
│     Tenant      │◄────────┤    ClaimLineTask (FULL)      │
│  (Client/Org)   │ 1     * │  73 columns from CSV         │
└────────┬────────┘         │  + system fields             │
         │                  └────────┬─────────────────────┘
         │ 1                         │
         │                           │ *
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
```

*(Tenant, User, UserTenant, ActivityLog, TimeEntry, AssignmentRule, FileUpload entities unchanged from original data-model.md)*

---

## ClaimLineTask Entity (FULL SCHEMA)

### Core Approach

**Storage**: Store all 73 CSV columns + system columns (TenantId, CreatedAt, etc.)
**UI Strategy**: Group columns into logical tabs/sections
**Performance**: Index only filterable/sortable columns

---

## Column Mapping (CSV → Database)

### Group 1: Patient/Customer Information

| CSV Column | DB Column | Type | Constraints | Notes |
|------------|-----------|------|-------------|-------|
| `Account.Number` | `AccountNumber` | string(50) | INDEXED | Primary identifier |
| `Customer.ID` | `CustomerId` | string(50) | NOT NULL, INDEXED | External customer ID |
| `Customer.Name` | `CustomerName` | string(200) | NOT NULL, ENCRYPTED | PHI - patient name |
| `DOB` | `DateOfBirth` | Date | NOT NULL, ENCRYPTED | PHI - format YYYYMMDD |
| `Insured.ID` | `InsuredId` | string(50) | NULL | Insurance member ID |
| `Hic...Prefix` | `HicPrefix` | string(10) | NULL | Medicare HIC prefix |
| `Hic...Suffix` | `HicSuffix` | string(10) | NULL | Medicare HIC suffix |
| `Co` | `CompanyCode` | string(10) | NULL | Internal company code |
| `Rg` | `RegionCode` | string(10) | NULL | Internal region code |
| `Ds` | `DistrictCode` | string(10) | NULL | Internal district code |
| `Br` | `BranchCode` | string(10) | NULL | Internal branch code |

**UI Tab**: "Patient Info"
**Why Encrypted**: CustomerName, DOB are PHI (HIPAA)

---

### Group 2: Payor/Insurance Information

| CSV Column | DB Column | Type | Constraints | Notes |
|------------|-----------|------|-------------|-------|
| `Payor.Group` | `PayorGroup` | string(50) | NULL, INDEXED | Insurance group |
| `Payor.Code` | `PayorCode` | string(50) | NULL, INDEXED | Insurance plan code |
| `Payor.Type` | `PayorType` | string(50) | NULL | "Commercial", "Medicare", etc. |
| `Primary.Secondary` | `PrimarySecondary` | char(1) | NULL | 'P'=Primary, 'S'=Secondary |
| `Initial.Claim.Type` | `InitialClaimType` | char(1) | NULL | 'P'=Primary, 'E'=Electronic |
| `Status` | `CustomerStatus` | char(1) | NULL | 'I'=Inactive (patient status?) |
| `Price.Table` | `PriceTable` | string(20) | NULL | Pricing tier identifier |
| `State` | `State` | char(2) | NULL | State code (WY, MT, etc.) |

**UI Tab**: "Insurance Info"
**Commonly Filtered**: PayorCode, PayorType

---

### Group 3: Invoice/Billing Information

| CSV Column | DB Column | Type | Constraints | Notes |
|------------|-----------|------|-------------|-------|
| `Invoice.Number` | `InvoiceNumber` | string(50) | NOT NULL, UNIQUE, INDEXED | Primary invoice identifier |
| `Invoice.Date` | `InvoiceDate` | Date | NOT NULL, INDEXED | When invoice created |
| `Invoice.Age` | `InvoiceAge` | int | NULL, COMPUTED | Days since InvoiceDate |
| `Invoice.Age.Bucket` | `InvoiceAgeBucket` | string(20) | NULL | "0-30", "30-60", etc. |
| `Date.of.Service` | `DateOfService` | Date | NOT NULL, INDEXED | When service was provided |
| `DOS.Age.Bucket` | `DosAgeBucket` | string(20) | NULL | Age bucket for DOS |
| `List.Price` | `ListPrice` | decimal(18,2) | NOT NULL | Original billed amount |
| `Allowed.Amount` | `AllowedAmount` | decimal(18,2) | NULL | Insurance allowed amount |
| `Due.Amount` | `DueAmount` | decimal(18,2) | NULL | Amount due from payor |
| `Applied.Amount` | `AppliedAmount` | decimal(18,2) | NULL | Amount already applied/paid |
| `Balance.Due` | `BalanceDue` | decimal(18,2) | NOT NULL, INDEXED | Outstanding balance |

**UI Tab**: "Billing Details"
**Commonly Sorted**: InvoiceDate (newest first), BalanceDue (highest first)
**Computed Field**: `InvoiceAge = DATEDIFF(day, InvoiceDate, GETUTCDATE())`

---

### Group 4: Product/Service Information

| CSV Column | DB Column | Type | Constraints | Notes |
|------------|-----------|------|-------------|-------|
| `Product.Code` | `ProductCode` | string(50) | NULL | DME product code |
| `Item.Code` | `ItemCode` | string(50) | NULL | Specific item code |
| `HCPC` | `HcpcsCode` | string(20) | NULL, INDEXED | Healthcare procedure code |
| `MOD1` | `Modifier1` | string(10) | NULL | Procedure modifier 1 |
| `MOD2` | `Modifier2` | string(10) | NULL | Procedure modifier 2 |
| `MOD3` | `Modifier3` | string(10) | NULL | Procedure modifier 3 |
| `MOD4` | `Modifier4` | string(10) | NULL | Procedure modifier 4 |
| `RX.Status` | `RxStatus` | char(1) | NULL | 'Y'=Has prescription? |
| `Customer.Pay` | `CustomerPay` | char(1) | NULL | 'Y'=Customer pays, 'N'=Insurance |

**UI Tab**: "Service Details"
**Display Format**: Show HCPCS + modifiers together (e.g., "A1234-RR-KJ-KX-KT")

---

### Group 5: Claim Status & Tracking

| CSV Column | DB Column | Type | Constraints | Notes |
|------------|-----------|------|-------------|-------|
| `Invoice.Status` | `InvoiceStatus` | string(50) | NOT NULL, INDEXED | "Unadjudicated", "Paid", etc. |
| `Primary.Open` | `PrimaryOpen` | char(1) | NULL | 'Y'=Primary claim open |
| `Primary.Invoice` | `PrimaryInvoice` | string(50) | NULL | Related primary invoice # |
| `Last.230.w..Payment.Applied..Prim.Inv.` | `Last230WithPaymentApplied` | string(100) | NULL | Payment tracking field |
| `Last.Transaction.on..Prim.Inv.` | `LastTransactionOnPrimaryInvoice` | string(100) | NULL | Transaction description |
| `Last.Transaction.on.Date..Prim.Inv.` | `LastTransactionOnPrimaryInvoiceDate` | DateTime | NULL | Transaction timestamp |
| `Last.Transaction` | `LastTransaction` | string(100) | NULL | Most recent transaction |
| `Last.Transaction.Date` | `LastTransactionDate` | DateTime | NULL, INDEXED | Most recent activity |
| `Audit` | `AuditFlag` | char(1) | NULL | 'Y'=Requires audit |
| `Pending.Adjustment` | `PendingAdjustment` | char(1) | NULL | 'Y'=Adjustment pending |
| `Error.File.Y.N` | `ErrorFile` | char(1) | NULL | 'Y'=Has errors |

**UI Tab**: "Status & Transactions"
**Commonly Filtered**: InvoiceStatus, ErrorFile='Y', AuditFlag='Y'

---

### Group 6: Filing History

| CSV Column | DB Column | Type | Constraints | Notes |
|------------|-----------|------|-------------|-------|
| `Last.Filed.Claim.Date` | `LastFiledClaimDate` | DateTime | NULL, INDEXED | When last filed |
| `Last.Filed.Claim.Type` | `LastFiledClaimType` | string(50) | NULL | Type of last filing |
| `Last.Filed.Claim.User` | `LastFiledClaimUser` | string(100) | NULL | Who filed last |
| `Last.Filed.Claim.Count` | `LastFiledClaimCount` | int | NULL | Number of filings |
| `Last.Adjustment.Keyed.Date` | `LastAdjustmentKeyedDate` | DateTime | NULL | When adjustment made |
| `Last.Adjustment.Keyed.By` | `LastAdjustmentKeyedBy` | string(100) | NULL | Who made adjustment |

**UI Tab**: "Filing History"
**Display**: Timeline view showing filing events

---

### Group 7: Work Assignment & Activity

| CSV Column | DB Column | Type | Constraints | Notes |
|------------|-----------|------|-------------|-------|
| `Assigned.PAC` | `AssignedPac` | string(100) | NULL, INDEXED | Assigned AR Specialist username |
| `Last.Worked.Date...PAC.Notes` | `LastWorkedDate` | DateTime | NULL | Last time specialist worked |
| `Last.Worked.By...PAC.Notes` | `LastWorkedBy` | string(100) | NULL | Who last worked |
| `ROW_TIMESTAMP` | `RowTimestamp` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | System update timestamp |

**UI Tab**: Main task list (always visible)
**Mapping**: `AssignedPac` maps to `User.Email` (e.g., "CDALTON3" → "cdalton3@accurioar.test")

---

### Group 8: Denial Tracking

| CSV Column | DB Column | Type | Constraints | Notes |
|------------|-----------|------|-------------|-------|
| `Last.Denial.Date` | `LastDenialDate` | DateTime | NULL, INDEXED | Most recent denial |
| `Last.Denial.Posted` | `LastDenialPosted` | DateTime | NULL | When denial was posted |
| `Denial1` | `Denial1` | string(50) | NULL | Denial code/reason 1 |
| `Denial2` | `Denial2` | string(50) | NULL | Denial code/reason 2 |
| `Denial3` | `Denial3` | string(50) | NULL | Denial code/reason 3 |
| `Denial4` | `Denial4` | string(50) | NULL | Denial code/reason 4 |
| `Denial5` | `Denial5` | string(50) | NULL | Denial code/reason 5 |
| `Denial6` | `Denial6` | string(50) | NULL | Denial code/reason 6 |
| `Denial7` | `Denial7` | string(50) | NULL | Denial code/reason 7 |
| `Denial8` | `Denial8` | string(50) | NULL | Denial code/reason 8 |
| `Denial10` | `Denial10` | string(50) | NULL | Denial code/reason 10 |
| `Denial11` | `Denial11` | string(50) | NULL | Denial code/reason 11 |
| `Denial12` | `Denial12` | string(50) | NULL | Denial code/reason 12 |
| `Denial13` | `Denial13` | string(50) | NULL | Denial code/reason 13 |

**UI Tab**: "Denials"
**Display**: Show non-null denials as badges (e.g., "Denial1: CO-45 | Denial3: PR-96")

---

### Group 9: System Fields (Added by Application)

| Field | Type | Constraints | Notes |
|-------|------|-------------|-------|
| `Id` | Guid | PK, NOT NULL | System-generated task ID |
| `TenantId` | Guid | FK → Tenant.Id, NOT NULL, INDEXED | Multi-tenant isolation |
| `ClaimStatus` | enum | NOT NULL, INDEXED, DEFAULT 'Pending' | Pending, InProgress, Completed, Escalated |
| `Priority` | enum | NOT NULL, DEFAULT 'Normal' | Low, Normal, High, Urgent |
| `AssignedTo` | Guid | FK → User.Id, NULL, INDEXED | Maps from `AssignedPac` username |
| `DueDate` | DateTime | NULL | SLA deadline (calculated on assignment) |
| `ResolutionCategory` | string(100) | NULL | Dropdown value (e.g., "Claim Resubmitted") |
| `Escalated` | bool | NOT NULL, DEFAULT false, INDEXED | Escalation flag |
| `EscalationJustification` | string(1000) | NULL | Required when Escalated=true |
| `EscalatedAt` | DateTime | NULL | Timestamp of escalation |
| `EscalatedBy` | Guid | FK → User.Id, NULL | Who escalated |
| `CreatedAt` | DateTime | NOT NULL, DEFAULT GETUTCDATE() | When record ingested |
| `CreatedBy` | Guid | FK → User.Id, NOT NULL | Who uploaded file |
| `UpdatedAt` | DateTime | NULL | Last modification |
| `UpdatedBy` | Guid | FK → User.Id, NULL | Who last modified |

---

## Complete ClaimLineTask Schema Summary

**Total Columns**: 73 (CSV) + 15 (System) = **88 columns**

**Storage Size Estimate**:
- Per row: ~2 KB (mostly strings, some nulls)
- 500K records: ~1 GB
- 5M records: ~10 GB

**Why store everything?**
1. **Data fidelity**: No information loss from ClickUp migration
2. **Flexibility**: Users can filter/sort by any field in future
3. **Compliance**: Complete audit trail requires full data
4. **Reporting**: Analytics may need any column

---

## UI Strategy: Tabbed Interface

### Task List View (Main Grid)

**Columns Shown by Default** (12 columns):
```
[ ] AccountNumber | CustomerName | InvoiceNumber | InvoiceStatus | BalanceDue |
    AssignedPac | LastWorkedDate | InvoiceAge | Priority | Status | Actions [...]
```

**User Can**:
- ✅ Customize columns (show/hide from 88 total)
- ✅ Save column presets (e.g., "Denials View", "High Balance View")
- ✅ Filter by any column (dropdown filters in header)
- ✅ Sort by any column (click header)
- ✅ Bulk select (checkboxes)

**Example Presets**:
- **Default View**: Invoice#, Customer, Balance, Status, Assigned, Age
- **Denials View**: Invoice#, Customer, Denials 1-8, Last Denial Date
- **Billing View**: Invoice#, List Price, Allowed, Due, Balance, Applied
- **High Priority**: Priority, Invoice#, Customer, Balance, Due Date

---

### Task Detail View (Tabbed)

When user clicks on a task, detail page opens with **6 tabs**:

#### Tab 1: Overview (Always Visible)
```
┌─────────────────────────────────────────┐
│ Invoice: BBS3BF3M      Status: ⚪ Pending │
│ Customer: John, Doe    Balance: $34.66   │
│ Assigned: CDALTON3     Priority: ⭐ High  │
│                                          │
│ [Start Timer]  [Escalate]  [Update]     │
└─────────────────────────────────────────┘
```

#### Tab 2: Patient Info
```
Account Number:    013-704-673
Customer ID:       19366685
Customer Name:     John, Doe           [PHI 🔒]
DOB:              1930-12-01          [PHI 🔒]
Insured ID:       12345678

Company:          90
Region:           11
District:         17
Branch:           15
```

#### Tab 3: Insurance Info
```
Payor Group:      6
Payor Code:       6AEMS
Payor Type:       Commercial
Coverage:         Primary (P)
Claim Type:       Primary (P)
Status:           Active
Price Table:      1WY/00
State:            WY
```

#### Tab 4: Billing Details
```
Invoice Number:      BBS3BF3M
Invoice Date:        7/13/2025
Invoice Age:         15 days (Bucket: 0-30)

Date of Service:     7/12/2025
DOS Age:             0 days

┌────────────────────────────────────┐
│ Financial Summary                  │
├────────────────────────────────────┤
│ List Price:         $519.51        │
│ Allowed Amount:     $173.32        │
│ Due Amount:         $34.66         │
│ Applied Amount:     $0.00          │
│ Balance Due:        $34.66  ⚠️      │
└────────────────────────────────────┘
```

#### Tab 5: Service Details
```
Product Code:     220
Item Code:        4381
HCPCS:           A1234-RR     [View Code Details]

Modifiers:       RR

RX Status:       Yes (Y)
Customer Pay:    No (N)
```

#### Tab 6: Status & History
```
Invoice Status:        Unadjudicated
Primary Open:          Yes
Primary Invoice:       TGLKVQ89

Last Transaction:      (empty)
Last Transaction Date: (empty)

Audit Flag:            No
Pending Adjustment:    No
Error File:            No

┌─────────────────────────────────────────────────────┐
│ Filing History                                      │
├─────────────────────────────────────────────────────┤
│ Last Filed:          (never)                        │
│ Filed By:            -                              │
│ Filing Count:        0                              │
│                                                     │
│ Last Adjustment:     (none)                         │
│ Adjusted By:         -                              │
└─────────────────────────────────────────────────────┘
```

#### Tab 7: Denials
```
Last Denial Date:    (none)
Last Denial Posted:  (none)

┌─────────────────────────────────────────────────────┐
│ Denial Codes                                        │
├─────────────────────────────────────────────────────┤
│ (No denials recorded)                               │
│                                                     │
│ When denials are present, they'll appear as:       │
│ [Denial1] CO-45: Charge exceeds fee schedule       │
│ [Denial3] PR-96: Non-covered charge                │
└─────────────────────────────────────────────────────┘
```

#### Tab 8: Activity Log
```
Timeline of all actions (time entries, status changes, escalations, etc.)
See ActivityLog entity from original data-model.md
```

---

## Database Performance Strategy

### Table Partitioning (CRITICAL for Scale)

**Why Partition**: With 500K rows/week × 50 tenants = 25M rows/week, table grows rapidly. Partitioning keeps queries fast.

**Partition Strategy**: Partition by InvoiceDate (monthly partitions)

```sql
-- Step 1: Create partition function (monthly partitions for 6 years - HIPAA retention)
CREATE PARTITION FUNCTION PF_ClaimLineTask_InvoiceDate (DATE)
AS RANGE RIGHT FOR VALUES (
    '2025-01-01', '2025-02-01', '2025-03-01', '2025-04-01',
    '2025-05-01', '2025-06-01', '2025-07-01', '2025-08-01',
    '2025-09-01', '2025-10-01', '2025-11-01', '2025-12-01',
    '2026-01-01', '2026-02-01', '2026-03-01', '2026-04-01',
    '2026-05-01', '2026-06-01', '2026-07-01', '2026-08-01',
    '2026-09-01', '2026-10-01', '2026-11-01', '2026-12-01',
    -- ... continue for 6 years (72 monthly partitions)
    '2030-12-01'
);

-- Step 2: Create partition scheme
CREATE PARTITION SCHEME PS_ClaimLineTask_InvoiceDate
AS PARTITION PF_ClaimLineTask_InvoiceDate
ALL TO ([PRIMARY]); -- Can move old partitions to cheaper filegroups

-- Step 3: Create partitioned table
CREATE TABLE ClaimLineTask (
    Id UNIQUEIDENTIFIER NOT NULL,
    TenantId UNIQUEIDENTIFIER NOT NULL,
    InvoiceDate DATE NOT NULL, -- Partition key (must be in PK)

    -- All 88 columns here...

    CONSTRAINT PK_ClaimLineTask PRIMARY KEY CLUSTERED (Id, InvoiceDate)
        ON PS_ClaimLineTask_InvoiceDate(InvoiceDate)
) ON PS_ClaimLineTask_InvoiceDate(InvoiceDate);
```

**Benefits**:
- ✅ Queries filtered by date range only scan relevant partitions (10x faster)
- ✅ Index maintenance only affects current partition (faster inserts)
- ✅ Can drop old partitions for archival (instant vs. slow DELETE)
- ✅ Old partitions moved to cheaper storage tiers

**Query Example**:
```sql
-- User filters "Last 30 days"
SELECT * FROM ClaimLineTask
WHERE TenantId = @tenantId
  AND InvoiceDate >= DATEADD(day, -30, GETUTCDATE())
  AND ClaimStatus = 'Pending';

-- SQL Server only scans 1-2 partitions (not all 72!)
-- Query time: 50ms instead of 5 seconds
```

**Partition Maintenance** (automated monthly job):
```sql
-- Add new partition for next month
ALTER PARTITION SCHEME PS_ClaimLineTask_InvoiceDate
NEXT USED [PRIMARY];

ALTER PARTITION FUNCTION PF_ClaimLineTask_InvoiceDate()
SPLIT RANGE ('2031-01-01');
```

---

### Indexes (Critical for 500K+ records)

**Composite Indexes** (for common filter combinations):
```sql
-- Most common query: "My Tasks" filtered by tenant + status + assigned user
CREATE INDEX IX_ClaimLineTask_Tenant_Status_Assigned
ON ClaimLineTask (TenantId, ClaimStatus, AssignedTo)
INCLUDE (InvoiceNumber, CustomerName, BalanceDue, InvoiceDate);

-- High balance filter
CREATE INDEX IX_ClaimLineTask_Tenant_InvoiceStatus_Balance
ON ClaimLineTask (TenantId, InvoiceStatus, BalanceDue DESC);

-- Aging filter (SLA tracking)
CREATE INDEX IX_ClaimLineTask_Tenant_InvoiceDate
ON ClaimLineTask (TenantId, InvoiceDate DESC);

-- Payor code filter (insurance-specific queries)
CREATE INDEX IX_ClaimLineTask_Tenant_PayorCode
ON ClaimLineTask (TenantId, PayorCode)
WHERE PayorCode IS NOT NULL;

-- Escalation filter (manager dashboard)
CREATE INDEX IX_ClaimLineTask_Tenant_Escalated
ON ClaimLineTask (TenantId, Escalated, EscalatedAt DESC)
WHERE Escalated = 1;

-- Denial tracking
CREATE INDEX IX_ClaimLineTask_Tenant_LastDenial
ON ClaimLineTask (TenantId, LastDenialDate DESC)
WHERE LastDenialDate IS NOT NULL;

-- Invoice lookup (unique, fast)
CREATE UNIQUE INDEX IX_ClaimLineTask_InvoiceNumber
ON ClaimLineTask (TenantId, InvoiceNumber)
INCLUDE (ClaimStatus, BalanceDue);
```

**Why These Indexes?**
- Most queries filter by TenantId first (multi-tenant isolation)
- Then by Status, Balance, Date, or PayorCode (user workflows)
- INCLUDE clause adds frequently-selected columns (avoids key lookups)
- Filtered indexes (WHERE clause) save space for sparse columns

**Index Size Estimate**:
- 10 indexes × 50 bytes/entry × 5M rows = 2.5 GB per tenant
- With partitioning: Only current partition's indexes in memory (~200MB)

---

### Computed Columns

```sql
-- Invoice Age (computed, persisted, indexed)
ALTER TABLE ClaimLineTask
ADD InvoiceAge AS DATEDIFF(day, InvoiceDate, GETUTCDATE()) PERSISTED;

-- Index on computed column
CREATE INDEX IX_ClaimLineTask_InvoiceAge
ON ClaimLineTask (TenantId, InvoiceAge DESC);

-- DOS Age (computed, persisted)
ALTER TABLE ClaimLineTask
ADD DosAge AS DATEDIFF(day, DateOfService, GETUTCDATE()) PERSISTED;
```

**Why Computed?**
- Age calculated on-the-fly (always current)
- Persisted = stored physically (can be indexed)
- No application code needed for age calculations

---

## API Response Strategy

### List Endpoint (`GET /api/tasks`)

**Problem**: Returning all 88 columns for 200 tasks = huge payload (500 KB+)

**Solution**: Field projection

```bash
# Default response (12 fields only)
GET /api/tasks?limit=50

# Response
{
  "items": [
    {
      "id": "abc-123",
      "invoiceNumber": "BBS3BF3M",
      "customerName": "John, Doe",
      "balanceDue": 34.66,
      "invoiceStatus": "Unadjudicated",
      "assignedPac": "CDALTON3",
      "invoiceAge": 15,
      "claimStatus": "Pending",
      "priority": "High",
      "escalated": false,
      "lastWorkedDate": "2025-01-31T00:00:00Z",
      "updatedAt": "2025-10-04T14:30:00Z"
    },
    // ... 49 more
  ],
  "totalCount": 5432,
  "pageSize": 50,
  "page": 1
}
```

**Custom Fields** (user selects which columns to include):
```bash
GET /api/tasks?fields=invoiceNumber,customerName,payorCode,denial1,denial2

# Response includes only requested fields
{
  "items": [
    {
      "invoiceNumber": "BBS3BF3M",
      "customerName": "John, Doe",
      "payorCode": "6AEMS",
      "denial1": null,
      "denial2": null
    },
    // ...
  ]
}
```

### Detail Endpoint (`GET /api/tasks/{id}`)

**Returns ALL 88 fields** (user clicked to see full details)

```json
{
  "id": "abc-123",
  "tenantId": "...",

  // Patient Info (11 fields)
  "accountNumber": "013-704-673",
  "customerId": "19366685",
  "customerName": "John, Doe",
  // ... all patient fields

  // Insurance Info (8 fields)
  "payorGroup": "6",
  "payorCode": "6AEMS",
  // ... all insurance fields

  // Billing Info (11 fields)
  "invoiceNumber": "BBS3BF3M",
  "balanceDue": 34.66,
  // ... all billing fields

  // ... (all 88 fields)

  // Computed fields
  "totalTimeSpentSeconds": 0,
  "isDueSoon": false,
  "agingDays": 15
}
```

---

## CSV Import Mapping

### ImportService Logic

```csharp
public async Task<FileUpload> ImportCsvAsync(Stream csvStream, Guid tenantId, Guid userId)
{
    using var reader = new StreamReader(csvStream);
    using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

    var records = csv.GetRecords<CsvClaimLineRecord>();

    foreach (var record in records.Chunk(5000)) // Process in batches
    {
        var tasks = record.Select(r => new ClaimLineTask
        {
            TenantId = tenantId,

            // Map CSV columns to DB columns
            AccountNumber = r.AccountNumber,
            CustomerId = r.CustomerId,
            CustomerName = r.CustomerName,
            DateOfBirth = ParseDateOfBirth(r.DOB), // YYYYMMDD → Date
            InsuredId = r.InsuredId,
            HicPrefix = r.HicPrefix,
            HicSuffix = r.HicSuffix,
            CompanyCode = r.Co,
            RegionCode = r.Rg,
            DistrictCode = r.Ds,
            BranchCode = r.Br,

            PayorGroup = r.PayorGroup,
            PayorCode = r.PayorCode,
            PayorType = r.PayorType,
            PrimarySecondary = r.PrimarySecondary,
            InitialClaimType = r.InitialClaimType,
            CustomerStatus = r.Status,
            PriceTable = r.PriceTable,
            State = r.State,

            InvoiceNumber = r.InvoiceNumber,
            InvoiceDate = ParseDate(r.InvoiceDate), // 7/13/2025 → Date
            InvoiceAge = r.InvoiceAge,
            InvoiceAgeBucket = r.InvoiceAgeBucket,
            DateOfService = ParseDate(r.DateOfService),
            DosAgeBucket = r.DosAgeBucket,
            ListPrice = r.ListPrice,
            AllowedAmount = r.AllowedAmount,
            DueAmount = r.DueAmount,
            AppliedAmount = r.AppliedAmount,
            BalanceDue = r.BalanceDue,

            ProductCode = r.ProductCode,
            ItemCode = r.ItemCode,
            HcpcsCode = r.HCPC,
            Modifier1 = r.MOD1,
            Modifier2 = r.MOD2,
            Modifier3 = r.MOD3,
            Modifier4 = r.MOD4,
            RxStatus = r.RxStatus,
            CustomerPay = r.CustomerPay,

            InvoiceStatus = r.InvoiceStatus,
            PrimaryOpen = r.PrimaryOpen,
            PrimaryInvoice = r.PrimaryInvoice,
            Last230WithPaymentApplied = r.Last230WithPaymentApplied,
            LastTransactionOnPrimaryInvoice = r.LastTransactionOnPrimaryInvoice,
            LastTransactionOnPrimaryInvoiceDate = ParseDateTime(r.LastTransactionOnPrimaryInvoiceDate),
            LastTransaction = r.LastTransaction,
            LastTransactionDate = ParseDateTime(r.LastTransactionDate),
            AuditFlag = r.Audit,
            PendingAdjustment = r.PendingAdjustment,
            ErrorFile = r.ErrorFileYN,

            LastFiledClaimDate = ParseDateTime(r.LastFiledClaimDate),
            LastFiledClaimType = r.LastFiledClaimType,
            LastFiledClaimUser = r.LastFiledClaimUser,
            LastFiledClaimCount = r.LastFiledClaimCount ?? 0,
            LastAdjustmentKeyedDate = ParseDateTime(r.LastAdjustmentKeyedDate),
            LastAdjustmentKeyedBy = r.LastAdjustmentKeyedBy,

            AssignedPac = r.AssignedPAC,
            AssignedTo = ResolveUserFromPac(r.AssignedPAC), // Map "CDALTON3" → User GUID
            LastWorkedDate = ParseDateTime(r.LastWorkedDate),
            LastWorkedBy = r.LastWorkedBy,
            RowTimestamp = ParseDateTime(r.ROW_TIMESTAMP),

            LastDenialDate = ParseDateTime(r.LastDenialDate),
            LastDenialPosted = ParseDateTime(r.LastDenialPosted),
            Denial1 = r.Denial1,
            Denial2 = r.Denial2,
            Denial3 = r.Denial3,
            Denial4 = r.Denial4,
            Denial5 = r.Denial5,
            Denial6 = r.Denial6,
            Denial7 = r.Denial7,
            Denial8 = r.Denial8,
            Denial10 = r.Denial10,
            Denial11 = r.Denial11,
            Denial12 = r.Denial12,
            Denial13 = r.Denial13,

            // System fields
            ClaimStatus = "Pending",
            Priority = DeterminePriority(r), // e.g., High if InvoiceAge > 60
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        }).ToList();

        await _dbContext.ClaimLineTasks.AddRangeAsync(tasks);
        await _dbContext.SaveChangesAsync();
    }
}
```

---

## Migration from ClickUp

### Data Mapping Challenges

1. **User Mapping**: `AssignedPAC = "CDALTON3"` → Find/Create User with email `cdalton3@accurioar.test`
2. **Status Mapping**: ClickUp status → Our `ClaimStatus` enum (Pending/InProgress/Completed)
3. **Tenant Assignment**: Need client name → TenantId lookup (e.g., Lincare → Guid)

### Migration Script

```sql
-- Temporary staging table (exact CSV structure)
CREATE TABLE ClaimLineTask_Staging (
    -- All 73 CSV columns as VARCHAR(MAX)
    AccountNumber VARCHAR(MAX),
    CustomerId VARCHAR(MAX),
    CustomerName VARCHAR(MAX),
    -- ...
);

-- Bulk insert CSV
BULK INSERT ClaimLineTask_Staging
FROM '/path/to/export.csv'
WITH (FORMAT = 'CSV', FIRSTROW = 2);

-- Transform and insert to main table
INSERT INTO ClaimLineTask (TenantId, AccountNumber, CustomerId, ...)
SELECT
    @TenantId,
    AccountNumber,
    CustomerId,
    -- ... type conversions, date parsing, etc.
FROM ClaimLineTask_Staging
WHERE CustomerName IS NOT NULL; -- Filter invalid rows

-- Drop staging table
DROP TABLE ClaimLineTask_Staging;
```

---

## Summary of Changes from Original Data Model

| Aspect | Original (Simplified) | Revised (Real-World) |
|--------|-----------------------|----------------------|
| **Columns** | ~15 core fields | 88 fields (73 CSV + 15 system) |
| **UI Strategy** | Single form | 8 tabs + customizable grid |
| **Storage** | ~500 bytes/row | ~2 KB/row |
| **Indexes** | 3-4 indexes | 8-10 composite indexes |
| **API Payload** | Always full object | Field projection (default 12 fields) |
| **PHI Fields** | 2 (Name, DOB) | 2 (same, encrypted) |
| **Denials** | Single field | 14 fields (Date + 13 codes) |
| **Complexity** | MVP-simplified | Production-ready, ClickUp parity |

---

## Next Steps

1. ✅ Update `contracts/*.yaml` to reflect 88-column schema (field projection support)
2. ✅ Update `quickstart.md` scenarios with real CSV column names
3. ✅ Create `ui-wireframes.md` showing tabbed interface mockups
4. ✅ Add validation rules for CSV import (required fields, data types)
5. ✅ Performance test with 500K row import

---

**Ready for Review**: This revised data model maintains **full data fidelity** with ClickUp while providing a **clean UI abstraction** via tabs and customizable grids.
