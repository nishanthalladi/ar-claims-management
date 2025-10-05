# Quickstart: Acceptancetest Scenarios

**Feature**: Accurio AR Tasks / Claims Management
**Date**: 2025-10-04
**Purpose**: Step-by-step manual test scenarios to validate feature acceptance criteria

## Prerequisites

1. **Environment**: Development or staging environment with test data
2. **Test Users**:
   - System Admin: `admin@accurioar.test` (password: Test123!)
   - AR Specialist: `specialist@accurioar.test` (password: Test123!)
   - Manager: `manager@accurioar.test` (password: Test123!)
   - Client User: `client@lincare.test` (password: Test123!)
   - Auditor: `auditor@accurioar.test` (password: Test123!)
3. **Test Tenant**: Lincare (subdomain: `lincare.app.com`)
4. **Test Data**: `test-data/sample-claims-50k.csv` (50,000 claim lines)

---

## Scenario 1: File Ingestion and Auto-Assignment

**Acceptance Criteria (from spec.md:77)**:
> Given a CSV file with 50,000 claim lines, When uploaded by an administrator, Then all valid claim lines are parsed into tasks and automatically assigned to AR Specialists based on configured rules within 5 minutes.

### Steps

1. **Login as System Admin**
   ```
   Navigate to: https://lincare.app.com/login
   Enter email: admin@accurioar.test
   Enter password: Test123!
   Complete MFA (if prompted)
   ✅ Expected: Redirected to dashboard
   ```

2. **Verify Assignment Rule Exists**
   ```
   Navigate to: Admin → Assignment Rules
   ✅ Expected: See rule "Lincare Round-Robin" (active)
   - Method: RoundRobin
   - Target Users: specialist@accurioar.test, specialist2@accurioar.test
   ```

3. **Upload Test CSV File**
   ```
   Navigate to: File Uploads → New Upload
   Drag and drop: test-data/sample-claims-50k.csv
   OR Click "Select File" and browse
   ✅ Expected: File upload progress bar appears
   ✅ Expected: Upload completes with status "Pending"
   ```

4. **Monitor Processing Status**
   ```
   Stay on File Uploads page (auto-refreshes every 5 seconds)
   Status transitions: Pending → Processing → Completed
   ✅ Expected: Status = "Completed" within 5 minutes
   ✅ Expected: Total Records = 50,000
   ✅ Expected: Successful Records = 50,000 (or < 50,000 if validation errors)
   ✅ Expected: Failed Records = 0 (or > 0 with error details shown)
   ```

5. **Verify Tasks Created**
   ```
   Navigate to: Tasks → All Tasks
   Filter: Uploaded in last 10 minutes
   ✅ Expected: 50,000 tasks visible (paginated)
   ✅ Expected: All tasks have AssignedTo field populated
   ✅ Expected: Tasks distributed roughly equally between specialist@accurioar.test and specialist2@accurioar.test
   ```

6. **Check Processing Time**
   ```
   In File Upload details, note:
   - Uploaded At: [timestamp1]
   - Processed At: [timestamp2]
   ✅ Expected: (timestamp2 - timestamp1) < 5 minutes
   ```

---

## Scenario 2: Task Filtering and Bulk Updates

**Acceptance Criteria (from spec.md:78)**:
> Given an AR Specialist has 200 assigned tasks, When they filter by "Priority: High" and "Client: Lincare", Then only matching tasks appear and they can bulk-update status on selected tasks.

### Steps

1. **Login as AR Specialist**
   ```
   Navigate to: https://lincare.app.com/login
   Enter email: specialist@accurioar.test
   Enter password: Test123!
   ✅ Expected: Redirected to "My Tasks" view
   ```

2. **Verify Total Assigned Tasks**
   ```
   Check header badge: "My Tasks (XXX)" where XXX ≈ 200
   ✅ Expected: Task count shows 200+ tasks assigned to you
   ```

3. **Apply Filters**
   ```
   In filter panel:
   - Priority: Select "High" from dropdown
   - Client: Select "Lincare" from dropdown
   Click "Apply Filters"
   ✅ Expected: Task list updates immediately (< 1 second)
   ✅ Expected: Only tasks with Priority=High and Client=Lincare visible
   ✅ Expected: Task count badge updates (e.g., "Filtered: 45 of 200")
   ```

