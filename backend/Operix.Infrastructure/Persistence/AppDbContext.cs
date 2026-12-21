using Microsoft.EntityFrameworkCore;
using Operix.Domain.Entities;
using Operix.Domain.ValueObjects;

namespace Operix.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyMember> CompanyMembers => Set<CompanyMember>();
    public DbSet<CompanySettings> CompanySettings => Set<CompanySettings>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<ServiceOrder> ServiceOrders => Set<ServiceOrder>();
    public DbSet<ServiceOrderService> ServiceOrderServices => Set<ServiceOrderService>();
    public DbSet<ServiceOrderPart> ServiceOrderParts => Set<ServiceOrderPart>();
    public DbSet<ServiceOrderStatusHistory> ServiceOrderStatusHistories => Set<ServiceOrderStatusHistory>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();
    public DbSet<FinancialEntry> FinancialEntries => Set<FinancialEntry>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Waitlist> Waitlist => Set<Waitlist>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Accent-insensitive search (see SearchPattern).
        modelBuilder.HasPostgresExtension("unaccent");

        modelBuilder.Entity<User>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Company>(e =>
        {
            e.OwnsOne(c => c.Address);
        });

        modelBuilder.Entity<Client>(e =>
        {
            e.OwnsOne(c => c.Address);
        });

        modelBuilder.Entity<CompanyMember>(e =>
        {
            e.HasIndex(m => new { m.UserId, m.CompanyId }).IsUnique();
            e.HasIndex(m => m.InviteTokenHash).IsUnique();
            e.HasIndex(m => new { m.CompanyId, m.InviteEmail });
            e.Property(m => m.InviteEmail).HasMaxLength(254);
        });

        modelBuilder.Entity<RefreshToken>(e =>
        {
            e.HasIndex(t => t.TokenHash).IsUnique();
            e.HasIndex(t => t.FamilyId);
        });

        modelBuilder.Entity<PasswordResetToken>(e =>
        {
            e.HasIndex(t => t.TokenHash).IsUnique();
        });

        // Orders, quotes and entries are financial history: deleting a client or user must not erase them.
        modelBuilder.Entity<ServiceOrder>(e =>
        {
            e.HasIndex(o => new { o.CompanyId, o.Number }).IsUnique();
            e.HasOne(o => o.Client).WithMany(c => c.ServiceOrders).HasForeignKey(o => o.ClientId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Quote>(e =>
        {
            e.HasIndex(q => new { q.CompanyId, q.Number }).IsUnique();
            e.HasOne(q => q.Client).WithMany().HasForeignKey(q => q.ClientId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(q => q.Responsible).WithMany().HasForeignKey(q => q.ResponsibleId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ServiceOrderStatusHistory>(e =>
        {
            e.HasOne(h => h.ChangedBy).WithMany().HasForeignKey(h => h.ChangedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FinancialEntry>(e =>
        {
            e.HasIndex(f => new { f.CompanyId, f.DueDate });
            e.HasIndex(f => new { f.CompanyId, f.PaidAt });
            e.HasOne(f => f.Client).WithMany(c => c.FinancialEntries).HasForeignKey(f => f.ClientId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CompanySettings>(e =>
        {
            e.HasIndex(s => s.CompanyId).IsUnique();
        });

        modelBuilder.Entity<QuoteItem>(e =>
        {
            e.Ignore(i => i.Subtotal);
            e.Property(i => i.Quantity).HasPrecision(18, 4);
            e.Property(i => i.UnitPrice).HasPrecision(18, 2);
        });

        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var prop in entity.GetProperties()
                .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                prop.SetPrecision(18);
                prop.SetScale(2);
            }
        }
    }
}
