using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Interfaces
{
    public interface IApplicationDbContext
    {
        DbSet<Device> Devices { get; }
        DbSet<Customer> Customers { get; }
        DbSet<PaymentPlan> PaymentPlans { get; }
        DbSet<Payment> Payments { get; }
        DbSet<LockEvent> LockEvents { get; }
        DbSet<Command> Commands { get; }
        DbSet<AdminUser> AdminUsers { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