4. **Select Multiple Tasks**
   ```
   Check checkboxes for first 10 tasks in filtered list
   ✅ Expected: Bulk action toolbar appears at top
   ✅ Expected: Selected count shows "10 tasks selected"
   ```

5. **Bulk Update Status**
   ```
   In bulk action toolbar:
   - Click "Update Status" button
   - Select "In Progress" from dropdown
   - Click "Apply"
   ✅ Expected: Confirmation dialog appears
   ✅ Expected: "Update 10 tasks to In Progress?"
   Click "Confirm"
   ✅ Expected: Success message "10 tasks updated"
   ✅ Expected: Selected tasks now show status "In Progress"
   ✅ Expected: Task list refreshes automatically
   ```

6. **Verify Audit Log**
   ```
   Click on first updated task → View Details
   Scroll to Activity History section
   ✅ Expected: Entry "Status changed from Pending to InProgress by specialist@accurioar.test at [timestamp]"
   ```

---

## Scenario 3: Time Tracking with Timer

**Acceptance Criteria (from spec.md:79)**:
> Given an AR Specialist is working on a claim task, When they start a timer, add resolution category "Claim Resubmitted", and stop the timer, Then the time entry, resolution, and status change are recorded with timestamp and user ID.

### Steps

1. **Open Task Detail**
   ```
   From "My Tasks", click on any task with Status = "Pending"
   ✅ Expected: Task detail page opens
   ✅ Expected: Timer widget shows "00:00" (not running)
   ```

2. **Start Timer**
   ```
   Click "Start Timer" button
   ✅ Expected: Timer starts counting up (e.g., "00:01", "00:02", ...)
   ✅ Expected: Button text changes to "Stop Timer"
   ✅ Expected: Timer color changes to green (indicating active)
   ```

3. **Work on Task (simulate)**
   ```
   Wait for 1 minute 26 seconds (timer shows "01:26")
   Add notes in "Comments" field: "Verified patient eligibility, resubmitting claim"
   ```

4. **Select Resolution Category**
   ```
   In "Resolution Category" dropdown, select "Claim Resubmitted"
   ✅ Expected: Dropdown value updates
   ✅ Expected: Status auto-changes to "Completed" (if configured)
   ```

5. **Stop Timer**
   ```
   Click "Stop Timer" button
   ✅ Expected: Timer stops at "01:26"
   ✅ Expected: Confirmation dialog "Save time entry of 1m 26s?"
   Click "Save"
   ✅ Expected: Success message "Time entry saved"
   ```

6. **Verify Time Entry Recorded**
   ```
   In Task Detail, expand "Time Entries" section
   ✅ Expected: New entry shows:
   - Duration: "1m 26s" (86 seconds)
   - Type: Timer
   - User: specialist@accurioar.test
   - Timestamp: [current time]
   ```

7. **Verify Activity Log**
   ```
   In Task Detail, expand "Activity History" section
   ✅ Expected: 3 entries logged:
   1. "Resolution category set to 'Claim Resubmitted' by specialist@accurioar.test at [timestamp]"
   2. "Status changed from Pending to Completed by specialist@accurioar.test at [timestamp]"
   3. "Time entry added: 86 seconds (Timer) by specialist@accurioar.test at [timestamp]"
   ```

---

## Scenario 4: Escalation Workflow

**Acceptance Criteria (from spec.md:80)**:
> Given an AR Specialist encounters a complex issue, When they click "Escalate" and provide justification, Then the task is routed to a Manager with notification and timestamp captured.

### Steps

1. **Identify Complex Task**
   ```
   From "My Tasks", click on task with multiple denials or unusual claim status
   ✅ Expected: Task detail page opens
   ✅ Expected: "Escalate" button visible in header
   ```

2. **Click Escalate**
   ```
   Click "Escalate" button
   ✅ Expected: Escalation dialog appears
   ✅ Expected: Justification text area visible (required field)
   ```

3. **Provide Justification**
   ```
   Enter justification: "Patient eligibility cannot be verified after 3 attempts. Payer denies coverage but patient claims active insurance. Need manager review for appeal."
   ✅ Expected: Character count shows (e.g., "120 / 1000")
   Click "Submit Escalation"
   ✅ Expected: Confirmation "Task escalated to manager"
   ```

