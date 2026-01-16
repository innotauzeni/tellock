using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    public class CommandService : ICommandService
    {
        private readonly IApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly string _signingKey;

        public CommandService(IApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
            _signingKey = _configuration["Security:SigningKey"] ?? "DEFAULT_KEY_CHANGE_IN_PRODUCTION";
        }

        public async Task<Command> CreateLockCommand(Guid deviceId, string reason)
        {
            var command = new Command
            {
                Id = Guid.NewGuid(),
                DeviceId = deviceId,
                Type = CommandType.Lock,
                Payload = reason,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(24),
                Status = CommandStatus.Pending
            };

            command.Signature = SignCommand(command);

            _context.Commands.Add(command);
            await _context.SaveChangesAsync();

            // Log lock event
            var lockEvent = new LockEvent
            {
                Id = Guid.NewGuid(),
                DeviceId = deviceId,
                EventType = LockEventType.Locked,
                Reason = reason,
                Timestamp = DateTime.UtcNow,
                IsManual = false,
                RelatedCommandId = command.Id
            };

            _context.LockEvents.Add(lockEvent);
            await _context.SaveChangesAsync();

            return command;
        }

        public async Task<Command> CreateUnlockCommand(Guid deviceId)
        {
            var command = new Command
            {
                Id = Guid.NewGuid(),
                DeviceId = deviceId,
                Type = CommandType.Unlock,
                Payload = "Payment received",
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(24),
                Status = CommandStatus.Pending
            };

            command.Signature = SignCommand(command);

            _context.Commands.Add(command);
            await _context.SaveChangesAsync();

            // Log unlock event
            var lockEvent = new LockEvent
            {
                Id = Guid.NewGuid(),
                DeviceId = deviceId,
                EventType = LockEventType.Unlocked,
                Reason = "Payment received",
                Timestamp = DateTime.UtcNow,
                IsManual = false,
                RelatedCommandId = command.Id
            };

            _context.LockEvents.Add(lockEvent);
            await _context.SaveChangesAsync();

            return command;
        }

        public async Task<bool> ShouldDeviceBeLocked(PaymentPlan paymentPlan)
        {
            // Calculate expected payments up to now
            var weeksSinceStart = (DateTime.UtcNow - paymentPlan.StartDate).TotalDays / 7;
            var expectedPayments = (int)Math.Floor(weeksSinceStart);

            // Count actual payments
            var actualPayments = await _context.Payments
                .Where(p => p.PaymentPlanId == paymentPlan.Id && p.Status == PaymentStatus.Paid)
                .CountAsync();

            // Check if behind on payments
            if (actualPayments < expectedPayments)
            {
                // Check grace period
                var lastDueDate = paymentPlan.StartDate.AddDays(expectedPayments * 7);
                var gracePeriodEnd = lastDueDate.AddHours(paymentPlan.GracePeriodHours);

                if (DateTime.UtcNow > gracePeriodEnd)
                {
                    return true; // Lock device
                }
            }

            return false; // Don't lock
        }

        public string SignCommand(Command command)
        {
            var data = $"{command.Id}{command.Type}{command.CreatedAt.Ticks}{_signingKey}";
            using (var sha256 = SHA256.Create())
            {
                var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
                return Convert.ToBase64String(hash);
            }
        }
    }
}
