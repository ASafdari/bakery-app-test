using Microsoft.EntityFrameworkCore;

namespace Bakery.Settings;

/// <summary>The Settings module's unit of work; it owns schema <c>settings</c> and nothing else.</summary>
public sealed class SettingsDbContext(DbContextOptions<SettingsDbContext> options) : DbContext(options)
{
    public const string Schema = "settings";

    internal DbSet<BakeryRow> Bakery => Set<BakeryRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<BakeryRow>(b =>
        {
            b.ToTable("bakery", t => t.HasCheckConstraint("ck_bakery_single_row", "id = 1"));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            b.Property(x => x.Name).HasColumnName("name").HasMaxLength(SettingsRules.NameMaxLength);
            b.Property(x => x.Address).HasColumnName("address").HasMaxLength(SettingsRules.AddressMaxLength);
            b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(SettingsRules.PhoneMaxLength);
            b.Property(x => x.SenderEmail).HasColumnName("sender_email").HasMaxLength(SettingsRules.EmailMaxLength);
            b.Property(x => x.TimeZone).HasColumnName("time_zone").HasMaxLength(64);
            b.Property(x => x.DateFormat).HasColumnName("date_format").HasMaxLength(32);
            b.Property(x => x.TimeFormat).HasColumnName("time_format").HasMaxLength(32);
            b.Property(x => x.PriceFormat).HasColumnName("price_format").HasMaxLength(32);
            b.Property(x => x.PrivacyNotice).HasColumnName("privacy_notice").HasMaxLength(SettingsRules.PrivacyNoticeMaxLength);
            // A fresh install (design: Slice 2 rules); the owner changes it on Bakery details.
            b.HasData(new BakeryRow
            {
                Id = BakeryRow.SingletonId,
                Name = "Bakery",
                Address = "",
                Phone = "",
                SenderEmail = "",
                TimeZone = "Europe/Amsterdam",
                DateFormat = BakeryFormats.Dates[0],
                TimeFormat = BakeryFormats.Times[0],
                PriceFormat = BakeryFormats.Prices[0],
                PrivacyNotice = "",
            });
        });
    }
}
