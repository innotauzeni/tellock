using System;

namespace Domain.Entities
{
    /// <summary>
    /// Unlock Code - One-time use codes for manual device unlock
    /// Includes full audit trail
    /// </summary>
    public class UnlockCode
    {
        public Guid Id { get; set; }
        public string Code { get; set; } // 6-character unique code
        public Guid DeviceId { get; set; }
        public int PaymentNumber { get; set; }
        
        // Audit Trail
        public Guid GeneratedByUserId { get; set; }
        public string GeneratedByUserName { get; set; }
        public DateTime GeneratedAt { get; set; }
        public string GeneratedReason { get; set; }
        
        // Usage Tracking
        public bool IsUsed { get; set; }
        public DateTime? UsedAt { get; set; }
        public string UsedByDeviceId { get; set; }
        public string UsedByDeviceModel { get; set; }
        
        // Expiration
        public DateTime ExpiresAt { get; set; }
        public bool IsExpired => DateTime.UtcNow > ExpiresAt;
        
        // Status
        public string Status => IsUsed ? "Used" : IsExpired ? "Expired" : "Active";
        
        // Navigation
        public virtual Device Device { get; set; }
        public virtual AdminUser GeneratedBy { get; set; }
    }
}
