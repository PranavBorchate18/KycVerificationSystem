using KycVerificationSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace KycVerificationSystem.Data;

public class KycDbContext : DbContext
{
    public KycDbContext(DbContextOptions<KycDbContext> options) : base(options) { }

    public DbSet<KycVerificationHistory> KycVerificationHistory => Set<KycVerificationHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<KycVerificationHistory>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.VerifiedOnUtc);
            entity.HasIndex(x => x.DocumentType);
            entity.Property(x => x.VerifiedOnUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }
}
