using Application.Interfaces;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Persistence
{
    public class ApplicationDbContext : DbContext, IApplicationDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Device> Devices { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<PaymentPlan> PaymentPlans { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<LockEvent> LockEvents { get; set; }
        public DbSet<Command> Commands { get; set; }
        public DbSet<AdminUser> AdminUsers { get; set; }
        public DbSet<UnlockCode> UnlockCodes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Device configuration
            modelBuilder.Entity<Device>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.IMEI).IsUnique();
                entity.HasIndex(e => e.AndroidId).IsUnique();
                entity.Property(e => e.Status).HasConversion<string>();
            });

            // Customer configuration
            modelBuilder.Entity<Customer>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.PhoneNumber);
                entity.Property(e => e.Status).HasConversion<string>();
            });

            // PaymentPlan configuration
            modelBuilder.Entity<PaymentPlan>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TotalAmount).HasPrecision(18, 2);
                entity.Property(e => e.DepositAmount).HasPrecision(18, 2);
                entity.Property(e => e.RemainingAmount).HasPrecision(18, 2);
                entity.Property(e => e.WeeklyAmount).HasPrecision(18, 2);
                entity.Property(e => e.Status).HasConversion<string>();
                
                entity.HasOne(e => e.Device)
                    .WithOne(d => d.ActivePaymentPlan)
                    .HasForeignKey<PaymentPlan>(e => e.DeviceId);
            });

            // Payment configuration
            modelBuilder.Entity<Payment>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Amount).HasPrecision(18, 2);
                entity.Property(e => e.Status).HasConversion<string>();
                
                entity.HasOne(e => e.PaymentPlan)
                    .WithMany(p => p.Payments)
                    .HasForeignKey(e => e.PaymentPlanId);
            });

            // LockEvent configuration
            modelBuilder.Entity<LockEvent>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.EventType).HasConversion<string>();
                entity.HasIndex(e => e.Timestamp);
            });

            // Command configuration
            modelBuilder.Entity<Command>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Type).HasConversion<string>();
                entity.Property(e => e.Status).HasConversion<string>();
                entity.HasIndex(e => new { e.DeviceId, e.Status });
            });

            // AdminUser configuration
            modelBuilder.Entity<AdminUser>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Username).IsUnique();
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Role).HasConversion<string>();
            });

            // UnlockCode configuration
            modelBuilder.Entity<UnlockCode>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Code).IsUnique();
                entity.HasIndex(e => new { e.DeviceId, e.IsUsed });
                entity.HasIndex(e => e.GeneratedAt);
                
                entity.HasOne(e => e.Device)
                    .WithMany()
                    .HasForeignKey(e => e.DeviceId)
                    .OnDelete(DeleteBehavior.Restrict);
                    
                entity.HasOne(e => e.GeneratedBy)
                    .WithMany()
                    .HasForeignKey(e => e.GeneratedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
