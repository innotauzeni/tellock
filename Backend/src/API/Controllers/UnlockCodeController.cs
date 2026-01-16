using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Domain.Entities;
using Infrastructure.Persistence;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UnlockCodeController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private const string SECRET_SALT = "LockP_Secret_2026"; // Match Android app

        public UnlockCodeController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Generate one-time unlock code
        /// </summary>
        [HttpPost("generate")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UnlockCodeResponse>> GenerateUnlockCode([FromBody] GenerateUnlockCodeRequest request)
        {
            try
            {
                // Verify device exists
                var device = await _context.Devices.FindAsync(request.DeviceId);
                if (device == null)
                {
                    return NotFound(new { error = "Device not found" });
                }

                // Get user info from claims
                var userId = Guid.Parse(User.FindFirst("userId")?.Value ?? Guid.Empty.ToString());
                var userName = User.FindFirst("userName")?.Value ?? "Unknown";

                // Generate unique code
                var code = GenerateUniqueCode(request.DeviceId.ToString(), request.PaymentNumber);

                // Create unlock code entity
                var unlockCode = new UnlockCode
                {
                    Id = Guid.NewGuid(),
                    Code = code,
                    DeviceId = request.DeviceId,
                    PaymentNumber = request.PaymentNumber,
                    GeneratedByUserId = userId,
                    GeneratedByUserName = userName,
                    GeneratedAt = DateTime.UtcNow,
                    GeneratedReason = request.Reason ?? "Manual unlock requested",
                    IsUsed = false,
                    ExpiresAt = DateTime.UtcNow.AddHours(24), // Expires in 24 hours
                };

                _context.UnlockCodes.Add(unlockCode);
                await _context.SaveChangesAsync();

                return Ok(new UnlockCodeResponse
                {
                    Code = code,
                    DeviceId = device.Id.ToString(),
                    DeviceModel = device.Model,
                    PaymentNumber = request.PaymentNumber,
                    GeneratedBy = userName,
                    GeneratedAt = unlockCode.GeneratedAt,
                    ExpiresAt = unlockCode.ExpiresAt,
                    Message = "Unlock code generated successfully. Valid for 24 hours."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Verify and use unlock code
        /// </summary>
        [HttpPost("verify")]
        [AllowAnonymous]
        public async Task<ActionResult<VerifyUnlockCodeResponse>> VerifyUnlockCode([FromBody] VerifyUnlockCodeRequest request)
        {
            try
            {
                // Find unlock code
                var unlockCode = await _context.UnlockCodes
                    .Include(u => u.Device)
                    .FirstOrDefaultAsync(u => u.Code == request.Code && u.DeviceId == request.DeviceId);

                if (unlockCode == null)
                {
                    return NotFound(new { error = "Invalid unlock code" });
                }

                // Check if already used
                if (unlockCode.IsUsed)
                {
                    return BadRequest(new { 
                        error = "Code already used",
                        usedAt = unlockCode.UsedAt,
                        usedBy = unlockCode.UsedByDeviceId
                    });
                }

                // Check if expired
                if (unlockCode.IsExpired)
                {
                    return BadRequest(new { 
                        error = "Code expired",
                        expiredAt = unlockCode.ExpiresAt
                    });
                }

                // Mark as used
                unlockCode.IsUsed = true;
                unlockCode.UsedAt = DateTime.UtcNow;
                unlockCode.UsedByDeviceId = request.DeviceId.ToString();
                unlockCode.UsedByDeviceModel = unlockCode.Device?.Model ?? "Unknown";

                await _context.SaveChangesAsync();

                return Ok(new VerifyUnlockCodeResponse
                {
                    Success = true,
                    Message = "Unlock code verified successfully",
                    DeviceId = unlockCode.DeviceId.ToString(),
                    PaymentNumber = unlockCode.PaymentNumber,
                    UnlockedAt = unlockCode.UsedAt.Value
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get unlock code audit trail
        /// </summary>
        [HttpGet("audit")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UnlockCodeAuditResponse>> GetAuditTrail(
            [FromQuery] Guid? deviceId = null,
            [FromQuery] int? days = 30)
        {
            try
            {
                var cutoffDate = DateTime.UtcNow.AddDays(-days.Value);

                var query = _context.UnlockCodes
                    .Include(u => u.Device)
                    .Include(u => u.GeneratedBy)
                    .Where(u => u.GeneratedAt >= cutoffDate);

                if (deviceId.HasValue)
                {
                    query = query.Where(u => u.DeviceId == deviceId.Value);
                }

                var codes = await query
                    .OrderByDescending(u => u.GeneratedAt)
                    .Select(u => new UnlockCodeAuditEntry
                    {
                        Code = u.Code,
                        DeviceId = u.DeviceId.ToString(),
                        DeviceModel = u.Device.Model,
                        PaymentNumber = u.PaymentNumber,
                        GeneratedBy = u.GeneratedByUserName,
                        GeneratedAt = u.GeneratedAt,
                        GeneratedReason = u.GeneratedReason,
                        IsUsed = u.IsUsed,
                        UsedAt = u.UsedAt,
                        UsedByDevice = u.UsedByDeviceId,
                        ExpiresAt = u.ExpiresAt,
                        Status = u.Status
                    })
                    .ToListAsync();

                return Ok(new UnlockCodeAuditResponse
                {
                    TotalCodes = codes.Count,
                    UsedCodes = codes.Count(c => c.IsUsed),
                    ExpiredCodes = codes.Count(c => c.Status == "Expired"),
                    ActiveCodes = codes.Count(c => c.Status == "Active"),
                    Codes = codes
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Get unlock codes for specific device
        /// </summary>
        [HttpGet("device/{deviceId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> GetDeviceUnlockCodes(Guid deviceId)
        {
            try
            {
                var codes = await _context.UnlockCodes
                    .Where(u => u.DeviceId == deviceId)
                    .OrderByDescending(u => u.GeneratedAt)
                    .Select(u => new
                    {
                        u.Code,
                        u.PaymentNumber,
                        u.GeneratedByUserName,
                        u.GeneratedAt,
                        u.IsUsed,
                        u.UsedAt,
                        u.ExpiresAt,
                        u.Status
                    })
                    .ToListAsync();

                return Ok(codes);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Generate unique unlock code
        /// </summary>
        private string GenerateUniqueCode(string deviceId, int paymentNumber)
        {
            var input = $"{deviceId}-{paymentNumber}-{SECRET_SALT}-{DateTime.UtcNow.Ticks}";
            using (var sha256 = SHA256.Create())
            {
                var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
                var hexString = BitConverter.ToString(hash).Replace("-", "");
                return hexString.Substring(0, 6).ToUpper();
            }
        }
    }

    // Request/Response Models
    public class GenerateUnlockCodeRequest
    {
        public Guid DeviceId { get; set; }
        public int PaymentNumber { get; set; }
        public string Reason { get; set; }
    }

    public class UnlockCodeResponse
    {
        public string Code { get; set; }
        public string DeviceId { get; set; }
        public string DeviceModel { get; set; }
        public int PaymentNumber { get; set; }
        public string GeneratedBy { get; set; }
        public DateTime GeneratedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string Message { get; set; }
    }

    public class VerifyUnlockCodeRequest
    {
        public string Code { get; set; }
        public Guid DeviceId { get; set; }
    }

    public class VerifyUnlockCodeResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string DeviceId { get; set; }
        public int PaymentNumber { get; set; }
        public DateTime UnlockedAt { get; set; }
    }

    public class UnlockCodeAuditResponse
    {
        public int TotalCodes { get; set; }
        public int UsedCodes { get; set; }
        public int ExpiredCodes { get; set; }
        public int ActiveCodes { get; set; }
        public List<UnlockCodeAuditEntry> Codes { get; set; }
    }

    public class UnlockCodeAuditEntry
    {
        public string Code { get; set; }
        public string DeviceId { get; set; }
        public string DeviceModel { get; set; }
        public int PaymentNumber { get; set; }
        public string GeneratedBy { get; set; }
        public DateTime GeneratedAt { get; set; }
        public string GeneratedReason { get; set; }
        public bool IsUsed { get; set; }
        public DateTime? UsedAt { get; set; }
        public string UsedByDevice { get; set; }
        public DateTime ExpiresAt { get; set; }
        public string Status { get; set; }
    }
}
