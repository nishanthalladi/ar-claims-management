using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AccurioAR.Core.Models;

public class Tenant
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Subdomain { get; set; } = string.Empty;

    [StringLength(500)]
    public string? LogoUrl { get; set; }

    [StringLength(7)]
    public string PrimaryColor { get; set; } = "#dc2626"; // Default red

    [StringLength(7)]
    public string SecondaryColor { get; set; } = "#ffffff";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual ICollection<UserTenant> UserTenants { get; set; } = new List<UserTenant>();

    public virtual ICollection<ClaimLineTask> ClaimLineTasks { get; set; } = new List<ClaimLineTask>();

    public virtual ICollection<AssignmentRule> AssignmentRules { get; set; } = new List<AssignmentRule>();

    public virtual ICollection<FileUpload> FileUploads { get; set; } = new List<FileUpload>();
}
