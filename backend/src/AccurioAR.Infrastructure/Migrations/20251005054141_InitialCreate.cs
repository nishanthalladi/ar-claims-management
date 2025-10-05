using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccurioAR.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Subdomain = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    LogoUrl = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    PrimaryColor = table.Column<string>(type: "TEXT", maxLength: 7, nullable: false),
                    SecondaryColor = table.Column<string>(type: "TEXT", maxLength: 7, nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    FirstName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    MfaEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastLoginAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AssignmentRules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TenantId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Method = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    TargetUserIds = table.Column<string>(type: "TEXT", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssignmentRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AssignmentRules_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClaimLineTasks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TenantId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClaimStatus = table.Column<string>(type: "TEXT", nullable: false),
                    Priority = table.Column<string>(type: "TEXT", nullable: false),
                    Escalated = table.Column<bool>(type: "INTEGER", nullable: false),
                    EscalatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    EscalationJustification = table.Column<string>(type: "TEXT", nullable: true),
                    AssignedTo = table.Column<Guid>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ResolutionCategory = table.Column<string>(type: "TEXT", nullable: true),
                    RootCauseCategory = table.Column<string>(type: "TEXT", nullable: true),
                    RootCauseDetail = table.Column<string>(type: "TEXT", nullable: true),
                    ResolutionAction = table.Column<string>(type: "TEXT", nullable: true),
                    Notes = table.Column<string>(type: "TEXT", nullable: true),
                    AccountNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CustomerId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CustomerName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    DateOfBirth = table.Column<DateTime>(type: "TEXT", nullable: true),
                    InsuredId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    HicPrefix = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    HicSuffix = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    CompanyCode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    RegionCode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    DistrictCode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    BranchCode = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    PayorGroup = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    PayorCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    PayorType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    PrimarySecondary = table.Column<string>(type: "TEXT", maxLength: 1, nullable: true),
                    InitialClaimType = table.Column<string>(type: "TEXT", maxLength: 1, nullable: true),
                    CustomerStatus = table.Column<string>(type: "TEXT", maxLength: 1, nullable: true),
                    PriceTable = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    State = table.Column<string>(type: "TEXT", maxLength: 2, nullable: true),
                    InvoiceNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    InvoiceDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    InvoiceAge = table.Column<int>(type: "INTEGER", nullable: false),
                    InvoiceAgeBucket = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    ListPrice = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    AllowedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    DueAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    AppliedAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    BalanceDue = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    InvoiceStatus = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    CustomerPay = table.Column<string>(type: "TEXT", maxLength: 1, nullable: true),
                    LastFiledClaimDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastFiledClaimType = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    DateOfService = table.Column<DateTime>(type: "TEXT", nullable: true),
                    DosAge = table.Column<int>(type: "INTEGER", nullable: false),
                    DosAgeBucket = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    ProductCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    ItemCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    HcpcsCode = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    Modifier1 = table.Column<string>(type: "TEXT", maxLength: 2, nullable: true),
                    Modifier2 = table.Column<string>(type: "TEXT", maxLength: 2, nullable: true),
                    Modifier3 = table.Column<string>(type: "TEXT", maxLength: 2, nullable: true),
                    Modifier4 = table.Column<string>(type: "TEXT", maxLength: 2, nullable: true),
                    RxStatus = table.Column<string>(type: "TEXT", maxLength: 1, nullable: true),
                    PrimaryOpen = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    PrimaryInvoice = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Last230WithPaymentApplied = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LastTransactionOnPrimInv = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LastTransactionOnDatePrimInv = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastTransaction = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LastTransactionDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Audit = table.Column<string>(type: "TEXT", maxLength: 1, nullable: true),
                    PendingAdjustment = table.Column<string>(type: "TEXT", maxLength: 1, nullable: true),
                    ErrorFile = table.Column<string>(type: "TEXT", maxLength: 1, nullable: true),
                    LastFiledClaimUser = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LastFiledClaimCount = table.Column<int>(type: "INTEGER", nullable: true),
                    LastAdjustmentKeyedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastAdjustmentKeyedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LastWorkedDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastWorkedBy = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    AssignedPac = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    LastDenialDate = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastDenialPosted = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Denial1 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial2 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial3 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial4 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial5 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial6 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial7 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial8 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial10 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial11 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial12 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    Denial13 = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    RowTimestamp = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaimLineTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClaimLineTasks_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaimLineTasks_Users_AssignedTo",
                        column: x => x.AssignedTo,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "FileUploads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TenantId = table.Column<Guid>(type: "TEXT", nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    BlobUri = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    TotalRecords = table.Column<int>(type: "INTEGER", nullable: false),
                    SuccessfulRecords = table.Column<int>(type: "INTEGER", nullable: false),
                    FailedRecords = table.Column<int>(type: "INTEGER", nullable: false),
                    UploadedBy = table.Column<Guid>(type: "TEXT", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ErrorDetails = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileUploads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FileUploads_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FileUploads_Users_UploadedBy",
                        column: x => x.UploadedBy,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserTenants",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TenantId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Role = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserTenants", x => new { x.UserId, x.TenantId });
                    table.ForeignKey(
                        name: "FK_UserTenants_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserTenants_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ActivityLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TenantId = table.Column<Guid>(type: "TEXT", nullable: false),
                    EntityType = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    EntityId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Action = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    OldValues = table.Column<string>(type: "TEXT", nullable: true),
                    NewValues = table.Column<string>(type: "TEXT", nullable: true),
                    IPAddress = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                    UserAgent = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    ClaimLineTaskId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActivityLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ActivityLogs_ClaimLineTasks_ClaimLineTaskId",
                        column: x => x.ClaimLineTaskId,
                        principalTable: "ClaimLineTasks",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActivityLogs_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ActivityLogs_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TimeEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClaimLineTaskId = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<Guid>(type: "TEXT", nullable: false),
                    DurationSeconds = table.Column<int>(type: "INTEGER", nullable: false),
                    Type = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimeEntries_ClaimLineTasks_ClaimLineTaskId",
                        column: x => x.ClaimLineTaskId,
                        principalTable: "ClaimLineTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TimeEntries_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLog_TenantId_EntityId_Timestamp",
                table: "ActivityLogs",
                columns: new[] { "TenantId", "EntityId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_ClaimLineTaskId",
                table: "ActivityLogs",
                column: "ClaimLineTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_ActivityLogs_UserId",
                table: "ActivityLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AssignmentRules_TenantId",
                table: "AssignmentRules",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimLineTask_AccountNumber_TenantId",
                table: "ClaimLineTasks",
                columns: new[] { "AccountNumber", "TenantId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClaimLineTask_InvoiceNumber_TenantId",
                table: "ClaimLineTasks",
                columns: new[] { "InvoiceNumber", "TenantId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClaimLineTask_LastWorkedDate",
                table: "ClaimLineTasks",
                column: "LastWorkedDate");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimLineTask_TenantId_Escalated_EscalatedAt",
                table: "ClaimLineTasks",
                columns: new[] { "TenantId", "Escalated", "EscalatedAt" },
                filter: "[Escalated] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ClaimLineTask_TenantId_PayorCode_InvoiceStatus",
                table: "ClaimLineTasks",
                columns: new[] { "TenantId", "PayorCode", "InvoiceStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_ClaimLineTask_TenantId_Priority_ClaimStatus",
                table: "ClaimLineTasks",
                columns: new[] { "TenantId", "Priority", "ClaimStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_ClaimLineTask_TenantId_Status_AssignedTo_InvoiceDate",
                table: "ClaimLineTasks",
                columns: new[] { "TenantId", "ClaimStatus", "AssignedTo", "InvoiceDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ClaimLineTasks_AssignedTo",
                table: "ClaimLineTasks",
                column: "AssignedTo");

            migrationBuilder.CreateIndex(
                name: "IX_FileUploads_TenantId",
                table: "FileUploads",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_FileUploads_UploadedBy",
                table: "FileUploads",
                column: "UploadedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Tenant_Subdomain",
                table: "Tenants",
                column: "Subdomain",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TimeEntries_ClaimLineTaskId",
                table: "TimeEntries",
                column: "ClaimLineTaskId");

            migrationBuilder.CreateIndex(
                name: "IX_TimeEntries_UserId",
                table: "TimeEntries",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_User_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserTenants_TenantId",
                table: "UserTenants",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActivityLogs");

            migrationBuilder.DropTable(
                name: "AssignmentRules");

            migrationBuilder.DropTable(
                name: "FileUploads");

            migrationBuilder.DropTable(
                name: "TimeEntries");

            migrationBuilder.DropTable(
                name: "UserTenants");

            migrationBuilder.DropTable(
                name: "ClaimLineTasks");

            migrationBuilder.DropTable(
                name: "Tenants");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
