using Domain.Entities;
using System;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface ICommandService
    {
        Task<Command> CreateLockCommand(Guid deviceId, string reason);
        Task<Command> CreateUnlockCommand(Guid deviceId);
        Task<bool> ShouldDeviceBeLocked(PaymentPlan paymentPlan);
        string SignCommand(Command command);
    }
}