4. **Verify Task Status**
   ```
   Check task detail page:
   ✅ Expected: Escalated badge/tag appears (red or orange)
   ✅ Expected: Task status remains "In Progress" (not changed)
   ✅ Expected: Justification visible in Escalation section
   ✅ Expected: "Escalated At" timestamp shows current time
   ✅ Expected: "Escalated By" shows specialist@accurioar.test
   ```

5. **Verify Manager Notification (as Manager)**
   ```
   Logout and login as: manager@accurioar.test
   Navigate to: Dashboard → Escalations
   ✅ Expected: New escalation appears in list
   ✅ Expected: Task details visible with justification
   ✅ Expected: Email notification received (check inbox)
   ```

6. **Verify Shared Access**
   ```
   As Manager, click on escalated task
   ✅ Expected: Task details visible
   ✅ Expected: Can add comments and time entries
   ✅ Expected: AssignedTo still shows specialist@accurioar.test (not transferred)

   Logout and login as: specialist@accurioar.test
   Navigate to: My Tasks
   ✅ Expected: Escalated task still appears in "My Tasks" (not removed)
   ✅ Expected: Escalated badge visible
   ```

---

## Scenario 5: Manager Dashboard

**Acceptance Criteria (from spec.md:81)**:
> Given a Manager views the client dashboard, When filtering by "This Week" and "Client: Lincare", Then real-time metrics show task volumes, completion rates, throughput, and exceptions.

### Steps

1. **Login as Manager**
   ```
   Navigate to: https://lincare.app.com/login
   Enter email: manager@accurioar.test
   Enter password: Test123!
   ✅ Expected: Redirected to Manager Dashboard
   ```

2. **Apply Filters**
   ```
   In dashboard filter panel:
   - Date Range: Select "This Week" from dropdown
   - Client: Select "Lincare" from dropdown
   Click "Apply"
   ✅ Expected: Dashboard metrics update immediately (< 1 second)
   ```

3. **Verify Task Volumes**
   ```
   Check "Task Volume" card:
   ✅ Expected: Displays total tasks for this week (e.g., 1,234)
   ✅ Expected: Shows breakdown by status:
     - Pending: XXX tasks
     - In Progress: XXX tasks
     - Completed: XXX tasks
     - Escalated: XXX tasks
   ✅ Expected: Pie chart or bar chart visualization
   ```

4. **Verify Completion Rate**
   ```
   Check "Completion Rate" card:
   ✅ Expected: Displays percentage (e.g., "78.5%")
   ✅ Expected: Formula: (Completed Tasks / Total Tasks) × 100
   ✅ Expected: Trend indicator (up/down vs. last week)
   ```

5. **Verify Throughput**
   ```
   Check "Throughput" card:
   ✅ Expected: Displays tasks completed per day (e.g., "245 tasks/day")
   ✅ Expected: Line chart showing daily throughput for this week
   ```

6. **Verify Exceptions**
   ```
   Check "Escalations" card:
   ✅ Expected: Displays count of escalated tasks (e.g., "12 escalations")
   ✅ Expected: Shows average resolution time (e.g., "3.5 hours")
   ✅ Expected: Link to "View All Escalations" → navigates to escalation queue
   ```

7. **Test Real-Time Updates**
   ```
   Open second browser window/tab as specialist@accurioar.test
   Complete a task in progress

   In manager dashboard (first window):
   ✅ Expected: Metrics update automatically within 5 seconds (SignalR push)
   ✅ Expected: "Completed" count increments by 1
   ✅ Expected: "In Progress" count decrements by 1
   ✅ Expected: No page refresh required
   ```

---

## Scenario 6: Audit Trail for Compliance

**Acceptance Criteria (from spec.md:82)**:
> Given an Auditor reviews a specific claim line task, When accessing the audit trail, Then every status change, time entry, and user action is visible in chronological order with full details.

### Steps

1. **Login as Auditor**
   ```
   Navigate to: https://lincare.app.com/login
   Enter email: auditor@accurioar.test
   Enter password: Test123!
   ✅ Expected: Redirected to Audit Dashboard
   ```

