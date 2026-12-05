using Microsoft.EntityFrameworkCore;

namespace Bakery.Catalog;

/// <summary>The Catalog module's unit of work; it owns schema <c>catalog</c> and nothing else.</summary>
public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public const string Schema = "catalog";

    internal DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Product>(p =>
        {
            p.ToTable("products");
            p.HasKey(x => x.Id);
            p.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            p.Property(x => x.Name).HasColumnName("name").HasMaxLength(CatalogService.NameMaxLength).IsRequired();
            p.Property(x => x.Description).HasColumnName("description").HasMaxLength(CatalogService.DescriptionMaxLength);
            p.Property(x => x.PriceCents).HasColumnName("price_cents");
            p.Property(x => x.MaxPerOrder).HasColumnName("max_per_order");
            p.Property(x => x.OnSale).HasColumnName("on_sale");
            p.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            p.ToTable(t =>
            {
                t.HasCheckConstraint("ck_products_price_positive", "price_cents > 0");
                t.HasCheckConstraint("ck_products_max_per_order_positive", "max_per_order > 0");
            });
        });
    }
}
