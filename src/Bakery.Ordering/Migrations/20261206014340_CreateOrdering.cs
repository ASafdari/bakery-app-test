using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bakery.Ordering.Migrations;

/// <inheritdoc />
public partial class CreateOrdering : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "ordering");

        migrationBuilder.CreateTable(
            name: "orders",
            schema: "ordering",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                code = table.Column<string>(type: "character(4)", nullable: false),
                pickup_date = table.Column<DateOnly>(type: "date", nullable: false),
                slot_start = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                total_cents = table.Column<int>(type: "integer", nullable: false),
                confirmation_token_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_orders", x => x.id);
                table.CheckConstraint("ck_orders_status", "status IN ('reserved', 'collected', 'no_show', 'cancelled')");
                table.CheckConstraint("ck_orders_total_not_negative", "total_cents >= 0");
            });

        migrationBuilder.CreateTable(
            name: "outbox",
            schema: "ordering",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                payload = table.Column<string>(type: "jsonb", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                dispatched_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_outbox", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "slot_counters",
            schema: "ordering",
            columns: table => new
            {
                pickup_date = table.Column<DateOnly>(type: "date", nullable: false),
                slot_start = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                booked = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_slot_counters", x => new { x.pickup_date, x.slot_start });
                table.CheckConstraint("ck_slot_counters_booked_not_negative", "booked >= 0");
            });

        migrationBuilder.CreateTable(
            name: "order_lines",
            schema: "ordering",
            columns: table => new
            {
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                line_no = table.Column<int>(type: "integer", nullable: false),
                product_id = table.Column<Guid>(type: "uuid", nullable: false),
                product_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                unit_price_cents = table.Column<int>(type: "integer", nullable: false),
                quantity = table.Column<int>(type: "integer", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_order_lines", x => new { x.order_id, x.line_no });
                table.CheckConstraint("ck_order_lines_quantity_positive", "quantity > 0");
                table.ForeignKey(
                    name: "FK_order_lines_orders_order_id",
                    column: x => x.order_id,
                    principalSchema: "ordering",
                    principalTable: "orders",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_orders_email",
            schema: "ordering",
            table: "orders",
            column: "email");

        migrationBuilder.CreateIndex(
            name: "IX_orders_phone",
            schema: "ordering",
            table: "orders",
            column: "phone");

        migrationBuilder.CreateIndex(
            name: "IX_orders_pickup_date_code",
            schema: "ordering",
            table: "orders",
            columns: new[] { "pickup_date", "code" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_orders_pickup_date_slot_start_status",
            schema: "ordering",
            table: "orders",
            columns: new[] { "pickup_date", "slot_start", "status" });

        migrationBuilder.CreateIndex(
            name: "IX_outbox_created_at",
            schema: "ordering",
            table: "outbox",
            column: "created_at",
            filter: "dispatched_at IS NULL");

        // The API's role gets only what it needs (deploy/postgres/init.sh creates it).
        migrationBuilder.Sql("GRANT USAGE ON SCHEMA ordering TO bakery_api;");
        migrationBuilder.Sql("GRANT SELECT, INSERT, UPDATE ON ordering.orders, ordering.order_lines, ordering.slot_counters, ordering.outbox TO bakery_api;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "order_lines",
            schema: "ordering");

        migrationBuilder.DropTable(
            name: "outbox",
            schema: "ordering");

        migrationBuilder.DropTable(
            name: "slot_counters",
            schema: "ordering");

        migrationBuilder.DropTable(
            name: "orders",
            schema: "ordering");
    }
}
