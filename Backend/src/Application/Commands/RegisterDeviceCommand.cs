using MediatR;
using System;

namespace Application.Commands
{
    public class RegisterDeviceCommand : IRequest<RegisterDeviceResponse>
    {
        public string IMEI { get; set; }
        public string AndroidId { get; set; }
        public string Model { get; set; }
        public string Manufacturer { get; set; }
        public string OsVersion { get; set; }
        public string AppVersion { get; set; }
    }

    public class RegisterDeviceResponse
    {
        public Guid DeviceId { get; set; }
        public string Token { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
    }
}
