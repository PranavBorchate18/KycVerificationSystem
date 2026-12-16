
using Microsoft.EntityFrameworkCore;
using KycVerificationSystem.Models;

namespace KycVerificationSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<KycVerificationHistory> KycVerificationHistory
            => Set<KycVerificationHistory>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<KycVerificationHistory>()
                .ToTable("KYCVerificationHistory");
        }
    }
}
