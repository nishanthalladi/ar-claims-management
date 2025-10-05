using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AccurioAR.Core.Models;

/// <summary>
/// ClaimLineTask entity - 88 columns (73 from CSV + 15 system fields)
/// Represents a single claim line task for AR specialists to process
/// </summary>
public class ClaimLineTask
{
    // ===== SYSTEM FIELDS (15) =====

    [Key]
    public Guid Id { get; set; }

    [Required]
    public Guid TenantId { get; set; }

    public string ClaimStatus { get; set; } = "Pending"; // Pending, InProgress, Completed, Escalated

    public string Priority { get; set; } = "Medium"; // Low, Medium, High

    public bool Escalated { get; set; } = false;

    public DateTime? EscalatedAt { get; set; }

    public string? EscalationJustification { get; set; }

    public Guid? AssignedTo { get; set; } // UserId

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public string? ResolutionCategory { get; set; }

    public string? RootCauseCategory { get; set; }

    public string? RootCauseDetail { get; set; }

    public string? ResolutionAction { get; set; }

    public string? Notes { get; set; }

    // ===== GROUP 1: PATIENT/CUSTOMER INFORMATION (11) =====

    [StringLength(50)]
    public string? AccountNumber { get; set; }

    [StringLength(50)]
    public string? CustomerId { get; set; }

    [StringLength(200)]
    public string? CustomerName { get; set; } // PHI - will be encrypted

    public DateTime? DateOfBirth { get; set; } // PHI - will be encrypted

    [StringLength(50)]
    public string? InsuredId { get; set; }

    [StringLength(10)]
    public string? HicPrefix { get; set; }

    [StringLength(10)]
    public string? HicSuffix { get; set; }

    [StringLength(10)]
    public string? CompanyCode { get; set; }

    [StringLength(10)]
    public string? RegionCode { get; set; }

    [StringLength(10)]
    public string? DistrictCode { get; set; }

    [StringLength(10)]
    public string? BranchCode { get; set; }

    // ===== GROUP 2: PAYOR/INSURANCE INFORMATION (8) =====

    [StringLength(50)]
    public string? PayorGroup { get; set; }

    [StringLength(50)]
    public string? PayorCode { get; set; }

    [StringLength(50)]
    public string? PayorType { get; set; }

    [StringLength(1)]
    public string? PrimarySecondary { get; set; } // P or S

    [StringLength(1)]
    public string? InitialClaimType { get; set; }

    [StringLength(1)]
    public string? CustomerStatus { get; set; }

    [StringLength(20)]
    public string? PriceTable { get; set; }

    [StringLength(2)]
    public string? State { get; set; }

    // ===== GROUP 3: INVOICE/BILLING INFORMATION (13) =====

    [Required]
    [StringLength(50)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required]
    public DateTime InvoiceDate { get; set; } // PARTITION KEY

    public int InvoiceAge { get; set; } // Computed: days since InvoiceDate

    [StringLength(20)]
    public string? InvoiceAgeBucket { get; set; } // 0-30, 31-60, 61-90, 90+

    [Column(TypeName = "decimal(18,2)")]
    public decimal? ListPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? AllowedAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? DueAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? AppliedAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? BalanceDue { get; set; }

    [StringLength(50)]
    public string? InvoiceStatus { get; set; }

    [StringLength(1)]
    public string? CustomerPay { get; set; } // Y or N

    public DateTime? LastFiledClaimDate { get; set; }

    [StringLength(10)]
    public string? LastFiledClaimType { get; set; }

    // ===== GROUP 4: SERVICE INFORMATION (12) =====

    public DateTime? DateOfService { get; set; }

    public int DosAge { get; set; } // Computed: days since DateOfService

    [StringLength(20)]
    public string? DosAgeBucket { get; set; }

    [StringLength(20)]
    public string? ProductCode { get; set; }

    [StringLength(20)]
    public string? ItemCode { get; set; }

    [StringLength(20)]
    public string? HcpcsCode { get; set; }

    [StringLength(2)]
    public string? Modifier1 { get; set; }

    [StringLength(2)]
    public string? Modifier2 { get; set; }

    [StringLength(2)]
    public string? Modifier3 { get; set; }

    [StringLength(2)]
    public string? Modifier4 { get; set; }

    [StringLength(1)]
    public string? RxStatus { get; set; } // Y or N

    [StringLength(50)]
    public string? PrimaryOpen { get; set; }

    // ===== GROUP 5: STATUS/TRACKING (12) =====

    [StringLength(50)]
    public string? PrimaryInvoice { get; set; }

    [StringLength(100)]
    public string? Last230WithPaymentApplied { get; set; }

    [StringLength(100)]
    public string? LastTransactionOnPrimInv { get; set; }

    public DateTime? LastTransactionOnDatePrimInv { get; set; }

    [StringLength(100)]
    public string? LastTransaction { get; set; }

    public DateTime? LastTransactionDate { get; set; }

    [StringLength(1)]
    public string? Audit { get; set; } // Y or N

    [StringLength(1)]
    public string? PendingAdjustment { get; set; } // Y or N

    [StringLength(1)]
    public string? ErrorFile { get; set; } // Y or N

    [StringLength(100)]
    public string? LastFiledClaimUser { get; set; }

    public int? LastFiledClaimCount { get; set; }

    public DateTime? LastAdjustmentKeyedDate { get; set; }

    // ===== GROUP 6: ASSIGNMENT/WORK TRACKING (4) =====

    [StringLength(100)]
    public string? LastAdjustmentKeyedBy { get; set; }

    public DateTime? LastWorkedDate { get; set; }

    [StringLength(100)]
    public string? LastWorkedBy { get; set; }

    [StringLength(100)]
    public string? AssignedPac { get; set; }

    // ===== GROUP 7: DENIALS (14) =====

    public DateTime? LastDenialDate { get; set; }

    public DateTime? LastDenialPosted { get; set; }

    [StringLength(50)]
    public string? Denial1 { get; set; }

    [StringLength(50)]
    public string? Denial2 { get; set; }

    [StringLength(50)]
    public string? Denial3 { get; set; }

    [StringLength(50)]
    public string? Denial4 { get; set; }

    [StringLength(50)]
    public string? Denial5 { get; set; }

    [StringLength(50)]
    public string? Denial6 { get; set; }

    [StringLength(50)]
    public string? Denial7 { get; set; }

    [StringLength(50)]
    public string? Denial8 { get; set; }

    [StringLength(50)]
    public string? Denial10 { get; set; }

    [StringLength(50)]
    public string? Denial11 { get; set; }

    [StringLength(50)]
    public string? Denial12 { get; set; }

    [StringLength(50)]
    public string? Denial13 { get; set; }

    // ===== TIMESTAMP FROM CSV =====

    public DateTime? RowTimestamp { get; set; }

    // ===== NAVIGATION PROPERTIES =====

    [ForeignKey("TenantId")]
    public virtual Tenant? Tenant { get; set; }

    [ForeignKey("AssignedTo")]
    public virtual User? AssignedUser { get; set; }

    public virtual ICollection<TimeEntry> TimeEntries { get; set; } = new List<TimeEntry>();

    public virtual ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
}
