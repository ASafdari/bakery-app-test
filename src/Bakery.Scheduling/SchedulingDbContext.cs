using Microsoft.EntityFrameworkCore;

namespace Bakery.Scheduling;

/// <summary>The Scheduling module's unit of work; it owns schema <c>scheduling</c> and nothing else.</summary>
public sealed class SchedulingDbContext(DbContextOptions<SchedulingDbContext> options) : DbContext(options)
{
    public const string Schema = "scheduling";

    internal DbSet<WeekHoursRow> WeekHours => Set<WeekHoursRow>();
    internal DbSet<ScheduleConfigRow> Config => Set<ScheduleConfigRow>();
    internal DbSet<ClosedDateRow> ClosedDates => Set<ClosedDateRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<WeekHoursRow>(w =>
        {
            w.ToTable("week_hours", t => t.HasCheckConstraint("ck_week_hours_both_or_neither", "(opens IS NULL) = (closes IS NULL)"));
            w.HasKey(x => x.Day);
            w.Property(x => x.Day).HasColumnName("day").HasConversion<short>().ValueGeneratedNever();
            w.Property(x => x.Opens).HasColumnName("opens");
            w.Property(x => x.Closes).HasColumnName("closes");
            // A fresh install is closed every day until the owner sets hours (design: Slice 2 rules).
            w.HasData(Enum.GetValues<DayOfWeek>().Select(d => new WeekHoursRow { Day = d }));
        });
        modelBuilder.Entity<ScheduleConfigRow>(c =>
        {
            c.ToTable("config", t =>
            {
                t.HasCheckConstraint("ck_config_single_row", "id = 1");
                t.HasCheckConstraint("ck_config_capacity_positive", "capacity_per_slot > 0");
                t.HasCheckConstraint("ck_config_slot_minutes_positive", "slot_minutes > 0");
            });
            c.HasKey(x => x.Id);
            c.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            c.Property(x => x.SlotMinutes).HasColumnName("slot_minutes");
            c.Property(x => x.CapacityPerSlot).HasColumnName("capacity_per_slot");
            c.Property(x => x.CutoffDayBefore).HasColumnName("cutoff_day_before");
            c.HasData(new ScheduleConfigRow
            {
                Id = ScheduleConfigRow.SingletonId,
                SlotMinutes = 30,
                CapacityPerSlot = 15, // spec Q4: 15 per slot
                CutoffDayBefore = new TimeOnly(18, 0),
            });
        });
        modelBuilder.Entity<ClosedDateRow>(d =>
        {
            d.ToTable("closed_dates");
            d.HasKey(x => x.Date);
            d.Property(x => x.Date).HasColumnName("date").ValueGeneratedNever();
            d.Property(x => x.Note).HasColumnName("note").HasMaxLength(ScheduleRules.NoteMaxLength);
        });
    }
}