2. **Search for Specific Task**
   ```
   In search bar, enter: Claim ID "CLM-12345" or Claim Line ID "CL-67890"
   Click "Search"
   ✅ Expected: Task details appear
   ✅ Expected: Read-only view (no edit buttons visible)
   ```

3. **View Complete Activity History**
   ```
   Click "Full Audit Trail" tab
   ✅ Expected: Chronological list of all actions (newest first)
   ✅ Expected: Each entry includes:
     - Timestamp (ISO 8601 format with timezone)
     - User ID and name (e.g., "specialist@accurioar.test - John Doe")
     - Action type (Created, Updated, Escalated, etc.)
     - Old Values (JSON or formatted display)
     - New Values (JSON or formatted display)
     - IP Address
     - User Agent
   ```

4. **Verify Immutability**
   ```
   Check page source or network tab (DevTools):
   ✅ Expected: No DELETE or UPDATE buttons/APIs for audit log entries
   ✅ Expected: All entries are append-only
   ```

5. **Filter Audit Log**
   ```
   In audit trail, apply filters:
   - Action Type: "Status Change"
   - Date Range: "Last 30 days"
   Click "Filter"
   ✅ Expected: Only status change entries visible
   ```

6. **Export Audit Log**
   ```
   Click "Export to CSV" button
   ✅ Expected: CSV file downloads with all visible audit entries
   ✅ Expected: File includes all columns (timestamp, user, action, old/new values, IP, user agent)
   ✅ Expected: PHI properly encrypted in export (if applicable)
   ```

---

## Scenario 7: Client User Access (Multi-Tenancy)

**Acceptance Criteria (from spec.md:83)**:
> Given a Client User logs in with their credentials, When accessing the application, Then they see only their tenant's branded interface and data, with read-only dashboard access.

### Steps

1. **Login as Client User**
   ```
   Navigate to: https://lincare.app.com/login
   Enter email: client@lincare.test
   Enter password: Test123!
   ✅ Expected: Redirected to Client Dashboard
   ```

2. **Verify Branding**
   ```
   Check page header and colors:
   ✅ Expected: Lincare logo visible (top-left)
   ✅ Expected: Primary color matches Lincare brand (e.g., #0066cc)
   ✅ Expected: Page title shows "Lincare AR Dashboard"
   ```

3. **Verify Tenant Isolation**
   ```
   Check dashboard metrics:
   ✅ Expected: Only Lincare tasks visible (no other clients' data)
   ✅ Expected: Tenant filter dropdown NOT visible (locked to Lincare)
   ```

4. **Verify Read-Only Access**
   ```
   Try to access task detail page (if allowed):
   ✅ Expected: Task details visible but no edit buttons
   ✅ Expected: No "Escalate", "Update Status", or "Add Comment" buttons

   Try to access admin pages directly (URL manipulation):
   Navigate to: https://lincare.app.com/admin/users
   ✅ Expected: HTTP 403 Forbidden or redirect to dashboard
   ✅ Expected: Error message "You do not have permission to access this resource"
   ```

5. **Verify Dashboard Metrics**
   ```
   Check available metrics:
   ✅ Expected: Task counts by status (Completed, Pending, In Progress)
   ✅ Expected: Completion rate percentage
   ✅ Expected: Average resolution time
   ✅ Expected: NO sensitive specialist-level data (e.g., individual specialist performance)
   ```

6. **Test Cross-Tenant Access Prevention**
   ```
   Attempt URL manipulation:
   Change subdomain: https://lincare.app.com → https://otherclient.app.com
   ✅ Expected: Logged out or redirected to https://lincare.app.com
   ✅ Expected: Cannot access other tenants' data
   ```

---

## Scenario 8: Tenant Branding Configuration

**Acceptance Criteria (from spec.md:84)**:
> Given a System Administrator creates a new client tenant, When configuring name, logo, colors, and subdomain, Then the branded experience applies immediately to that tenant only.

### Steps

1. **Login as System Admin**
   ```
   Navigate to: https://app.com/login (base domain, not tenant subdomain)
   Enter email: admin@accurioar.test
   Enter password: Test123!
   ✅ Expected: Redirected to System Admin Dashboard
   ```

