using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AccurioAR.Core.Models;

/// <summary>
/// Immutable audit log for HIPAA compliance
/// </summary>
public class ActivityLog
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    public Guid TenantId { get; set; }

    [Required]
    [StringLength(100)]
    public string EntityType { get; set; } = string.Empty; // ClaimLineTask, User, etc.

    [Required]
    public Guid EntityId { get; set; }

    [Required]
    [StringLength(100)]
    public string Action { get; set; } = string.Empty; // Created, Updated, Deleted, StatusChanged, etc.

    [Required]
    public Guid UserId { get; set; }

    [Required]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public string? OldValues { get; set; } // JSON

    public string? NewValues { get; set; } // JSON

    [StringLength(50)]
    public string? IPAddress { get; set; }

    [StringLength(500)]
    public string? UserAgent { get; set; }

    // Navigation properties
    [ForeignKey("TenantId")]
    public virtual Tenant? Tenant { get; set; }

    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
}
