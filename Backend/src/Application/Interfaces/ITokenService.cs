using System;

namespace Application.Interfaces
{
    public interface ITokenService
    {
        string GenerateToken(Guid deviceId);
        Guid? ValidateToken(string token);
    }
}
