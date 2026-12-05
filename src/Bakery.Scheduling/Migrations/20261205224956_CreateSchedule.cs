using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Bakery.Scheduling.Migrations;

/// <inheritdoc />
public partial class CreateSchedule : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "scheduling");

        migrationBuilder.CreateTable(
            name: "closed_dates",
            schema: "scheduling",
            columns: table => new
            {
                date = table.Column<DateOnly>(type: "date", nullable: false),
                note = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_closed_dates", x => x.date);
            });

        migrationBuilder.CreateTable(
            name: "config",
            schema: "scheduling",
            columns: table => new
            {
                id = table.Column<short>(type: "smallint", nullable: false),
                slot_minutes = table.Column<int>(type: "integer", nullable: false),
                capacity_per_slot = table.Column<int>(type: "integer", nullable: false),
                cutoff_day_before = table.Column<TimeOnly>(type: "time without time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_config", x => x.id);
                table.CheckConstraint("ck_config_capacity_positive", "capacity_per_slot > 0");
                table.CheckConstraint("ck_config_single_row", "id = 1");
                table.CheckConstraint("ck_config_slot_minutes_positive", "slot_minutes > 0");
            });

        migrationBuilder.CreateTable(
            name: "week_hours",
            schema: "scheduling",
            columns: table => new
            {
                day = table.Column<short>(type: "smallint", nullable: false),
                opens = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                closes = table.Column<TimeOnly>(type: "time without time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_week_hours", x => x.day);
                table.CheckConstraint("ck_week_hours_both_or_neither", "(opens IS NULL) = (closes IS NULL)");
            });

        migrationBuilder.InsertData(
            schema: "scheduling",
            table: "config",
            columns: new[] { "id", "capacity_per_slot", "cutoff_day_before", "slot_minutes" },
            values: new object[] { (short)1, 15, new TimeOnly(18, 0, 0), 30 });

        migrationBuilder.InsertData(
            schema: "scheduling",
            table: "week_hours",
            columns: new[] { "day", "closes", "opens" },
            values: new object[,]
            {
                { (short)0, null, null },
                { (short)1, null, null },
                { (short)2, null, null },
                { (short)3, null, null },
                { (short)4, null, null },
                { (short)5, null, null },
                { (short)6, null, null }
            });

        // The API's role gets only what it needs (deploy/postgres/init.sh creates it).
        migrationBuilder.Sql("GRANT USAGE ON SCHEMA scheduling TO bakery_api;");
        migrationBuilder.Sql("GRANT SELECT, UPDATE ON scheduling.week_hours, scheduling.config TO bakery_api;");
        migrationBuilder.Sql("GRANT SELECT, INSERT, UPDATE, DELETE ON scheduling.closed_dates TO bakery_api;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "closed_dates",
            schema: "scheduling");

        migrationBuilder.DropTable(
            name: "config",
            schema: "scheduling");

        migrationBuilder.DropTable(
            name: "week_hours",
            schema: "scheduling");
    }
}
