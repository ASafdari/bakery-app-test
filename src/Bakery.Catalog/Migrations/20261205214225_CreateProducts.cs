using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bakery.Catalog.Migrations;

/// <inheritdoc />
public partial class CreateProducts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "catalog");

        migrationBuilder.CreateTable(
            name: "products",
            schema: "catalog",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                price_cents = table.Column<int>(type: "integer", nullable: false),
                max_per_order = table.Column<int>(type: "integer", nullable: false),
                on_sale = table.Column<bool>(type: "boolean", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_products", x => x.id);
                table.CheckConstraint("ck_products_max_per_order_positive", "max_per_order > 0");
                table.CheckConstraint("ck_products_price_positive", "price_cents > 0");
            });

        // The API's role reads and writes bread, nothing else (deploy/postgres/init.sh creates it).
        migrationBuilder.Sql("GRANT USAGE ON SCHEMA catalog TO bakery_api;");
        migrationBuilder.Sql("GRANT SELECT, INSERT, UPDATE ON catalog.products TO bakery_api;");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "products",
            schema: "catalog");
    }
}
