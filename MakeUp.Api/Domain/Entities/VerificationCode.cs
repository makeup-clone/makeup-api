using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Domain.Entities;

[Table("tbl_VerificationCodes")]
[Index(nameof(UserId), nameof(Purpose))]
public class VerificationCode : BaseEntity<long>
{
    public long UserId { get; set; }
    public VerificationPurpose Purpose { get; set; }

    [MaxLength(128)]
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int AttemptsCount { get; set; }
    public DateTime? UsedAt { get; set; }
}