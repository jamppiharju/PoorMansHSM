using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Domain.Entities;

namespace PoorMansHSM.Infrastructure.Data;

public class HsmDbContext : DbContext
{
    public HsmDbContext(DbContextOptions<HsmDbContext> options) : base(options)
    {
    }

    public DbSet<KeyPair> KeyPairs { get; set; } = null!;
    public DbSet<Contact> Contacts { get; set; } = null!;
    public DbSet<SavedMessage> SavedMessages { get; set; } = null!;
    public DbSet<SecurityAuditLog> SecurityAuditLogs { get; set; } = null!;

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

        modelBuilder.Entity<Contact>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Name).IsUnique();
            entity.Property(e => e.KeyAlias).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PublicKey).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
        });

        modelBuilder.Entity<SavedMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.KeyAlias).IsRequired().HasMaxLength(100);
            entity.Property(e => e.EncryptedData).IsRequired();
            entity.Property(e => e.ReadAt).IsRequired();
        });

        modelBuilder.Entity<SecurityAuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Alias).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Operation).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Timestamp).IsRequired();
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => new { e.Alias, e.Timestamp });
        });
    }
}

