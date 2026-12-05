using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bakery.Settings.Migrations;

/// <inheritdoc />
public partial class CreateSettings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "settings");

        migrationBuilder.CreateTable(
            name: "bakery",
            schema: "settings",
            columns: table => new
            {
                id = table.Column<short>(type: "smallint", nullable: false),
                name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                address = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                sender_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                time_zone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                date_format = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                time_format = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                price_format = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                privacy_notice = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_bakery", x => x.id);
                table.CheckConstraint("ck_bakery_single_row", "id = 1");
            });

        migrationBuilder.InsertData(
            schema: "settings",
            table: "bakery",
            columns: new[] { "id", "address", "date_format", "name", "phone", "price_format", "privacy_notice", "sender_email", "time_format", "time_zone" },
            values: new object[] { (short)1, "", "weekday-day-month", "Bakery", "", "euro-dot", "", "", "24h", "Europe/Amsterdam" });

        // The API's role gets only what it needs (deploy/postgres/init.sh creates it).
        migrationBuilder.Sql("GRANT USAGE ON SCHEMA settings TO bakery_api;");
        migrationBuilder.Sql("GRANT SELECT, UPDATE ON settings.bakery TO bakery_api;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "bakery",
            schema: "settings");
    }
}
