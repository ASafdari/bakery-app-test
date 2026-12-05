namespace Bakery.Settings;

/// <summary>The single row of <c>settings.bakery</c> (id = 1), seeded by the migration.</summary>
internal sealed class BakeryRow
{
    public const short SingletonId = 1;

    public short Id { get; init; }
    public required string Name { get; set; }
    public required string Address { get; set; }
    public required string Phone { get; set; }
    public required string SenderEmail { get; set; }
    public required string TimeZone { get; set; }
    public required string DateFormat { get; set; }
    public required string TimeFormat { get; set; }
    public required string PriceFormat { get; set; }
    public required string PrivacyNotice { get; set; }
}
