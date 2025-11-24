using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Domain.Entities;

namespace PoorMansHSM.Infrastructure.Data;

public class HsmDbContext : DbContext
{
    public HsmDbContext(DbContextOptions<HsmDbContext> options) : base(options)
    {
    }

    public DbSet<KeyPair> KeyPairs { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<KeyPair>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Alias).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Alias).IsUnique();
            entity.Property(e => e.PublicKey).IsRequired();
            entity.Property(e => e.PrivateKey).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
        });
    }
}
