using Bakery.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Bakery.Settings;

/// <summary>The Settings module's public API: bakery details (AC-026) and the bakery clock other modules use.</summary>
public sealed class SettingsService(SettingsDbContext db, TimeProvider time, IFutureOrders futureOrders)
{
    public async Task<SettingsDto> GetAsync(CancellationToken ct)
    {
        var b = await Row(db.Bakery.AsNoTracking(), ct);
        return new SettingsDto(b.Name, b.Address, b.Phone, b.SenderEmail, b.TimeZone, b.DateFormat, b.TimeFormat, b.PriceFormat, b.PrivacyNotice);
    }

    public async Task<PublicSettingsDto> GetPublicAsync(CancellationToken ct)
    {
        var b = await Row(db.Bakery.AsNoTracking(), ct);
        return new PublicSettingsDto(b.Name, b.Address, b.Phone, b.TimeZone, b.DateFormat, b.TimeFormat, b.PriceFormat, b.PrivacyNotice);
    }

    public async Task<Result<SettingsDto>> SaveAsync(SettingsInput i, CancellationToken ct)
    {
        var validation = SettingsRules.Validate(i);
        if (validation.Value is not { } valid)
        {
            return Result<SettingsDto>.Fail(validation.Error!); // no Value means Validate returned Fail
        }

        var b = await Row(db.Bakery, ct);
        if (valid.TimeZone != b.TimeZone && await TimeZoneLock(b.TimeZone, ct) is { } locked)
        {
            return Result<SettingsDto>.Fail(locked);
        }

        b.Name = valid.BakeryName;
        b.Address = valid.Address;
        b.Phone = valid.Phone;
        b.SenderEmail = valid.SenderEmail;
        b.TimeZone = valid.TimeZone;
        b.DateFormat = valid.DateFormat;
        b.TimeFormat = valid.TimeFormat;
        b.PriceFormat = valid.PriceFormat;
        b.PrivacyNotice = valid.PrivacyNotice;
        await db.SaveChangesAsync(ct);
        return Result<SettingsDto>.Ok(await GetAsync(ct));
    }

    /// <summary>Today and now in the bakery's time zone: slot times and cutoffs are read in it (AC-026).</summary>
    public async Task<BakeryClock> GetClockAsync(CancellationToken ct)
    {
        var zoneId = await db.Bakery.AsNoTracking().Select(b => b.TimeZone).SingleAsync(ct);
        return BakeryClock.At(time.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(zoneId));
    }

    /// <summary>
    /// Pickup dates and slot times are stored in the bakery's local time, so a new zone would move every future
    /// order (AC-028). The whole save is refused, so nothing half-saves (design, Slice 3 rules).
    /// An order placed between this count and the save keeps the old zone's times: a narrow window, accepted for
    /// one bakery whose owner changes the zone rarely.
    /// </summary>
    private async Task<Error?> TimeZoneLock(string currentZone, CancellationToken ct)
    {
        var today = BakeryClock.At(time.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(currentZone)).Today;
        var count = await futureOrders.CountReservedAfterAsync(today, ct);
        return count == 0 ? null : new Error("settings.time_zone_locked",
            (count == 1 ? "1 reserved order is" : $"{count} reserved orders are")
            + " after today. Change the time zone once they've been collected or cancelled.", ErrorKind.Conflict);
    }

    // The migration seeds the row; without it the database wasn't migrated, which is a deploy fault.
    private static Task<BakeryRow> Row(IQueryable<BakeryRow> rows, CancellationToken ct) =>
        rows.SingleAsync(b => b.Id == BakeryRow.SingletonId, ct);
}
