using Application.Interfaces;
using Domain.Entities;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Commands
{
    public class CheckInCommandHandler : IRequestHandler<CheckInCommand, CheckInResponse>
    {
        private readonly IApplicationDbContext _context;
        private readonly ICommandService _commandService;

        public CheckInCommandHandler(IApplicationDbContext context, ICommandService commandService)
        {
            _context = context;
            _commandService = commandService;
        }

        public async Task<CheckInResponse> Handle(CheckInCommand request, CancellationToken cancellationToken)
        {
            // Update device last check-in
            var device = await _context.Devices.FindAsync(request.DeviceId);
            if (device == null)
            {
                throw new Exception("Device not found");
            }

            device.LastCheckIn = DateTime.UtcNow;
            device.IsLocked = request.IsLocked;
            device.AppVersion = request.AppVersion;

            // Check for pending commands
            var pendingCommand = await _context.Commands
                .Where(c => c.DeviceId == request.DeviceId && 
                           c.Status == CommandStatus.Pending &&
                           c.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (pendingCommand != null)
            {
                // Return pending command
                pendingCommand.Status = CommandStatus.Delivered;
                await _context.SaveChangesAsync(cancellationToken);

                return new CheckInResponse
                {
                    CommandId = pendingCommand.Id.ToString(),
                    CommandType = pendingCommand.Type.ToString().ToUpper(),
                    Reason = pendingCommand.Payload,
                    Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Signature = pendingCommand.Signature
                };
            }

            // Check payment status and determine if lock/unlock needed
            var paymentPlan = await _context.PaymentPlans
                .Include(p => p.Payments)
                .FirstOrDefaultAsync(p => p.DeviceId == request.DeviceId && 
                                         p.Status == PaymentPlanStatus.Active, 
                                    cancellationToken);

            if (paymentPlan != null)
            {
                var shouldBeLocked = await _commandService.ShouldDeviceBeLocked(paymentPlan);

                if (shouldBeLocked && !device.IsLocked)
                {
                    // Create lock command
                    var lockCommand = await _commandService.CreateLockCommand(device.Id, "Payment overdue");
                    return MapCommandToResponse(lockCommand);
                }
                else if (!shouldBeLocked && device.IsLocked)
                {
                    // Create unlock command
                    var unlockCommand = await _commandService.CreateUnlockCommand(device.Id);
                    return MapCommandToResponse(unlockCommand);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            // No command needed
            return new CheckInResponse
            {
                CommandType = "NONE",
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
        }

        private CheckInResponse MapCommandToResponse(Command command)
        {
            return new CheckInResponse
            {
                CommandId = command.Id.ToString(),
                CommandType = command.Type.ToString().ToUpper(),
                Reason = command.Payload,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Signature = command.Signature
            };
        }
    }
}
