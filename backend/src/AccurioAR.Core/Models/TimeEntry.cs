using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AccurioAR.Core.Models;

public class TimeEntry
{
    [Key]
    public Guid Id { get; set; }

    [Required]
    public Guid ClaimLineTaskId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [Required]
    public int DurationSeconds { get; set; }

    [Required]
    [StringLength(20)]
    public string Type { get; set; } = "Timer"; // Timer or Manual

    [StringLength(1000)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("ClaimLineTaskId")]
    public virtual ClaimLineTask ClaimLineTask { get; set; } = null!;

    [ForeignKey("UserId")]
    public virtual User User { get; set; } = null!;
}
