using ENSEK.MeterReading.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ENSEK.MeterReading.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Account> Accounts { get; set; }
        public DbSet<AccountMeterReading> MeterReadings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Account entity
            modelBuilder.Entity<Account>(entity =>
            {
                entity.HasKey(e => e.AccountId);

                entity.Property(e => e.AccountId)
                    .ValueGeneratedNever();

                entity.Property(e => e.FirstName)
                    .IsRequired()
                    .HasMaxLength(100);

                entity.Property(e => e.LastName)
                    .IsRequired()
                    .HasMaxLength(100);

                // Configure one-to-many relationship
                entity.HasMany(e => e.MeterReadings)
                    .WithOne(e => e.Account)
                    .HasForeignKey(e => e.AccountId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure MeterReading entity
            modelBuilder.Entity<AccountMeterReading>(entity =>
            {
                entity.HasKey(e => e.Id);

                entity.Property(e => e.MeterReadValue)
                    .IsRequired()
                    .HasMaxLength(5)
                    .IsFixedLength();

                entity.Property(e => e.MeterReadingDateTime)
                    .IsRequired();

                // Create unique index to prevent duplicate readings
                entity.HasIndex(e => new { e.AccountId, e.MeterReadingDateTime })
                    .IsUnique()
                    .HasDatabaseName("IX_MeterReading_AccountId_DateTime");
            });
        }
    }
}
