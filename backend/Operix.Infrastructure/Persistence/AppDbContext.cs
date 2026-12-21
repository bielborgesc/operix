using Microsoft.EntityFrameworkCore;
using Operix.Application.DTOs;
using Operix.Domain.Entities;
using Operix.Domain.Enums;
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

    // Products & Stock
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<ProductAttributeValue> ProductAttributeValues => Set<ProductAttributeValue>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<ProductVariantAttributeValue> ProductVariantAttributeValues => Set<ProductVariantAttributeValue>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    // Sales & Cash Register
    public DbSet<CashRegisterSession> CashRegisterSessions => Set<CashRegisterSession>();
    public DbSet<CashRegisterMovement> CashRegisterMovements => Set<CashRegisterMovement>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<SalePayment> SalePayments => Set<SalePayment>();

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
            // One invite row per e-mail and company: re-sending reuses it, and two invites sent at the
            // same moment cannot both be created. E-mails are stored normalized (lowercase).
            e.HasIndex(m => new { m.CompanyId, m.InviteEmail })
                .IsUnique()
                .HasFilter("\"UserId\" IS NULL AND \"InviteEmail\" IS NOT NULL");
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

        // Product & Stock — join table key and relationships
        modelBuilder.Entity<ProductVariantAttributeValue>(e =>
        {
            e.HasKey(pva => new { pva.ProductVariantId, pva.ProductAttributeValueId });
            e.HasOne(pva => pva.Variant)
                .WithMany(v => v.AttributeValues)
                .HasForeignKey(pva => pva.ProductVariantId);
            e.HasOne(pva => pva.AttributeValue)
                .WithMany(av => av.VariantAttributeValues)
                .HasForeignKey(pva => pva.ProductAttributeValueId);
        });

        // Apply global decimal precision (18,2) first
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var prop in entity.GetProperties()
                .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                prop.SetPrecision(18);
                prop.SetScale(2);
            }
        }

        // Override to (18,4) for quantity fields that support weight/length units
        modelBuilder.Entity<ProductVariant>(e =>
        {
            e.Property(v => v.StockQuantity).HasPrecision(18, 4);
            e.Property(v => v.MinStockAlert).HasPrecision(18, 4);
            e.Property(v => v.SKU).HasMaxLength(FieldLimits.Sku);
            e.HasOne<Company>().WithMany().HasForeignKey(v => v.CompanyId);
            // RN-EST-005: one SKU per company. RN-EST-002: the last guard against negative stock.
            e.HasIndex(v => new { v.CompanyId, v.SKU }).IsUnique().HasFilter("\"SKU\" IS NOT NULL");
            e.ToTable(t => t.HasCheckConstraint("CK_ProductVariants_StockQuantity_NotNegative", "\"StockQuantity\" >= 0"));
        });

        modelBuilder.Entity<StockMovement>(e =>
        {
            e.Property(m => m.Quantity).HasPrecision(18, 4);
            e.HasOne(m => m.CreatedByUser).WithMany().HasForeignKey(m => m.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        // SaleItem.Quantity supports fractional units (weight, length)
        modelBuilder.Entity<SaleItem>(e =>
        {
            e.Property(i => i.Quantity).HasPrecision(18, 4);
            // Sold variants are kept for the sales history (RN-EST-004).
            e.HasOne(i => i.ProductVariant).WithMany().HasForeignKey(i => i.ProductVariantId).OnDelete(DeleteBehavior.Restrict);
        });

        // FinancialEntry.SaleId FK
        modelBuilder.Entity<FinancialEntry>(e =>
        {
            e.HasOne<Sale>()
                .WithMany()
                .HasForeignKey(fe => fe.SaleId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);
        });

        // CashRegisterSession — avoid multiple cascade paths for User FKs
        modelBuilder.Entity<CashRegisterSession>(e =>
        {
            // RN-PDV-002: at most one open register per company, even when two open at once.
            e.HasIndex(s => s.CompanyId).IsUnique().HasFilter($"\"Status\" = {(int)CashRegisterStatus.Open}");

            e.HasOne(s => s.OpenedByUser)
                .WithMany()
                .HasForeignKey(s => s.OpenedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(s => s.ClosedByUser)
                .WithMany()
                .HasForeignKey(s => s.ClosedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);
        });

        // CashRegisterMovement
        modelBuilder.Entity<CashRegisterMovement>(e =>
        {
            e.HasOne(m => m.CreatedByUser)
                .WithMany()
                .HasForeignKey(m => m.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Sale
        modelBuilder.Entity<Sale>(e =>
        {
            e.HasOne(s => s.SoldByUser)
                .WithMany()
                .HasForeignKey(s => s.SoldByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(s => s.Client).WithMany().HasForeignKey(s => s.ClientId).OnDelete(DeleteBehavior.Restrict);

            // RN-PDV-010: sale numbers are sequential per company and never reused
            e.HasIndex(s => new { s.CompanyId, s.Number }).IsUnique();
            e.Property(s => s.RequestHash).HasMaxLength(64);
            // A repeated checkout request can never create a second sale.
            e.HasIndex(s => new { s.CompanyId, s.RequestId }).IsUnique();
        });
    }
}
