using Application.Interfaces;
using Domain.Entities;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Commands
{
    public class RegisterDeviceCommandHandler : IRequestHandler<RegisterDeviceCommand, RegisterDeviceResponse>
    {
        private readonly IApplicationDbContext _context;
        private readonly ITokenService _tokenService;

        public RegisterDeviceCommandHandler(IApplicationDbContext context, ITokenService tokenService)
        {
            _context = context;
            _tokenService = tokenService;
        }

        public async Task<RegisterDeviceResponse> Handle(RegisterDeviceCommand request, CancellationToken cancellationToken)
        {
            // Check if device already exists
            var existingDevice = await _context.Devices
                .FirstOrDefaultAsync(d => d.IMEI == request.IMEI || d.AndroidId == request.AndroidId, cancellationToken);

            if (existingDevice != null)
            {
                // Return existing device
                var existingToken = _tokenService.GenerateToken(existingDevice.Id);
                return new RegisterDeviceResponse
                {
                    DeviceId = existingDevice.Id,
                    Token = existingToken,
                    Success = true,
                    Message = "Device already registered"
                };
            }

            // Create new device
            var device = new Device
            {
                Id = Guid.NewGuid(),
                IMEI = request.IMEI,
                AndroidId = request.AndroidId,
                Model = request.Model,
                Manufacturer = request.Manufacturer,
                OsVersion = request.OsVersion,
                AppVersion = request.AppVersion,
                Status = DeviceStatus.Registered,
                RegisteredAt = DateTime.UtcNow,
                IsLocked = false
            };

            _context.Devices.Add(device);
            await _context.SaveChangesAsync(cancellationToken);

            // Generate JWT token
            var token = _tokenService.GenerateToken(device.Id);

            return new RegisterDeviceResponse
            {
                DeviceId = device.Id,
                Token = token,
                Success = true,
                Message = "Device registered successfully"
            };
        }
    }
}
