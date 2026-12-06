using Bakery.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Ordering;

/// <summary>The Ordering module's unit of work; it owns schema <c>ordering</c> and nothing else.</summary>
public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options) : DbContext(options)
{
    public const string Schema = "ordering";

    internal DbSet<OrderRow> Orders => Set<OrderRow>();
    internal DbSet<SlotCounterRow> SlotCounters => Set<SlotCounterRow>();
    internal DbSet<OutboxRow> Outbox => Set<OutboxRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<OrderRow>(o =>
        {
            o.ToTable("orders", t =>
            {
                t.HasCheckConstraint("ck_orders_status", "status IN ('reserved', 'collected', 'no_show', 'cancelled')");
                t.HasCheckConstraint("ck_orders_total_not_negative", "total_cents >= 0");
            });
            o.HasKey(x => x.Id);
            o.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            o.Property(x => x.Code).HasColumnName("code").HasColumnType("character(4)").IsRequired();
            o.Property(x => x.PickupDate).HasColumnName("pickup_date");
            o.Property(x => x.SlotStart).HasColumnName("slot_start");
            o.Property(x => x.Status).HasColumnName("status").HasMaxLength(16)
                .HasConversion(s => StatusName(s), s => StatusFrom(s));
            o.Property(x => x.Name).HasColumnName("name").HasMaxLength(OrderRules.NameMaxLength);
            o.Property(x => x.Email).HasColumnName("email").HasMaxLength(Bakery.SharedKernel.EmailAddresses.MaxLength);
            o.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(OrderRules.PhoneMaxLength);
            o.Property(x => x.TotalCents).HasColumnName("total_cents");
            o.Property(x => x.ConfirmationTokenHash).HasColumnName("confirmation_token_hash").IsRequired();
            o.Property(x => x.CreatedAt).HasColumnName("created_at");
            o.HasIndex(x => new { x.PickupDate, x.Code }).IsUnique();
            o.HasIndex(x => new { x.PickupDate, x.SlotStart, x.Status });
            o.HasIndex(x => x.Email);
            o.HasIndex(x => x.Phone);
            o.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.OrderId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<OrderLineRow>(l =>
        {
            l.ToTable("order_lines", t => t.HasCheckConstraint("ck_order_lines_quantity_positive", "quantity > 0"));
            l.HasKey(x => new { x.OrderId, x.LineNo });
            l.Property(x => x.OrderId).HasColumnName("order_id");
            l.Property(x => x.LineNo).HasColumnName("line_no");
            l.Property(x => x.ProductId).HasColumnName("product_id");
            l.Property(x => x.ProductName).HasColumnName("product_name").HasMaxLength(CatalogService.NameMaxLength).IsRequired();
            l.Property(x => x.UnitPriceCents).HasColumnName("unit_price_cents");
            l.Property(x => x.Quantity).HasColumnName("quantity");
        });
        modelBuilder.Entity<SlotCounterRow>(c =>
        {
            c.ToTable("slot_counters", t => t.HasCheckConstraint("ck_slot_counters_booked_not_negative", "booked >= 0"));
            c.HasKey(x => new { x.PickupDate, x.SlotStart });
            c.Property(x => x.PickupDate).HasColumnName("pickup_date");
            c.Property(x => x.SlotStart).HasColumnName("slot_start");
            c.Property(x => x.Booked).HasColumnName("booked");
        });
        modelBuilder.Entity<OutboxRow>(m =>
        {
            m.ToTable("outbox");
            m.HasKey(x => x.Id);
            m.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            m.Property(x => x.Type).HasColumnName("type").HasMaxLength(64).IsRequired();
            m.Property(x => x.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
            m.Property(x => x.CreatedAt).HasColumnName("created_at");
            m.Property(x => x.DispatchedAt).HasColumnName("dispatched_at");
            m.HasIndex(x => x.CreatedAt).HasFilter("dispatched_at IS NULL");
        });
    }

    // Stored as the API spells it (`no_show`), so SQL reads the same as the JSON.
    internal static string StatusName(OrderStatus status) => status switch
    {
        OrderStatus.Reserved => "reserved",
        OrderStatus.Collected => "collected",
        OrderStatus.NoShow => "no_show",
        OrderStatus.Cancelled => "cancelled",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    private static OrderStatus StatusFrom(string value) => value switch
    {
        "reserved" => OrderStatus.Reserved,
        "collected" => OrderStatus.Collected,
        "no_show" => OrderStatus.NoShow,
        "cancelled" => OrderStatus.Cancelled,
        _ => throw new InvalidOperationException($"Unknown order status '{value}' in ordering.orders."),
    };
}