2. **Create New Tenant**
   ```
   Navigate to: Admin → Tenants → Add New Tenant
   Enter details:
   - Name: "Test Hospital"
   - Subdomain: "testhospital"
   - Primary Color: #ff6600 (orange)
   - Secondary Color: #ffffff (white)
   - Logo: Upload test-logo.png (< 2MB)
   Click "Create Tenant"
   ✅ Expected: Success message "Tenant created"
   ✅ Expected: Tenant ID generated (GUID)
   ```

3. **Verify Subdomain Works**
   ```
   Open new browser window (incognito):
   Navigate to: https://testhospital.app.com/login
   ✅ Expected: Login page loads
   ✅ Expected: Page title shows "Test Hospital Login"
   ```

4. **Verify Branding Applied**
   ```
   On login page:
   ✅ Expected: Test Hospital logo visible (top-center)
   ✅ Expected: Primary color (#ff6600) applied to buttons and header
   ✅ Expected: Secondary color (#ffffff) applied to background or text
   ```

5. **Create Test User for New Tenant**
   ```
   As System Admin (original window):
   Navigate to: Admin → Users → Add New User
   Enter details:
   - Email: testuser@testhospital.test
   - First Name: Test
   - Last Name: User
   - Role: ClientUser
   - Assigned Tenants: [Select "Test Hospital"]
   Click "Create User"
   ✅ Expected: Success message "User created"
   ✅ Expected: Email sent to testuser@testhospital.test with temporary password
   ```

6. **Login as New Tenant User**
   ```
   In incognito window:
   Login with: testuser@testhospital.test
   Password: [temporary password from email]
   ✅ Expected: Redirected to Test Hospital Dashboard
   ✅ Expected: Branding matches Test Hospital (orange logo and colors)
   ✅ Expected: NO Lincare branding visible
   ```

7. **Verify Immediate Application**
   ```
   As System Admin, update Test Hospital branding:
   Change Primary Color: #ff6600 → #cc0000 (red)
   Click "Save Changes"
   ✅ Expected: Success message "Tenant updated"

   In incognito window (testuser still logged in):
   Refresh page (F5)
   ✅ Expected: Primary color immediately changes to red (#cc0000)
   ✅ Expected: No logout/login required
   ```

8. **Verify Base Domain Unchanged**
   ```
   As System Admin (original window):
   Navigate to: https://app.com/admin/tenants
   ✅ Expected: Base domain branding unchanged (default AccurioAR colors)
   ✅ Expected: No tenant-specific branding applied to admin interface
   ```

---

## Performance Validation

### Load Test: 50K Record Upload

**Goal**: Verify p95 latency < 5 minutes for 50K record ingestion

**Steps**:
1. Generate test CSV with 50,000 valid claim lines
2. Upload via API or UI (as System Admin)
3. Monitor processing time: `ProcessedAt - UploadedAt`
4. **Pass Criteria**: Processing completes in < 5 minutes (300 seconds)

**Metrics to Collect**:
- Total processing time
- Records per second throughput
- Database CPU/memory usage during processing
- Queue depth (if using Azure Storage Queue)

### Concurrent User Test

**Goal**: Verify 1,000 concurrent users without material degradation

**Steps**:
1. Use load testing tool (JMeter, k6, or Artillery)
2. Simulate 1,000 concurrent users:
   - 70% viewing "My Tasks" (GET /api/tasks)
   - 20% updating task status (PATCH /api/tasks/{id})
   - 10% viewing dashboard (GET /api/dashboards)
3. Run for 10 minutes
4. **Pass Criteria**:
   - p95 API latency < 2 seconds
   - No 500 errors
   - No database connection pool exhaustion

---

## Test Data Cleanup

After completing all scenarios:

```sql
-- Delete test uploads
DELETE FROM FileUploads WHERE TenantId = '<Lincare Tenant ID>' AND UploadedAt > '<test start time>';

-- Delete test tasks
DELETE FROM ClaimLineTasks WHERE TenantId = '<Lincare Tenant ID>' AND CreatedAt > '<test start time>';

-- Delete test tenant (optional, if created for testing)
DELETE FROM Tenants WHERE Subdomain = 'testhospital';
```

---

**Next Steps**: Run automated integration tests based on these scenarios (see `backend/tests/AccurioAR.Api.Tests/IntegrationTests/`)
